using HortaComunitaria.Api.Common.Results;
using HortaComunitaria.Api.Infrastructure.Identity;
using HortaComunitaria.Api.Infrastructure.Observability;
using HortaComunitaria.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HortaComunitaria.Api.Features.Cultivation.RemoveSpeciesFavorite;

/// <summary>Remove a espécie dos favoritos do usuário autenticado. Remover o que não está marcado não muda nada.</summary>
internal sealed class RemoveSpeciesFavoriteCommandHandler(AppDbContext db, CurrentAuthor author, ILogger<RemoveSpeciesFavoriteCommandHandler> logger)
{
    public async Task<Result<Unit>> HandleAsync(Guid speciesId, CancellationToken cancellationToken)
    {
        using var process = new ProcessLog(logger, "Cultivation.RemoveSpeciesFavorite", new Dictionary<string, object?> { ["SpeciesId"] = speciesId });
        var user = await author.ResolveAsync(cancellationToken);
        process.Step("Persisting", "Removendo a marcação de favorita");
        await db.SpeciesFavorites.Where(x => x.UserId == user && x.SpeciesId == speciesId).ExecuteDeleteAsync(cancellationToken);
        return process.Complete(Result<Unit>.Success(new()));
    }
}
