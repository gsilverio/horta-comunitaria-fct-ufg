using HortaComunitaria.Api.Features.Composting.Shared;
using HortaComunitaria.Api.Infrastructure.Endpoints;

namespace HortaComunitaria.Api.Features.Composting.GetCompostDelivery;

internal static class GetCompostDeliveryEndpoints
{
    internal static RouteGroupBuilder MapGetCompostDeliveryEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/{gardenId:guid}/compost-deliveries/{id:guid}", async (Guid gardenId, Guid id, GetCompostDeliveryQueryHandler handler, HttpContext context, CancellationToken cancellationToken) => (await handler.HandleAsync(gardenId, id, cancellationToken)).ToHttpResult(context))
            .WithName("Composting.GetCompostDelivery").WithTags("Compostagem")
            .WithSummary("Consultar destinação à compostagem").WithDescription("Consulta (Adm e Operador), inclusive de registros invalidados.")
            .Produces<CompostDeliveryResponse>(200).ProducesValidationProblem().ProducesProblem(404).ProducesProblem(500);
        return group;
    }
}
