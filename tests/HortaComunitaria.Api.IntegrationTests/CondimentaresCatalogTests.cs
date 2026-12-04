using System.Net.Http.Json;
using System.Text.Json;
using HortaComunitaria.Api.Domain.Cultivation;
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
        Assert.Equal(5, await seed.RunAsync(default));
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
        Assert.Equal(0, await seed.RunAsync(default));
        var client = factory.CreateClient();
        var image = await client.GetFromJsonAsync<JsonElement>($"/api/v1/species/{basil}/image");
        Assert.StartsWith("https://commons.wikimedia.org/", image.GetProperty("sourceUrl").GetString());
        Assert.False(string.IsNullOrWhiteSpace(image.GetProperty("license").GetString()));
    }

    [Fact]
    public async Task Import_rolls_back_when_a_manual_species_has_the_same_name()
    {
        await using var factory = await postgres.CreateFactoryAsync();
        await factory.WithDbAsync(async db =>
        {
            db.Species.Add(Species.Create("Salsa", null, null).Value);
            await db.SaveChangesAsync();
        });
        using var scope = factory.Services.CreateScope();
        var seed = ActivatorUtilities.CreateInstance<CondimentaresCatalogSeed>(scope.ServiceProvider);
        await Assert.ThrowsAsync<InvalidOperationException>(() => seed.RunAsync(default));
        await factory.WithDbAsync(async db => Assert.Equal(0, await db.Species.CountAsync(x => x.CatalogKey != null)));
    }
}
