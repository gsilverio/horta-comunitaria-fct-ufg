namespace HortaComunitaria.Api.Domain.Composting;

/// <summary>
/// Origem do material levado à composteira. A água evaporada na secagem não é material
/// e por isso não é origem: só entram perdas pesadas, descartes e resíduos da horta.
/// </summary>
public enum CompostOrigin
{
    /// <summary>Perda conhecida de uma colheita (massa fresca menos aproveitável).</summary>
    HarvestLoss,
    /// <summary>Material descartado de um lote de secagem concluído.</summary>
    DryingDiscard,
    /// <summary>Resíduo da horta sem fato de origem: poda, limpeza de canteiro, fim de ciclo.</summary>
    GardenResidue,
    /// <summary>Outro material identificado pela equipe.</summary>
    Other
}
