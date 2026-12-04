using HortaComunitaria.Api.Domain.Composting;
using HortaComunitaria.Api.Domain.History;

namespace HortaComunitaria.Api.Features.Composting.Shared;

internal sealed record CompostDeliveryResponse(Guid Id, Guid GardenId, Guid OperationId, DateOnly DeliveredOn, decimal MassKg, CompostOrigin Origin, Guid? HarvestId, Guid? DryingLotId, Guid? ResponsibleParticipantId, string? Notes, Guid RecordedByUserId, DateTimeOffset RecordedAt, DateTimeOffset? UpdatedAt, int Version, RecordValidity Validity);
internal sealed record CreatedCompostDeliveryResponse(bool Created, CompostDeliveryResponse Detail);

internal static class CompostDeliveryProjection
{
    internal static System.Linq.Expressions.Expression<Func<CompostDelivery, CompostDeliveryResponse>> Select => x => new(x.Id, x.GardenId, x.OperationId, x.DeliveredOn, x.MassKg, x.Origin, x.HarvestId, x.DryingLotId, x.ResponsibleParticipantId, x.Notes, x.RecordedByUserId, x.RecordedAt, x.UpdatedAt, x.Version, x.Validity);
    internal static CompostDeliveryResponse Map(CompostDelivery x) => new(x.Id, x.GardenId, x.OperationId, x.DeliveredOn, x.MassKg, x.Origin, x.HarvestId, x.DryingLotId, x.ResponsibleParticipantId, x.Notes, x.RecordedByUserId, x.RecordedAt, x.UpdatedAt, x.Version, x.Validity);
}
