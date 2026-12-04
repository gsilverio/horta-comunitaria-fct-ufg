using HortaComunitaria.Api.Common.Results;
using HortaComunitaria.Api.Domain.Cultivation;
using HortaComunitaria.Api.Infrastructure.Identity;
using HortaComunitaria.Api.Infrastructure.Observability;
using HortaComunitaria.Api.Infrastructure.Persistence;
using HortaComunitaria.Api.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HortaComunitaria.Api.Features.Cultivation.AddSpeciesFavorite;

/// <summary>Marca a espécie como favorita do usuário autenticado. Repetir a marcação não muda nada.</summary>
internal sealed class AddSpeciesFavoriteCommandHandler(AppDbContext db, CurrentAuthor author, TimeProvider clock, ILogger<AddSpeciesFavoriteCommandHandler> logger)
{
    public async Task<Result<Unit>> HandleAsync(Guid speciesId, CancellationToken cancellationToken)
    {
        using var process = new ProcessLog(logger, "Cultivation.AddSpeciesFavorite", new Dictionary<string, object?> { ["SpeciesId"] = speciesId });
        var user = await author.ResolveAsync(cancellationToken);
        process.Step("CheckingContext", "Conferindo espécie ativa e marcação existente");
        if (!await db.Species.AnyAsync(x => x.Id == speciesId && x.IsActive, cancellationToken))
            return process.Complete(Result<Unit>.Failure(Error.NotFound()));
        if (await db.SpeciesFavorites.AnyAsync(x => x.UserId == user && x.SpeciesId == speciesId, cancellationToken))
            return process.Complete(Result<Unit>.Success(new()));
        db.SpeciesFavorites.Add(SpeciesFavorite.Create(user, speciesId, InstantPrecision.ForPersistence(clock.GetUtcNow())));
        process.Step("Persisting", "Salvando a espécie favorita");
        try { await db.SaveChangesAsync(cancellationToken); }
        // Duas marcações simultâneas da mesma pessoa: a chave composta mantém uma só, e o resultado é o mesmo.
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }) { }
        return process.Complete(Result<Unit>.Success(new()));
    }
}
