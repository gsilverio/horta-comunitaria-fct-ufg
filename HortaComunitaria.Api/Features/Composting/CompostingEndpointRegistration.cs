using HortaComunitaria.Api.Features.Composting.CorrectCompostDelivery;
using HortaComunitaria.Api.Features.Composting.GetCompostDelivery;
using HortaComunitaria.Api.Features.Composting.InvalidateCompostDelivery;
using HortaComunitaria.Api.Features.Composting.ListCompostDeliveries;
using HortaComunitaria.Api.Features.Composting.ListCompostDeliveryHistory;
using HortaComunitaria.Api.Features.Composting.RegisterCompostDelivery;

namespace HortaComunitaria.Api.Features.Composting;

internal static class CompostingEndpointRegistration
{
    internal static RouteGroupBuilder MapCompostingEndpoints(this RouteGroupBuilder group)
    {
        group.MapRegisterCompostDeliveryEndpoints();
        group.MapCorrectCompostDeliveryEndpoints();
        group.MapInvalidateCompostDeliveryEndpoints();
        group.MapListCompostDeliveriesEndpoints();
        group.MapGetCompostDeliveryEndpoints();
        group.MapListCompostDeliveryHistoryEndpoints();
        return group;
    }
}
