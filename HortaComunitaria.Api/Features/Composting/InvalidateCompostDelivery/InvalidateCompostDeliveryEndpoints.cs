using HortaComunitaria.Api.Features.Composting.Shared;
using HortaComunitaria.Api.Infrastructure.Endpoints;

namespace HortaComunitaria.Api.Features.Composting.InvalidateCompostDelivery;

internal static class InvalidateCompostDeliveryEndpoints
{
    internal static RouteGroupBuilder MapInvalidateCompostDeliveryEndpoints(this RouteGroupBuilder group)
    {
        group.MapPost("/{gardenId:guid}/compost-deliveries/{id:guid}/invalidation", async (Guid gardenId, Guid id, InvalidateCompostDeliveryRequest request, InvalidateCompostDeliveryCommandHandler handler, HttpContext context, CancellationToken cancellationToken) => (await handler.HandleAsync(gardenId, id, request, cancellationToken)).ToHttpResult(context))
            .WithName("Composting.InvalidateCompostDelivery").WithTags("Compostagem")
            .WithSummary("Invalidar destinação à compostagem")
            .WithDescription("Fato de campo (Adm e Operador). Retira a destinação do indicador e libera o saldo da origem, preservando o histórico.")
            .Produces<CompostDeliveryResponse>(200).ProducesValidationProblem().ProducesProblem(404).ProducesProblem(409).ProducesProblem(500);
        return group;
    }
}
