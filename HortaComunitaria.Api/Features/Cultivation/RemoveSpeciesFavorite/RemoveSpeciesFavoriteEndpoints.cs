using HortaComunitaria.Api.Infrastructure.Endpoints;

namespace HortaComunitaria.Api.Features.Cultivation.RemoveSpeciesFavorite;

internal static class RemoveSpeciesFavoriteEndpoints
{
    internal static RouteGroupBuilder MapRemoveSpeciesFavoriteEndpoints(this RouteGroupBuilder group)
    {
        // Preferência pessoal: vale para Adm e Operador, sem alterar o catálogo.
        group.MapDelete("/species/{id:guid}/favorite", async (Guid id, RemoveSpeciesFavoriteCommandHandler handler, HttpContext context, CancellationToken cancellationToken) => (await handler.HandleAsync(id, cancellationToken)).ToHttpResult(context, _ => Results.NoContent()))
            .WithName("Cultivation.RemoveSpeciesFavorite").WithTags("Cultivo e produção")
            .WithSummary("Desfavoritar espécie").WithDescription("Remove a espécie dos favoritos da pessoa autenticada. Remover o que não está marcado não muda nada.")
            .Produces(204).ProducesProblem(500);
        return group;
    }
}
