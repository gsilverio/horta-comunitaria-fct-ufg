using HortaComunitaria.Api.Features.Composting.Shared;
using HortaComunitaria.Api.Infrastructure.Endpoints;

namespace HortaComunitaria.Api.Features.Composting.RegisterCompostDelivery;

internal static class RegisterCompostDeliveryEndpoints
{
    internal static RouteGroupBuilder MapRegisterCompostDeliveryEndpoints(this RouteGroupBuilder group)
    {
        group.MapPost("/{gardenId:guid}/compost-deliveries", async (Guid gardenId, RegisterCompostDeliveryRequest request, RegisterCompostDeliveryCommandHandler handler, HttpContext context, CancellationToken cancellationToken) => (await handler.HandleAsync(gardenId, request, cancellationToken)).ToHttpResult(context, value => value.Created ? Results.Created($"/api/v1/gardens/{gardenId}/compost-deliveries/{value.Detail.Id}", value.Detail) : Results.Ok(value.Detail)))
            .WithName("Composting.RegisterCompostDelivery").WithTags("Compostagem")
            .WithSummary("Registrar destinação à compostagem")
            .WithDescription("Fato de campo (Adm e Operador). Massa em kg com até 3 casas. Origem HarvestLoss exige harvestId e respeita fresca − aproveitável; DryingDiscard exige dryingLotId de lote concluído e respeita a massa seca; GardenResidue e Other não têm vínculo. Autoria atribuída pelo servidor.")
            .Produces<CompostDeliveryResponse>(201).Produces<CompostDeliveryResponse>(200).ProducesValidationProblem().ProducesProblem(404).ProducesProblem(409).ProducesProblem(500);
        return group;
    }
}
