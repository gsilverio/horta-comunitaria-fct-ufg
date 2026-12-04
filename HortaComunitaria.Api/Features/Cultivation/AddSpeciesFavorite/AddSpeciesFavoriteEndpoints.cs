using HortaComunitaria.Api.Infrastructure.Endpoints;

namespace HortaComunitaria.Api.Features.Cultivation.AddSpeciesFavorite;

internal static class AddSpeciesFavoriteEndpoints
{
    internal static RouteGroupBuilder MapAddSpeciesFavoriteEndpoints(this RouteGroupBuilder group)
    {
        // Preferência pessoal: vale para Adm e Operador, sem alterar o catálogo.
        group.MapPut("/species/{id:guid}/favorite", async (Guid id, AddSpeciesFavoriteCommandHandler handler, HttpContext context, CancellationToken cancellationToken) => (await handler.HandleAsync(id, cancellationToken)).ToHttpResult(context, _ => Results.NoContent()))
            .WithName("Cultivation.AddSpeciesFavorite").WithTags("Cultivo e produção")
            .WithSummary("Favoritar espécie").WithDescription("Marca a espécie como favorita da pessoa autenticada; favoritas aparecem primeiro na lista de espécies. Repetir a marcação não muda nada.")
            .Produces(204).ProducesProblem(404).ProducesProblem(500);
        return group;
    }
}
