using HortaComunitaria.Api.Common.Results;
using HortaComunitaria.Api.Common.Pagination;
using HortaComunitaria.Api.Domain.Cultivation;
using HortaComunitaria.Api.Infrastructure.Identity;
using HortaComunitaria.Api.Infrastructure.Persistence;
using HortaComunitaria.Api.Infrastructure.Observability;
using Microsoft.EntityFrameworkCore;

using HortaComunitaria.Api.Features.Cultivation.Shared;
namespace HortaComunitaria.Api.Features.Cultivation.ListSpecies;

/// <summary>Item da lista de espécies, com a marcação de favorita da pessoa autenticada.</summary>
internal sealed record SpeciesListItemResponse(Guid Id, string CommonName, string? ScientificName, string? Description, bool IsActive, int Version, DateTimeOffset? UpdatedAt, string? ImageUrl, int? VisualGrowthDays, int? VisualHarvestDays, bool IsFavorite);

internal sealed class ListSpeciesQueryHandler(AppDbContext db, CurrentAuthor author, ILogger<ListSpeciesQueryHandler> logger)
{
    public async Task<Result<Page<SpeciesListItemResponse>>> HandleAsync(PaginationRequest pagination, bool? isActive, CancellationToken cancellationToken)
    {
        using var process = new ProcessLog(logger, "Cultivation.ListSpecies", new Dictionary<string, object?> { });
        Result<Page<SpeciesListItemResponse>> Reject(Error error) => process.Complete(Result<Page<SpeciesListItemResponse>>.Failure(error));
        var valid = pagination.Validate();
        if (!valid.IsSuccess) return Reject(valid.Error);
        process.Step("Querying", "Consultando cadastro e registros históricos preservados");
        var query = db.Species.AsNoTracking().Where(x => (isActive == null || x.IsActive == isActive));
        var user = await author.ResolveAsync(cancellationToken);
        var count = await query.CountAsync(cancellationToken);
        // Favoritas da pessoa primeiro; dentro de cada grupo, ordem alfabética estável com desempate por ID.
        var items = await query
            .Select(x => new { Species = x, IsFavorite = db.SpeciesFavorites.Any(f => f.UserId == user && f.SpeciesId == x.Id) })
            .OrderByDescending(x => x.IsFavorite).ThenBy(x => x.Species.CommonName).ThenBy(x => x.Species.Id)
            .Skip(pagination.Skip).Take(pagination.PageSize)
            .Select(x => new SpeciesListItemResponse(x.Species.Id, x.Species.CommonName, x.Species.ScientificName, x.Species.Description, x.Species.IsActive, x.Species.Version, x.Species.UpdatedAt,
                x.Species.ImageBase64 == null ? null : "/api/v1/species/" + x.Species.Id + "/image", x.Species.VisualGrowthDays, x.Species.VisualHarvestDays, x.IsFavorite))
            .ToListAsync(cancellationToken);
        return process.Complete(Result<Page<SpeciesListItemResponse>>.Success(new(items, pagination.Page, pagination.PageSize, count)), items.Count);
    }
}
