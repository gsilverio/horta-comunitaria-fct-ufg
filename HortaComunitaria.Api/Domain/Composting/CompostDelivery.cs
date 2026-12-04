using HortaComunitaria.Api.Common.Results;
using HortaComunitaria.Api.Domain.History;

namespace HortaComunitaria.Api.Domain.Composting;

/// <summary>
/// Fato manual de destinação de material à composteira, com identidade, autoria imutável,
/// versão e validade independentes. Saldos por origem são conferidos no caso de uso.
/// </summary>
public sealed class CompostDelivery
{
    private CompostDelivery() { }
    /// <summary>Identidade UUID v7.</summary>
    public Guid Id { get; private set; }
    /// <summary>Horta do fato.</summary>
    public Guid GardenId { get; private set; }
    /// <summary>Identifica retry da inclusão, sem impor unicidade por dia.</summary>
    public Guid OperationId { get; private set; }
    /// <summary>Data em que o material foi levado à composteira.</summary>
    public DateOnly DeliveredOn { get; private set; }
    /// <summary>Massa destinada, em kg.</summary>
    public decimal MassKg { get; private set; }
    /// <summary>Origem do material.</summary>
    public CompostOrigin Origin { get; private set; }
    /// <summary>Colheita de origem, para perda de colheita.</summary>
    public Guid? HarvestId { get; private set; }
    /// <summary>Lote de secagem de origem, para descarte da secagem.</summary>
    public Guid? DryingLotId { get; private set; }
    /// <summary>Participante responsável pelo trabalho.</summary>
    public Guid? ResponsibleParticipantId { get; private set; }
    /// <summary>Observações livres.</summary>
    public string? Notes { get; private set; }
    /// <summary>Autor resolvido no servidor.</summary>
    public Guid RecordedByUserId { get; private set; }
    /// <summary>Instante de inclusão em UTC, distinto do fato.</summary>
    public DateTimeOffset RecordedAt { get; private set; }
    /// <summary>Última alteração efetiva em UTC.</summary>
    public DateTimeOffset? UpdatedAt { get; private set; }
    /// <summary>Token de concorrência persistido.</summary>
    public int Version { get; private set; } = 1;
    /// <summary>Elegibilidade nos indicadores e nos saldos.</summary>
    public RecordValidity Validity { get; private set; } = RecordValidity.Valid;
    /// <summary>Conteúdo normalizado da inclusão, imutável mesmo após correções.</summary>
    public string CreationPayload { get; private set; } = "";

    /// <summary>Cria um fato completo com autoria atribuída pelo servidor.</summary>
    public static Result<CompostDelivery> Create(Guid gardenId, Guid operationId, CompostDeliveryValues values, Guid actor, DateTimeOffset at, string payload)
    {
        if (gardenId == Guid.Empty || operationId == Guid.Empty || actor == Guid.Empty || string.IsNullOrWhiteSpace(payload))
            return Result<CompostDelivery>.Failure(Error.Validation("id", "Identidade, operação e autoria obrigatórias."));
        var entity = new CompostDelivery
        {
            Id = Guid.CreateVersion7(),
            GardenId = gardenId,
            OperationId = operationId,
            RecordedByUserId = actor,
            RecordedAt = at.ToUniversalTime(),
            CreationPayload = payload
        };
        entity.Apply(values);
        return Result<CompostDelivery>.Success(entity);
    }

    /// <summary>Confere concorrência e validade antes de alterar o fato.</summary>
    public Result<Unit> ValidateChange(int expectedVersion)
    {
        var error = RecordRules.Change(expectedVersion, Version, Validity == RecordValidity.Valid);
        return error is null ? Result<Unit>.Success(new()) : Result<Unit>.Failure(error);
    }

    /// <summary>Corrige somente valores editáveis, preservando a autoria e payload da inclusão.</summary>
    public Result<bool> Correct(int expectedVersion, ChangeReason reason, CompostDeliveryValues values, DateTimeOffset at)
    {
        var valid = ValidateChange(expectedVersion);
        if (!valid.IsSuccess) return Result<bool>.Failure(valid.Error);
        if (DeliveredOn == values.DeliveredOn && MassKg == values.MassKg && Origin == values.Origin && HarvestId == values.HarvestId && DryingLotId == values.DryingLotId && ResponsibleParticipantId == values.ResponsibleParticipantId && Notes == values.Notes)
            return Result<bool>.Success(false);
        Apply(values);
        Version++; UpdatedAt = at.ToUniversalTime();
        return Result<bool>.Success(true);
    }

    /// <summary>Retira o fato dos indicadores e libera o saldo da origem, sem apagar histórico.</summary>
    public Result<Unit> Invalidate(int expectedVersion, ChangeReason reason, DateTimeOffset at)
    {
        var valid = ValidateChange(expectedVersion);
        if (!valid.IsSuccess) return valid;
        Validity = RecordValidity.Invalid; Version++; UpdatedAt = at.ToUniversalTime();
        return Result<Unit>.Success(new());
    }

    private void Apply(CompostDeliveryValues values)
    {
        DeliveredOn = values.DeliveredOn; MassKg = values.MassKg; Origin = values.Origin; HarvestId = values.HarvestId;
        DryingLotId = values.DryingLotId; ResponsibleParticipantId = values.ResponsibleParticipantId; Notes = values.Notes;
    }
}
