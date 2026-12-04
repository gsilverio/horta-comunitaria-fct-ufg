using HortaComunitaria.Api.Common.Pagination;
using HortaComunitaria.Api.Infrastructure.Endpoints;

namespace HortaComunitaria.Api.Features.Composting.ListCompostDeliveryHistory;

internal static class ListCompostDeliveryHistoryEndpoints
{
    internal static RouteGroupBuilder MapListCompostDeliveryHistoryEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/{gardenId:guid}/compost-deliveries/{id:guid}/history", async (Guid gardenId, Guid id, ListCompostDeliveryHistoryQueryHandler handler, HttpContext context, CancellationToken cancellationToken, int page = 1, int pageSize = PaginationRequest.DefaultPageSize) => (await handler.HandleAsync(gardenId, id, new PaginationRequest(page, pageSize), cancellationToken)).ToHttpResult(context))
            .WithName("Composting.ListCompostDeliveryHistory").WithTags("Compostagem")
            .WithSummary("Listar histórico da destinação à compostagem").WithDescription("Consulta (Adm e Operador) da inclusão, correções e invalidação, com motivo e valores antes/depois.")
            .Produces<Page<CompostDeliveryHistoryResponse>>(200).ProducesValidationProblem().ProducesProblem(404).ProducesProblem(500);
        return group;
    }
}
