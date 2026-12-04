using System.Text.Json.Serialization;
using HortaComunitaria.Api.Common.Results;
using HortaComunitaria.Api.Domain.History;
using HortaComunitaria.Api.Features.Composting.Shared;
using HortaComunitaria.Api.Infrastructure.Identity;
using HortaComunitaria.Api.Infrastructure.Observability;
using HortaComunitaria.Api.Infrastructure.Persistence;
using HortaComunitaria.Api.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;

namespace HortaComunitaria.Api.Features.Composting.InvalidateCompostDelivery;

internal sealed record InvalidateCompostDeliveryRequest([property: JsonRequired] int ExpectedVersion, [property: JsonRequired] string Reason);

internal sealed class InvalidateCompostDeliveryCommandHandler(AppDbContext db, CurrentAuthor author, TimeProvider clock, ILogger<InvalidateCompostDeliveryCommandHandler> logger)
{
    public async Task<Result<CompostDeliveryResponse>> HandleAsync(Guid gardenId, Guid id, InvalidateCompostDeliveryRequest request, CancellationToken cancellationToken)
    {
        using var process = new ProcessLog(logger, "Composting.InvalidateCompostDelivery", new Dictionary<string, object?> { ["GardenId"] = gardenId, ["ResourceId"] = id, ["ExpectedVersion"] = request.ExpectedVersion });
        Result<CompostDeliveryResponse> Reject(Error error) => process.Complete(Result<CompostDeliveryResponse>.Failure(error));
        if (gardenId == Guid.Empty || id == Guid.Empty) return Reject(Error.Validation("id", "Identificador inválido."));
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
        var now = InstantPrecision.ForPersistence(clock.GetUtcNow());
        var changed = entity.Invalidate(request.ExpectedVersion, reason.Value, now);
        if (!changed.IsSuccess) return Reject(changed.Error);
        db.AuditEntries.Add(AuditSnapshots.Create(gardenId, "CompostDelivery", id, await author.ResolveAsync(cancellationToken), now, before, AuditSnapshots.Capture(CompostDeliveryProjection.Map(entity)), reason.Value.Value, AuditOperation.Invalidated));
        process.Step("Persisting", "Confirmando invalidação e auditoria na mesma transação");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        process.Event("InvalidateCompostDeliveryConfirmed", "Invalidated", "Destinação à compostagem {ResourceId} invalidada na versão {Version}", entity.Id, entity.Version);
        return process.Complete(Result<CompostDeliveryResponse>.Success(CompostDeliveryProjection.Map(entity)));
    }
}
