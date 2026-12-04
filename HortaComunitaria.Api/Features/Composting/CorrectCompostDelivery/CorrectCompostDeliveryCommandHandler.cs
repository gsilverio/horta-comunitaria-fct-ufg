using System.Text.Json.Serialization;
using HortaComunitaria.Api.Common.Results;
using HortaComunitaria.Api.Domain.Composting;
using HortaComunitaria.Api.Domain.History;
using HortaComunitaria.Api.Features.Composting.Shared;
using HortaComunitaria.Api.Infrastructure.Identity;
using HortaComunitaria.Api.Infrastructure.Observability;
using HortaComunitaria.Api.Infrastructure.Persistence;
using HortaComunitaria.Api.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;

namespace HortaComunitaria.Api.Features.Composting.CorrectCompostDelivery;

internal sealed record CorrectCompostDeliveryRequest([property: JsonRequired] DateOnly DeliveredOn, [property: JsonRequired] decimal MassKg, [property: JsonRequired] CompostOrigin Origin, [property: JsonRequired] Guid? HarvestId, [property: JsonRequired] Guid? DryingLotId, [property: JsonRequired] Guid? ResponsibleParticipantId, [property: JsonRequired] string? Notes, [property: JsonRequired] int ExpectedVersion, [property: JsonRequired] string Reason);

internal sealed class CorrectCompostDeliveryCommandHandler(AppDbContext db, CurrentAuthor author, TimeProvider clock, ILogger<CorrectCompostDeliveryCommandHandler> logger)
{
    public async Task<Result<CompostDeliveryResponse>> HandleAsync(Guid gardenId, Guid id, CorrectCompostDeliveryRequest request, CancellationToken cancellationToken)
    {
        using var process = new ProcessLog(logger, "Composting.CorrectCompostDelivery", new Dictionary<string, object?> { ["GardenId"] = gardenId, ["ResourceId"] = id, ["ExpectedVersion"] = request.ExpectedVersion });
        Result<CompostDeliveryResponse> Reject(Error error) => process.Complete(Result<CompostDeliveryResponse>.Failure(error));
        if (gardenId == Guid.Empty || id == Guid.Empty) return Reject(Error.Validation("id", "Identificador inválido."));
        var proposed = CompostDeliveryValues.Create(request.DeliveredOn, request.MassKg, request.Origin, request.HarvestId, request.DryingLotId, request.ResponsibleParticipantId, request.Notes);
        if (!proposed.IsSuccess) return Reject(proposed.Error);
        var values = proposed.Value;
        var reason = ChangeReason.Create(request.Reason);
        if (!reason.IsSuccess) return Reject(reason.Error);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await WriteLocks.GardenAsync(db, gardenId, cancellationToken);
        process.Step("CheckingOperation", "Conferindo versão e contexto sob proteção transacional");
        var entity = await db.CompostDeliveries.SingleOrDefaultAsync(x => x.GardenId == gardenId && x.Id == id, cancellationToken);
        if (entity is null) return Reject(Error.NotFound());
        var eligible = entity.ValidateChange(request.ExpectedVersion);
        if (!eligible.IsSuccess) return Reject(eligible.Error);
        if (!await db.Gardens.AnyAsync(x => x.Id == gardenId && x.IsActive, cancellationToken)) return Reject(Error.NotFound());
        var before = AuditSnapshots.Capture(CompostDeliveryProjection.Map(entity));
        process.Step("ResolvingContext", "Conferindo origem, data e saldo compostável sem contar a própria destinação");
        var context = await CompostDeliveryContext.ResolveAsync(db, gardenId, values, id, cancellationToken);
        if (!context.IsSuccess) return Reject(context.Error);
        var now = InstantPrecision.ForPersistence(clock.GetUtcNow());
        var changed = entity.Correct(request.ExpectedVersion, reason.Value, values, now);
        if (!changed.IsSuccess) return Reject(changed.Error);
        if (!changed.Value)
        {
            await transaction.CommitAsync(cancellationToken);
            return process.Complete(Result<CompostDeliveryResponse>.Success(CompostDeliveryProjection.Map(entity)));
        }
        db.AuditEntries.Add(AuditSnapshots.Create(gardenId, "CompostDelivery", id, await author.ResolveAsync(cancellationToken), now, before, AuditSnapshots.Capture(CompostDeliveryProjection.Map(entity)), reason.Value.Value, AuditOperation.Corrected));
        process.Step("Persisting", "Confirmando fato e auditoria na mesma transação");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        process.Event("CorrectCompostDeliveryConfirmed", "Updated", "Destinação à compostagem {ResourceId} corrigida na versão {Version}", entity.Id, entity.Version);
        return process.Complete(Result<CompostDeliveryResponse>.Success(CompostDeliveryProjection.Map(entity)));
    }
}
