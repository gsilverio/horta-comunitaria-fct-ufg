using HortaComunitaria.Api.Common.Results;
using HortaComunitaria.Api.Domain.History;

namespace HortaComunitaria.Api.Domain.Composting;

/// <summary>Valores editáveis de CompostDelivery, criados somente após validação de invariantes locais.</summary>
public sealed record CompostDeliveryValues
{
    private CompostDeliveryValues() { }
    /// <summary>Data em que o material foi levado à composteira.</summary>
    public DateOnly DeliveredOn { get; private init; }
    /// <summary>Massa levada à composteira, em kg com até 3 casas, sempre positiva.</summary>
    public decimal MassKg { get; private init; }
    /// <summary>Origem do material.</summary>
    public CompostOrigin Origin { get; private init; }
    /// <summary>Colheita de origem, obrigatória somente para perda de colheita.</summary>
    public Guid? HarvestId { get; private init; }
    /// <summary>Lote de secagem de origem, obrigatório somente para descarte da secagem.</summary>
    public Guid? DryingLotId { get; private init; }
    /// <summary>Participante responsável pelo trabalho, distinto do autor do registro.</summary>
    public Guid? ResponsibleParticipantId { get; private init; }
    /// <summary>Observações livres sobre o material.</summary>
    public string? Notes { get; private init; }

    /// <summary>Valida formato, precisão e o vínculo exigido por cada origem.</summary>
    public static Result<CompostDeliveryValues> Create(DateOnly deliveredOn, decimal massKg, CompostOrigin origin, Guid? harvestId, Guid? dryingLotId, Guid? responsibleParticipantId, string? notes)
    {
        var error = (deliveredOn == default ? Error.Validation("deliveredOn", "Data obrigatória.") : null)
            ?? RecordRules.Number(massKg, "massKg", 3, positive: true)
            ?? (!Enum.IsDefined(origin) ? Error.Validation("origin", "Origem inválida.") : null)
            ?? (harvestId == Guid.Empty ? Error.Validation("harvestId", "Identificador inválido.") : null)
            ?? (dryingLotId == Guid.Empty ? Error.Validation("dryingLotId", "Identificador inválido.") : null)
            ?? (responsibleParticipantId == Guid.Empty ? Error.Validation("responsibleParticipantId", "Identificador inválido.") : null)
            ?? RecordRules.Text(notes, "notes", 1000, false)
            ?? Link(origin, harvestId, dryingLotId);
        if (error is not null) return Result<CompostDeliveryValues>.Failure(error);
        return Result<CompostDeliveryValues>.Success(new()
        {
            DeliveredOn = deliveredOn, MassKg = massKg, Origin = origin, HarvestId = harvestId, DryingLotId = dryingLotId,
            ResponsibleParticipantId = responsibleParticipantId, Notes = RecordRules.Optional(notes)
        });
    }

    // Cada origem aceita exatamente o vínculo que permite conferir o saldo; resíduos livres não têm vínculo.
    private static Error? Link(CompostOrigin origin, Guid? harvestId, Guid? dryingLotId) => origin switch
    {
        CompostOrigin.HarvestLoss when harvestId is null => Error.Validation("harvestId", "Informe a colheita de origem da perda."),
        CompostOrigin.HarvestLoss when dryingLotId is not null => Error.Validation("dryingLotId", "Perda de colheita não se vincula a lote de secagem."),
        CompostOrigin.DryingDiscard when dryingLotId is null => Error.Validation("dryingLotId", "Informe o lote de secagem de origem do descarte."),
        CompostOrigin.DryingDiscard when harvestId is not null => Error.Validation("harvestId", "Descarte da secagem não se vincula diretamente a colheita."),
        CompostOrigin.GardenResidue or CompostOrigin.Other when harvestId is not null || dryingLotId is not null => Error.Validation("origin", "Resíduos da horta e outros materiais não se vinculam a colheita ou secagem."),
        _ => null
    };
}
