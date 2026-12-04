using System.Security.Cryptography;
using System.Text.Json.Nodes;
using HortaComunitaria.Api.Common.Results;
using HortaComunitaria.Api.Domain.Cultivation;
using HortaComunitaria.Api.Domain.History;
using HortaComunitaria.Api.Infrastructure.Identity;
using HortaComunitaria.Api.Infrastructure.Observability;
using HortaComunitaria.Api.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;

namespace HortaComunitaria.Api.Infrastructure.Persistence.Seeds;

internal sealed record HerbCatalogDocument(int SchemaVersion, HerbCatalogSpecies[] Species);
internal sealed record HerbCatalogSpecies(string Key, string CommonName, string ScientificName, string Description, HerbVisualGrowth? VisualGrowth);
internal sealed record HerbVisualGrowth(int GrowthDays, int HarvestDays, string Reference);
/// <summary>Resultado da carga: espécies criadas e cadastros manuais equivalentes incorporados.</summary>
internal sealed record CondimentaresImportResult(int Created, int Adopted);

/// <summary>
/// Carga explícita das espécies condimentares iniciais da horta (manjericão, salsa, orégano, alecrim e alho-social).
/// Offline, aditiva e auditada, no mesmo modelo do catálogo Embrapa; nunca executada pelo startup HTTP ou por migrations.
/// Prazos visuais só são gravados quando o manifesto cita a fonte técnica.
/// </summary>
internal sealed class CondimentaresCatalogSeed(AppDbContext db, TimeProvider clock, ILogger<CondimentaresCatalogSeed> logger)
{
    internal const string KeyPrefix = "fct-condimentares:";
    private const string Reason = "Importação explícita das espécies condimentares iniciais da horta.";
    private const string AdoptionReason = "Incorporação do cadastro manual equivalente ao catálogo de condimentares: chave, imagem, descrição editorial e, se ausentes, nome científico e prazos visuais.";

    internal async Task<CondimentaresImportResult> RunAsync(CancellationToken cancellationToken)
    {
        using var process = new ProcessLog(logger, "Catalog.ImportCondimentares");
        var catalog = EmbrapaCatalogSeed.ReadResource<HerbCatalogDocument>("condimentares-catalog.json");
        var images = EmbrapaCatalogSeed.ReadResource<Dictionary<string, JsonObject>>("condimentares-images.json");
        if (catalog.SchemaVersion != 1 || catalog.Species.Length == 0 || catalog.Species.Select(x => x.Key).Distinct().Count() != catalog.Species.Length)
            throw new InvalidOperationException("Manifesto de condimentares inválido.");
        var at = InstantPrecision.ForPersistence(clock.GetUtcNow());
        // Verifica toda a carga antes de abrir transação ou tocar nos registros.
        var prepared = catalog.Species.Select(item =>
        {
            if (!images.TryGetValue(item.Key, out var source)) throw new InvalidOperationException($"Imagem ausente: {item.Key}.");
            var image = source.DeepClone().AsObject();
            if (image["reviewed"]?.GetValue<bool>() != true) throw new InvalidOperationException($"Imagem não revisada: {item.Key}.");
            var base64 = image["base64"]!.GetValue<string>();
            var hash = Convert.ToHexStringLower(SHA256.HashData(Convert.FromBase64String(base64)));
            if (hash != image["sha256"]!.GetValue<string>()) throw new InvalidOperationException("Hash de imagem divergente.");
            image.Remove("base64");
            var result = Species.Create(item.CommonName, item.ScientificName, item.Description);
            if (!result.IsSuccess) throw new InvalidOperationException(result.Error.Message);
            var species = result.Value;
            species.InitializeCatalog(KeyPrefix + item.Key, base64, image.ToJsonString());
            if (item.VisualGrowth is { } growth)
            {
                var reason = ChangeReason.Create($"Prazos visuais da carga inicial. Fonte: {growth.Reference}");
                if (!reason.IsSuccess) throw new InvalidOperationException(reason.Error.Message);
                var configured = species.ConfigureVisualGrowth(species.Version, reason.Value, at, growth.GrowthDays, growth.HarvestDays);
                if (!configured.IsSuccess) throw new InvalidOperationException(configured.Error.Message);
            }
            return (Item: item, Entity: species, ImageHash: hash);
        }).ToArray();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await WriteLocks.CatalogsAsync(db, cancellationToken);
        var actor = await db.Users.AsNoTracking().Where(x => x.IsActive && x.Profile == UserProfile.Administrator)
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException("Nenhum administrador ativo; execute --bootstrap-admin antes da importação.");
        int created = 0, adopted = 0;
        process.Step("ImportingCatalog", "Conferindo identidades editoriais, incorporando cadastros manuais equivalentes e importando espécies ausentes");
        foreach (var (item, candidate, imageHash) in prepared)
        {
            if (await db.Species.AnyAsync(x => x.CatalogKey == candidate.CatalogKey, cancellationToken)) continue;
            var authored = item.ScientificName + " ";
            var manual = await db.Species.Where(x => x.CatalogKey == null &&
                    (x.CommonName == item.CommonName || x.ScientificName == item.ScientificName || x.ScientificName!.StartsWith(authored)))
                .Take(2).ToListAsync(cancellationToken);
            if (manual.Count > 0)
            {
                // Só incorpora o cadastro manual inequívoco: único, ativo, mesmo nome comum e mesmo binômio científico (autoria ignorada) ou nome científico ausente.
                // Homônimos, divergências ou cadastros inativos continuam desfazendo a carga inteira até a conciliação.
                var existing = manual[0];
                if (manual.Count > 1 || !existing.IsActive || existing.CommonName != item.CommonName ||
                    (existing.ScientificName is not null && Binomial(existing.ScientificName) != Binomial(item.ScientificName)))
                    throw new InvalidOperationException($"Cadastro manual correspondente a {item.CommonName}; concilie antes de importar.");
                var before = Snapshot(existing, null);
                existing.AdoptCatalog(candidate.CatalogKey!, candidate.ImageBase64!, candidate.ImageMetadataJson!, candidate.ScientificName, candidate.Description, at,
                    candidate.VisualGrowthDays, candidate.VisualHarvestDays);
                var adoptionReason = item.VisualGrowth is { } source
                    ? $"{AdoptionReason} Fonte dos prazos visuais, quando aplicados: {source.Reference}"
                    : AdoptionReason;
                db.AuditEntries.Add(AuditSnapshots.Create(null, "Species", existing.Id, actor, at, before, Snapshot(existing, imageHash, item.VisualGrowth?.Reference),
                    adoptionReason, AuditOperation.Corrected));
                adopted++;
                continue;
            }
            db.Species.Add(candidate);
            db.AuditEntries.Add(AuditSnapshots.Create(null, "Species", candidate.Id, actor, at, null,
                Snapshot(candidate, imageHash, item.VisualGrowth?.Reference), Reason));
            created++;
        }
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        process.Event("CondimentaresCatalogImported", "Succeeded",
            "Catálogo de condimentares importado: {SpeciesCreated} espécies novas e {SpeciesAdopted} cadastros manuais incorporados", created, adopted);
        process.Complete(Result<Unit>.Success(new()));
        return new(created, adopted);
    }

    /// <summary>Gênero e epíteto, sem autoria: "Origanum vulgare L." e "Origanum vulgare" são o mesmo táxon.</summary>
    private static string Binomial(string scientificName) =>
        string.Join(' ', scientificName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2)).ToLowerInvariant();

    private static string Snapshot(Species species, string? imageHash, string? visualGrowthReference = null) =>
        AuditSnapshots.Capture(new { species.Id, species.CommonName, species.ScientificName, species.Description, species.CatalogKey, species.VisualGrowthDays, species.VisualHarvestDays, species.IsActive, species.Version, ImageSha256 = imageHash, VisualGrowthReference = visualGrowthReference });
}
