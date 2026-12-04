using HortaComunitaria.Api.Features.Composting.Shared;
using HortaComunitaria.Api.Infrastructure.Endpoints;

namespace HortaComunitaria.Api.Features.Composting.CorrectCompostDelivery;

internal static class CorrectCompostDeliveryEndpoints
{
    internal static RouteGroupBuilder MapCorrectCompostDeliveryEndpoints(this RouteGroupBuilder group)
    {
        group.MapPut("/{gardenId:guid}/compost-deliveries/{id:guid}", async (Guid gardenId, Guid id, CorrectCompostDeliveryRequest request, CorrectCompostDeliveryCommandHandler handler, HttpContext context, CancellationToken cancellationToken) => (await handler.HandleAsync(gardenId, id, request, cancellationToken)).ToHttpResult(context))
            .WithName("Composting.CorrectCompostDelivery").WithTags("Compostagem")
            .WithSummary("Corrigir destinação à compostagem")
            .WithDescription("Fato de campo (Adm e Operador). Envia o formulário completo com versão esperada e motivo; o saldo da origem é conferido sem contar a própria destinação.")
            .Produces<CompostDeliveryResponse>(200).ProducesValidationProblem().ProducesProblem(404).ProducesProblem(409).ProducesProblem(500);
        return group;
    }
}
