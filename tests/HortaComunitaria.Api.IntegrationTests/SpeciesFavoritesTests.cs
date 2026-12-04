using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HortaComunitaria.Api.Domain.Cultivation;
using HortaComunitaria.Api.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace HortaComunitaria.Api.IntegrationTests;

public sealed class SpeciesFavoritesTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private static async Task<string[]> NamesAsync(HttpClient client, string query = "?page=1&pageSize=100&isActive=true")
    {
        var page = await client.GetFromJsonAsync<JsonElement>("/api/v1/species" + query);
        return page.GetProperty("items").EnumerateArray().Select(x => (x.GetProperty("isFavorite").GetBoolean() ? "*" : "") + x.GetProperty("commonName").GetString()).ToArray();
    }

    [Fact]
    public async Task Favorites_are_personal_listed_first_and_toggle_idempotently()
    {
        await using var factory = await postgres.CreateFactoryAsync();
        var ids = new Dictionary<string, Guid>();
        await factory.WithDbAsync(async db =>
        {
            foreach (var name in new[] { "Alface", "Manjericão", "Salsa", "Tomate" })
            {
                var species = Species.Create(name, null, null).Value;
                db.Species.Add(species); ids[name] = species.Id;
            }
            await db.SaveChangesAsync();
        });
        using var admin = factory.CreateClient();
        using var operatorClient = factory.CreateClient(UserProfile.Operator);
        Assert.Equal(["Alface", "Manjericão", "Salsa", "Tomate"], await NamesAsync(admin));

        // O Operador também pode favoritar: preferência pessoal, não altera o catálogo.
        Assert.Equal(HttpStatusCode.NoContent, (await operatorClient.PutAsync($"/api/v1/species/{ids["Tomate"]}/favorite", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await operatorClient.PutAsync($"/api/v1/species/{ids["Tomate"]}/favorite", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await operatorClient.PutAsync($"/api/v1/species/{ids["Salsa"]}/favorite", null)).StatusCode);
        Assert.Equal(["*Salsa", "*Tomate", "Alface", "Manjericão"], await NamesAsync(operatorClient));
        // A paginação respeita a ordem: as favoritas ocupam a primeira página.
        Assert.Equal(["*Salsa", "*Tomate"], await NamesAsync(operatorClient, "?page=1&pageSize=2&isActive=true"));
        // Cada pessoa vê só as próprias favoritas.
        Assert.Equal(["Alface", "Manjericão", "Salsa", "Tomate"], await NamesAsync(admin));

        Assert.Equal(HttpStatusCode.NoContent, (await operatorClient.DeleteAsync($"/api/v1/species/{ids["Tomate"]}/favorite")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await operatorClient.DeleteAsync($"/api/v1/species/{ids["Tomate"]}/favorite")).StatusCode);
        Assert.Equal(["*Salsa", "Alface", "Manjericão", "Tomate"], await NamesAsync(operatorClient));

        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsync($"/api/v1/species/{Guid.CreateVersion7()}/favorite", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateAnonymousClient().PutAsync($"/api/v1/species/{ids["Alface"]}/favorite", null)).StatusCode);
        await factory.WithDbAsync(async db =>
        {
            Assert.Equal(1, await db.SpeciesFavorites.CountAsync());
            // Preferência pessoal não gera histórico de auditoria.
            Assert.Equal(0, await db.AuditEntries.CountAsync());
        });
    }
}
