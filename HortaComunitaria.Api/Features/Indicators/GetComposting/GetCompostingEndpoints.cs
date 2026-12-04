using HortaComunitaria.Api.Common.Pagination;
using HortaComunitaria.Api.Infrastructure.Endpoints;

namespace HortaComunitaria.Api.Features.Indicators.GetComposting;

internal static class GetCompostingEndpoints
{
    internal static RouteGroupBuilder MapGetCompostingEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/{gardenId:guid}/indicators/composting", async (Guid gardenId, string? from, string? to, string? origin,
            GetCompostingQueryHandler handler, HttpContext context, CancellationToken cancellationToken, int page = 1, int pageSize = PaginationRequest.DefaultPageSize) =>
            (await handler.HandleAsync(gardenId, new(from, to, page, pageSize, origin), cancellationToken)).ToHttpResult(context))
            .RequireDatePeriod().WithName("Indicators.GetComposting").WithTags("Indicadores").WithSummary("Consultar massa destinada à compostagem")
            .WithDescription("Total em kg das destinações válidas no período (data da destinação), por origem e por mês (yyyy-MM). Filtro opcional origin. Hipótese do protótipo sujeita à PO. Paginação não altera totais.")
            .Produces<GetCompostingResponse>().ProducesValidationProblem().ProducesProblem(404).ProducesProblem(500);
        return group;
    }
}
