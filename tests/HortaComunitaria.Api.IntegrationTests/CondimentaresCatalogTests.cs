using System.Net.Http.Json;
using System.Text.Json;
using HortaComunitaria.Api.Domain.Cultivation;
using HortaComunitaria.Api.Domain.History;
using HortaComunitaria.Api.Infrastructure.Persistence.Seeds;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HortaComunitaria.Api.IntegrationTests;

public sealed class CondimentaresCatalogTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    [Fact]
    public async Task Import_creates_the_five_herbs_with_images_timings_and_audit_and_is_idempotent()
    {
        await using var factory = await postgres.CreateFactoryAsync();
        using var scope = factory.Services.CreateScope();
        var seed = ActivatorUtilities.CreateInstance<CondimentaresCatalogSeed>(scope.ServiceProvider);
        Assert.Equal(new(5, 0), await seed.RunAsync(default));
        Guid basil = default;
        await factory.WithDbAsync(async db =>
        {
            var species = await db.Species.Where(x => x.CatalogKey!.StartsWith("fct-condimentares:")).ToListAsync();
            Assert.Equal(["Alecrim", "Alho-social", "Manjericão", "Orégano", "Salsa"], species.Select(x => x.CommonName).Order());
            Assert.All(species, x => Assert.NotNull(x.ImageBase64));
            // Prazos só onde a fonte técnica foi citada.
            Assert.Equal((23, 45), (species.Single(x => x.CommonName == "Manjericão").VisualGrowthDays, species.Single(x => x.CommonName == "Manjericão").VisualHarvestDays));
            Assert.Equal(65, species.Single(x => x.CommonName == "Salsa").VisualHarvestDays);
            Assert.Equal(80, species.Single(x => x.CommonName == "Orégano").VisualHarvestDays);
            Assert.Null(species.Single(x => x.CommonName == "Alecrim").VisualHarvestDays);
            Assert.Null(species.Single(x => x.CommonName == "Alho-social").VisualHarvestDays);
            Assert.Equal(0, await db.Cultivars.CountAsync());
            Assert.Equal(5, await db.AuditEntries.CountAsync(x => x.EntityType == "Species" && x.UserId == DemoIds.Administrator));
            basil = species.Single(x => x.CommonName == "Manjericão").Id;
        });
        Assert.Equal(new(0, 0), await seed.RunAsync(default));
        var client = factory.CreateClient();
        var image = await client.GetFromJsonAsync<JsonElement>($"/api/v1/species/{basil}/image");
        Assert.StartsWith("https://commons.wikimedia.org/", image.GetProperty("sourceUrl").GetString());
        Assert.False(string.IsNullOrWhiteSpace(image.GetProperty("license").GetString()));
    }

    [Fact]
    public async Task Import_adopts_an_equivalent_manual_species_preserving_its_identity()
    {
        await using var factory = await postgres.CreateFactoryAsync();
        var oregano = Species.Create("Orégano", "Origanum vulgare L.", "Família Lamiaceae").Value;
        var parsley = Species.Create("Salsa", null, null).Value;
        await factory.WithDbAsync(async db =>
        {
            db.Species.AddRange(oregano, parsley);
            await db.SaveChangesAsync();
        });
        using var scope = factory.Services.CreateScope();
        var seed = ActivatorUtilities.CreateInstance<CondimentaresCatalogSeed>(scope.ServiceProvider);
        Assert.Equal(new(3, 2), await seed.RunAsync(default));
        await factory.WithDbAsync(async db =>
        {
            Assert.Equal(5, await db.Species.CountAsync());
            var adopted = await db.Species.SingleAsync(x => x.Id == oregano.Id);
            Assert.Equal("fct-condimentares:oregano", adopted.CatalogKey);
            Assert.NotNull(adopted.ImageBase64);
            Assert.NotEqual("Família Lamiaceae", adopted.Description);
            Assert.Equal((40, 80), (adopted.VisualGrowthDays, adopted.VisualHarvestDays));
            Assert.Equal(2, adopted.Version);
            Assert.Equal("Origanum vulgare L.", adopted.ScientificName);
            var filled = await db.Species.SingleAsync(x => x.Id == parsley.Id);
            Assert.Equal("fct-condimentares:salsa", filled.CatalogKey);
            Assert.Equal("Petroselinum crispum", filled.ScientificName);
            var audit = await db.AuditEntries.SingleAsync(x => x.EntityKey == oregano.Id);
            Assert.Equal(AuditOperation.Corrected, audit.Operation);
            Assert.Contains("Família Lamiaceae", audit.Before);
            Assert.Equal(DemoIds.Administrator, audit.UserId);
        });
        Assert.Equal(new(0, 0), await seed.RunAsync(default));
    }

    [Fact]
    public async Task Import_rolls_back_when_a_manual_species_diverges_from_the_catalog()
    {
        await using var factory = await postgres.CreateFactoryAsync();
        await factory.WithDbAsync(async db =>
        {
            db.Species.Add(Species.Create("Salsa", "Petroselinum hortense", null).Value);
            await db.SaveChangesAsync();
        });
        using var scope = factory.Services.CreateScope();
        var seed = ActivatorUtilities.CreateInstance<CondimentaresCatalogSeed>(scope.ServiceProvider);
        await Assert.ThrowsAsync<InvalidOperationException>(() => seed.RunAsync(default));
        await factory.WithDbAsync(async db => Assert.Equal(0, await db.Species.CountAsync(x => x.CatalogKey != null)));
    }
}
