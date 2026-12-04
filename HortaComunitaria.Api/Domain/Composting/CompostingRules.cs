using HortaComunitaria.Api.Common.Results;

namespace HortaComunitaria.Api.Domain.Composting;

/// <summary>Invariantes puras entre a destinação à compostagem e o fato de origem.</summary>
public static class CompostingRules
{
    /// <summary>Massa compostável de uma colheita: a perda conhecida, fresca menos aproveitável.</summary>
    public static decimal? HarvestLoss(decimal freshMassKg, decimal? usableMassKg) => usableMassKg is { } usable ? freshMassKg - usable : null;

    /// <summary>A mesma massa não pode ser levada à composteira duas vezes acima do saldo da origem.</summary>
    public static Error? Balance(decimal? available, decimal alreadyDelivered, decimal proposed) =>
        available is null ? Error.Validation("massKg", "A origem ainda não tem massa conhecida para destinar à compostagem.") :
        alreadyDelivered + proposed > available ? new("composting.insufficient_balance", "Destinação excede o saldo compostável da origem.", ErrorCategory.Conflict) : null;
}
