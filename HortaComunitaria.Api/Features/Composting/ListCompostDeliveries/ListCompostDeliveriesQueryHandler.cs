using HortaComunitaria.Api.Common.Pagination;
using HortaComunitaria.Api.Common.Results;
using HortaComunitaria.Api.Domain.Composting;
using HortaComunitaria.Api.Domain.History;
using HortaComunitaria.Api.Features.Composting.Shared;
using HortaComunitaria.Api.Infrastructure.Observability;
using HortaComunitaria.Api.Infrastructure.Persistence;
using HortaComunitaria.Api.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;

namespace HortaComunitaria.Api.Features.Composting.ListCompostDeliveries;

internal sealed record ListCompostDeliveriesRequest(string? From, string? To, int Page, int PageSize, string? Validity, string? Origin, Guid? HarvestId, Guid? DryingLotId);

internal sealed class ListCompostDeliveriesQueryHandler(AppDbContext db, ILogger<ListCompostDeliveriesQueryHandler> logger)
{
    public async Task<Result<Page<CompostDeliveryResponse>>> HandleAsync(Guid gardenId, ListCompostDeliveriesRequest request, CancellationToken cancellationToken)
    {
        using var process = new ProcessLog(logger, "Composting.ListCompostDeliveries", new Dictionary<string, object?> { ["GardenId"] = gardenId });
        Result<Page<CompostDeliveryResponse>> Reject(Error error) => process.Complete(Result<Page<CompostDeliveryResponse>>.Failure(error));
        if (gardenId == Guid.Empty) return Reject(Error.Validation("id", "Identificador inválido."));
        var pagination = new PaginationRequest(request.Page, request.PageSize);
        var valid = pagination.Validate();
        if (!valid.IsSuccess) return Reject(valid.Error);
        var period = LocalPeriod.Create(request.From, request.To);
        if (!period.IsSuccess) return Reject(period.Error with { Code = "record.invalid_period" });
        var validity = EnumFilter.Parse<RecordValidity>(request.Validity, "validity");
        if (!validity.IsSuccess) return Reject(validity.Error);
        var origin = EnumFilter.Parse<CompostOrigin>(request.Origin, "origin");
        if (!origin.IsSuccess) return Reject(origin.Error);
        if (request.HarvestId == Guid.Empty) return Reject(Error.Validation("harvestId", "Identificador inválido."));
        if (request.DryingLotId == Guid.Empty) return Reject(Error.Validation("dryingLotId", "Identificador inválido."));
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, cancellationToken);
        if (!await db.Gardens.AsNoTracking().AnyAsync(x => x.Id == gardenId, cancellationToken)) return Reject(Error.NotFound());
        process.Step("Querying", "Consultando destinações do período e filtros antes da paginação");
        var query = db.CompostDeliveries.AsNoTracking().Where(x => x.GardenId == gardenId && x.DeliveredOn >= period.Value.From && x.DeliveredOn <= period.Value.To
            && (validity.Value.Value == null || x.Validity == validity.Value.Value) && (origin.Value.Value == null || x.Origin == origin.Value.Value)
            && (request.HarvestId == null || x.HarvestId == request.HarvestId) && (request.DryingLotId == null || x.DryingLotId == request.DryingLotId));
        var count = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(x => x.DeliveredOn).ThenByDescending(x => x.Id).Skip(pagination.Skip).Take(pagination.PageSize).Select(CompostDeliveryProjection.Select).ToListAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return process.Complete(Result<Page<CompostDeliveryResponse>>.Success(new(items, pagination.Page, pagination.PageSize, count)), items.Count);
    }
}
