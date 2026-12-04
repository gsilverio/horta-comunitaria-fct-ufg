using System.Data;
using HortaComunitaria.Api.Common.Pagination;
using HortaComunitaria.Api.Common.Results;
using HortaComunitaria.Api.Domain.Composting;
using HortaComunitaria.Api.Domain.History;
using HortaComunitaria.Api.Features.Indicators.Shared;
using HortaComunitaria.Api.Infrastructure.Observability;
using HortaComunitaria.Api.Infrastructure.Persistence;
using HortaComunitaria.Api.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;

namespace HortaComunitaria.Api.Features.Indicators.GetComposting;

internal sealed record GetCompostingRequest(string? From, string? To, int Page, int PageSize, string? Origin);

internal sealed record CompostingByOrigin(CompostOrigin Origin, int Count, decimal MassKg);
internal sealed record CompostingByMonth(string Month, int Count, decimal MassKg);
internal sealed record CompostingOrigin(Guid Id, DateOnly DeliveredOn, CompostOrigin Origin, decimal MassKg, Guid? HarvestId, Guid? DryingLotId);
internal sealed record GetCompostingResponse(DateOnly From, DateOnly To, string Unit, string Definition, decimal? TotalMassKg, int Count, IReadOnlyList<CompostingByOrigin> ByOrigin, IReadOnlyList<CompostingByMonth> ByMonth, IndicatorAvailability Availability, Page<CompostingOrigin> Origins);

internal sealed class GetCompostingQueryHandler(AppDbContext db, ILogger<GetCompostingQueryHandler> logger)
{
    public async Task<Result<GetCompostingResponse>> HandleAsync(Guid gardenId, GetCompostingRequest request, CancellationToken cancellationToken)
    {
        using var process = new ProcessLog(logger, "Indicators.GetComposting", new Dictionary<string, object?> { ["GardenId"] = gardenId });
        Result<GetCompostingResponse> Reject(Error error) => process.Complete(Result<GetCompostingResponse>.Failure(error));
        var pagination = new PaginationRequest(request.Page, request.PageSize);
        var validation = pagination.Validate();
        if (!validation.IsSuccess) return Reject(validation.Error);
        var period = LocalPeriod.Create(request.From, request.To);
        if (!period.IsSuccess) return Reject(period.Error);
        var origin = EnumFilter.Parse<CompostOrigin>(request.Origin, "origin");
        if (!origin.IsSuccess) return Reject(origin.Error);
        if (gardenId == Guid.Empty) return Reject(Error.Validation("id", "Identificador inválido."));
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);
        if (!await db.Gardens.AsNoTracking().AnyAsync(x => x.Id == gardenId, cancellationToken)) return Reject(Error.NotFound());
        var range = period.Value;
        process.Step("Aggregating", "Somando destinações válidas de {From} a {To} no mesmo snapshot", range.From, range.To);

        var query = db.CompostDeliveries.AsNoTracking().Where(x => x.GardenId == gardenId && x.Validity == RecordValidity.Valid && x.DeliveredOn >= range.From && x.DeliveredOn <= range.To && (origin.Value.Value == null || x.Origin == origin.Value.Value));
        var byOrigin = await query.GroupBy(x => x.Origin).Select(g => new CompostingByOrigin(g.Key, g.Count(), g.Sum(x => x.MassKg))).ToListAsync(cancellationToken);
        var byMonth = (await query.GroupBy(x => new { x.DeliveredOn.Year, x.DeliveredOn.Month }).Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count(), Mass = g.Sum(x => x.MassKg) }).ToListAsync(cancellationToken))
            .OrderBy(x => x.Year).ThenBy(x => x.Month).Select(x => new CompostingByMonth($"{x.Year:D4}-{x.Month:D2}", x.Count, x.Mass)).ToList();
        var count = byOrigin.Sum(x => x.Count);
        var items = await query.OrderByDescending(x => x.DeliveredOn).ThenByDescending(x => x.Id).Skip(pagination.Skip).Take(pagination.PageSize).Select(x => new CompostingOrigin(x.Id, x.DeliveredOn, x.Origin, x.MassKg, x.HarvestId, x.DryingLotId)).ToListAsync(cancellationToken);
        // Toda destinação tem massa informada: o total é desconhecido só quando não há destinações no recorte.
        var response = new GetCompostingResponse(range.From, range.To, "kg",
            "Soma da massa das destinações válidas à compostagem, pela data da destinação. Água evaporada na secagem não entra: só perdas pesadas, descartes e resíduos.",
            count == 0 ? null : byOrigin.Sum(x => x.MassKg), count, byOrigin.OrderBy(x => x.Origin).ToList(), byMonth,
            IndicatorCoverage.Availability(count, count), new(items, pagination.Page, pagination.PageSize, count));
        await transaction.CommitAsync(cancellationToken);
        return process.Complete(Result<GetCompostingResponse>.Success(response), items.Count);
    }
}
