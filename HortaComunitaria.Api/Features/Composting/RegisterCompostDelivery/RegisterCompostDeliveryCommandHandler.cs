using System.Text.Json.Serialization;
using HortaComunitaria.Api.Common.Results;
using HortaComunitaria.Api.Domain.Composting;
using HortaComunitaria.Api.Features.Composting.Shared;
using HortaComunitaria.Api.Infrastructure.Identity;
using HortaComunitaria.Api.Infrastructure.Observability;
using HortaComunitaria.Api.Infrastructure.Persistence;
using HortaComunitaria.Api.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;

namespace HortaComunitaria.Api.Features.Composting.RegisterCompostDelivery;

internal sealed record RegisterCompostDeliveryRequest([property: JsonRequired] Guid OperationId, [property: JsonRequired] DateOnly DeliveredOn, [property: JsonRequired] decimal MassKg, [property: JsonRequired] CompostOrigin Origin, Guid? HarvestId, Guid? DryingLotId, Guid? ResponsibleParticipantId, string? Notes);

internal sealed class RegisterCompostDeliveryCommandHandler(AppDbContext db, CurrentAuthor author, TimeProvider clock, ILogger<RegisterCompostDeliveryCommandHandler> logger)
{
    public async Task<Result<CreatedCompostDeliveryResponse>> HandleAsync(Guid gardenId, RegisterCompostDeliveryRequest request, CancellationToken cancellationToken)
    {
        using var process = new ProcessLog(logger, "Composting.RegisterCompostDelivery", new Dictionary<string, object?> { ["GardenId"] = gardenId, ["OperationId"] = request.OperationId });
        Result<CreatedCompostDeliveryResponse> Reject(Error error) => process.Complete(Result<CreatedCompostDeliveryResponse>.Failure(error));
        if (gardenId == Guid.Empty) return Reject(Error.Validation("id", "Identificador inválido."));
        if (request.OperationId == Guid.Empty) return Reject(Error.Validation("operationId", "Chave de operação obrigatória."));
        var proposed = CompostDeliveryValues.Create(request.DeliveredOn, request.MassKg, request.Origin, request.HarvestId, request.DryingLotId, request.ResponsibleParticipantId, request.Notes);
        if (!proposed.IsSuccess) return Reject(proposed.Error);
        var values = proposed.Value;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await WriteLocks.GardenAsync(db, gardenId, cancellationToken);
        process.Step("CheckingOperation", "Conferindo operação e contexto sob proteção transacional");
        var payload = AuditSnapshots.Capture(values);
        var existing = await db.CompostDeliveries.AsNoTracking().SingleOrDefaultAsync(x => x.GardenId == gardenId && x.OperationId == request.OperationId, cancellationToken);
        if (existing is not null)
        {
            using var original = System.Text.Json.JsonDocument.Parse(existing.CreationPayload);
            using var candidatePayload = System.Text.Json.JsonDocument.Parse(payload);
            if (!System.Text.Json.JsonElement.DeepEquals(original.RootElement, candidatePayload.RootElement)) return Reject(new("record.operation_conflict", "Chave de operação já usada com outro conteúdo.", ErrorCategory.Conflict));
            await transaction.CommitAsync(cancellationToken);
            return process.Complete(Result<CreatedCompostDeliveryResponse>.Success(new(false, CompostDeliveryProjection.Map(existing))));
        }
        if (!await db.Gardens.AnyAsync(x => x.Id == gardenId && x.IsActive, cancellationToken)) return Reject(Error.NotFound());
        process.Step("ResolvingContext", "Conferindo origem, data e saldo compostável");
        var context = await CompostDeliveryContext.ResolveAsync(db, gardenId, values, Guid.Empty, cancellationToken);
        if (!context.IsSuccess) return Reject(context.Error);
        var now = InstantPrecision.ForPersistence(clock.GetUtcNow());
        var candidate = CompostDelivery.Create(gardenId, request.OperationId, values, await author.ResolveAsync(cancellationToken), now, payload);
        if (!candidate.IsSuccess) return Reject(candidate.Error);
        var entity = candidate.Value;
        db.CompostDeliveries.Add(entity);
        db.AuditEntries.Add(AuditSnapshots.Create(gardenId, "CompostDelivery", entity.Id, entity.RecordedByUserId, now, null, AuditSnapshots.Capture(CompostDeliveryProjection.Map(entity))));
        process.Step("Persisting", "Confirmando fato e auditoria na mesma transação");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        process.Event("RegisterCompostDeliveryConfirmed", "Created", "Destinação à compostagem {ResourceId} registrada na versão {Version}", entity.Id, entity.Version);
        return process.Complete(Result<CreatedCompostDeliveryResponse>.Success(new(true, CompostDeliveryProjection.Map(entity))));
    }
}
