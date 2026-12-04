namespace HortaComunitaria.Api.Domain.Cultivation;

/// <summary>
/// Preferência pessoal: espécie marcada como favorita por um usuário, para aparecer primeiro nas listas.
/// Não é fato de campo nem cadastro do catálogo; não tem versão nem histórico de auditoria.
/// </summary>
public sealed class SpeciesFavorite
{
    private SpeciesFavorite() { }
    /// <summary>Usuário dono da preferência.</summary>
    public Guid UserId { get; private set; }
    /// <summary>Espécie marcada.</summary>
    public Guid SpeciesId { get; private set; }
    /// <summary>Instante UTC em que foi marcada.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Cria a marcação para o usuário autenticado.</summary>
    public static SpeciesFavorite Create(Guid userId, Guid speciesId, DateTimeOffset at) =>
        new() { UserId = userId, SpeciesId = speciesId, CreatedAt = at.ToUniversalTime() };
}
