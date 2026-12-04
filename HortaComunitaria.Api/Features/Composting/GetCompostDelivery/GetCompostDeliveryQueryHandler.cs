using HortaComunitaria.Api.Common.Results;
using HortaComunitaria.Api.Features.Composting.Shared;
using HortaComunitaria.Api.Infrastructure.Observability;
using HortaComunitaria.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HortaComunitaria.Api.Features.Composting.GetCompostDelivery;

internal sealed class GetCompostDeliveryQueryHandler(AppDbContext db, ILogger<GetCompostDeliveryQueryHandler> logger)
{
    public async Task<Result<CompostDeliveryResponse>> HandleAsync(Guid gardenId, Guid id, CancellationToken cancellationToken)
    {
        using var process = new ProcessLog(logger, "Composting.GetCompostDelivery", new Dictionary<string, object?> { ["GardenId"] = gardenId, ["ResourceId"] = id });
        Result<CompostDeliveryResponse> Reject(Error error) => process.Complete(Result<CompostDeliveryResponse>.Failure(error));
        if (gardenId == Guid.Empty || id == Guid.Empty) return Reject(Error.Validation("id", "Identificador inválido."));
        process.Step("Querying", "Consultando detalhe e metadados do fato");
        var entity = await db.CompostDeliveries.AsNoTracking().Where(x => x.GardenId == gardenId && x.Id == id).Select(CompostDeliveryProjection.Select).SingleOrDefaultAsync(cancellationToken);
        return entity is null ? Reject(Error.NotFound()) : process.Complete(Result<CompostDeliveryResponse>.Success(entity));
    }
}
