using HortaComunitaria.Api.Domain.Activities;
using HortaComunitaria.Api.Domain.Composting;
using HortaComunitaria.Api.Domain.Cultivation;
using HortaComunitaria.Api.Domain.Gardens;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HortaComunitaria.Api.Infrastructure.Persistence.Configurations;

internal sealed class CompostDeliveryMapping : IEntityTypeConfiguration<CompostDelivery>
{
    public void Configure(EntityTypeBuilder<CompostDelivery> builder)
    {
        builder.ToTable("compost_deliveries", table =>
        {
            table.HasCheckConstraint("ck_compost_deliveries_mass", "\"MassKg\" > 0");
            // O vínculo acompanha a origem: só perda de colheita e descarte da secagem têm saldo conferível.
            table.HasCheckConstraint("ck_compost_deliveries_origin", "(\"Origin\" = 'harvest_loss' AND \"HarvestId\" IS NOT NULL AND \"DryingLotId\" IS NULL) OR (\"Origin\" = 'drying_discard' AND \"DryingLotId\" IS NOT NULL AND \"HarvestId\" IS NULL) OR (\"Origin\" IN ('garden_residue', 'other') AND \"HarvestId\" IS NULL AND \"DryingLotId\" IS NULL)");
            table.HasCheckConstraint("ck_compost_deliveries_version", "\"Version\" > 0");
        });
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.GardenId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.Validity).HasColumnType("record_validity");
        builder.Property(x => x.Origin).HasColumnType("compost_origin");
        builder.Property(x => x.CreationPayload).HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.MassKg).HasPrecision(14, 3);
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.HasIndex(x => new { x.GardenId, x.OperationId }).IsUnique().HasDatabaseName("ux_compost_deliveries_garden_operation");
        builder.HasIndex(x => new { x.GardenId, x.DeliveredOn, x.Id }).IsDescending(false, true, true);
        builder.HasIndex(x => new { x.GardenId, x.HarvestId });
        builder.HasIndex(x => new { x.GardenId, x.DryingLotId });
        builder.HasOne<Garden>().WithMany().HasForeignKey(x => x.GardenId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Identity.AppUser>().WithMany().HasForeignKey(x => x.RecordedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Harvest>().WithMany().HasForeignKey(x => new { x.GardenId, x.HarvestId }).HasPrincipalKey(x => new { x.GardenId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<DryingLot>().WithMany().HasForeignKey(x => new { x.GardenId, x.DryingLotId }).HasPrincipalKey(x => new { x.GardenId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Participant>().WithMany().HasForeignKey(x => new { x.GardenId, x.ResponsibleParticipantId }).HasPrincipalKey(x => new { x.GardenId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
