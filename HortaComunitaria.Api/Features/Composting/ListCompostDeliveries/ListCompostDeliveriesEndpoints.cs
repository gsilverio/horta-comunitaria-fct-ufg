using HortaComunitaria.Api.Common.Pagination;
using HortaComunitaria.Api.Features.Composting.Shared;
using HortaComunitaria.Api.Infrastructure.Endpoints;

namespace HortaComunitaria.Api.Features.Composting.ListCompostDeliveries;

internal static class ListCompostDeliveriesEndpoints
{
    internal static RouteGroupBuilder MapListCompostDeliveriesEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/{gardenId:guid}/compost-deliveries", async (Guid gardenId, ListCompostDeliveriesQueryHandler handler, HttpContext context, CancellationToken cancellationToken, string? from = null, string? to = null, int page = 1, int pageSize = PaginationRequest.DefaultPageSize, string? validity = null, string? origin = null, Guid? harvestId = null, Guid? dryingLotId = null) => (await handler.HandleAsync(gardenId, new ListCompostDeliveriesRequest(from, to, page, pageSize, validity, origin, harvestId, dryingLotId), cancellationToken)).ToHttpResult(context))
            .RequireDatePeriod().WithName("Composting.ListCompostDeliveries").WithTags("Compostagem")
            .WithSummary("Listar destinações à compostagem")
            .WithDescription("Consulta (Adm e Operador) pela data da destinação. Filtros opcionais: validity (Valid, Invalid), origin (HarvestLoss, DryingDiscard, GardenResidue, Other), harvestId e dryingLotId.")
            .Produces<Page<CompostDeliveryResponse>>(200).ProducesValidationProblem().ProducesProblem(404).ProducesProblem(500);
        return group;
    }
}
