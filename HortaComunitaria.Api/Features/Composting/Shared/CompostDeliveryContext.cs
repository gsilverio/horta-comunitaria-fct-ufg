using HortaComunitaria.Api.Common.Results;
using HortaComunitaria.Api.Domain.Composting;
using HortaComunitaria.Api.Domain.Cultivation;
using HortaComunitaria.Api.Domain.History;
using HortaComunitaria.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HortaComunitaria.Api.Features.Composting.Shared;

/// <summary>
/// Confere referências, datas e saldo da origem sob lock da linha de origem.
/// Perda de colheita: até fresca menos aproveitável. Descarte da secagem: até a massa seca do lote concluído.
/// </summary>
internal static class CompostDeliveryContext
{
    internal static async Task<Result<Unit>> ResolveAsync(AppDbContext db, Guid gardenId, CompostDeliveryValues values, Guid id, CancellationToken token)
    {
        if (values.ResponsibleParticipantId is not null && !await db.Participants.AnyAsync(x => x.Id == values.ResponsibleParticipantId && x.GardenId == gardenId && x.IsActive, token))
            return Result<Unit>.Failure(Error.NotFound());
        var delivered = db.CompostDeliveries.AsNoTracking().Where(x => x.GardenId == gardenId && x.Id != id && x.Validity == RecordValidity.Valid);
        switch (values.Origin)
        {
            case CompostOrigin.HarvestLoss:
            {
                var harvestId = values.HarvestId!.Value;
                await WriteLocks.HarvestsAsync(db, gardenId, [harvestId], token);
                var harvest = await db.Harvests.AsNoTracking().SingleOrDefaultAsync(x => x.GardenId == gardenId && x.Id == harvestId && x.Validity == RecordValidity.Valid, token);
                if (harvest is null) return Result<Unit>.Failure(Error.NotFound());
                if (values.DeliveredOn < harvest.HarvestedOn) return Result<Unit>.Failure(Error.Validation("deliveredOn", "Destinação não pode preceder a colheita."));
                var already = await delivered.Where(x => x.HarvestId == harvestId).SumAsync(x => (decimal?)x.MassKg, token) ?? 0m;
                return Check(CompostingRules.Balance(CompostingRules.HarvestLoss(harvest.FreshMassKg, harvest.UsableMassKg), already, values.MassKg));
            }
            case CompostOrigin.DryingDiscard:
            {
                var lotId = values.DryingLotId!.Value;
                await WriteLocks.DryingLotsAsync(db, gardenId, [lotId], token);
                var lot = await db.DryingLots.AsNoTracking().SingleOrDefaultAsync(x => x.GardenId == gardenId && x.Id == lotId && x.Validity == RecordValidity.Valid, token);
                if (lot is null) return Result<Unit>.Failure(Error.NotFound());
                if (lot.Status != DryingStatus.Completed) return Result<Unit>.Failure(new("composting.drying_in_progress", "Conclua a secagem com a pesagem antes de destinar o descarte.", ErrorCategory.Conflict));
                if (values.DeliveredOn < lot.EndedOn) return Result<Unit>.Failure(Error.Validation("deliveredOn", "Destinação não pode preceder o fim da secagem."));
                var already = await delivered.Where(x => x.DryingLotId == lotId).SumAsync(x => (decimal?)x.MassKg, token) ?? 0m;
                return Check(CompostingRules.Balance(lot.TotalDryMassKg, already, values.MassKg));
            }
            default:
                return Result<Unit>.Success(new());
        }
    }

    private static Result<Unit> Check(Error? error) => error is null ? Result<Unit>.Success(new()) : Result<Unit>.Failure(error);
}
