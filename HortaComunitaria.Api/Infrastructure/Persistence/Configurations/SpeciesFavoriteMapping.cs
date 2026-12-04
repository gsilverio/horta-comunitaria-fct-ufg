using HortaComunitaria.Api.Domain.Cultivation;
using HortaComunitaria.Api.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HortaComunitaria.Api.Infrastructure.Persistence.Configurations;

internal sealed class SpeciesFavoriteMapping : IEntityTypeConfiguration<SpeciesFavorite>
{
    public void Configure(EntityTypeBuilder<SpeciesFavorite> builder)
    {
        builder.ToTable("species_favorites");
        // Uma marcação por usuário e espécie; a chave composta garante a unicidade no banco.
        builder.HasKey(x => new { x.UserId, x.SpeciesId });
        builder.HasIndex(x => x.SpeciesId);
        builder.Property(x => x.CreatedAt).IsRequired();
        // Preferência pessoal: usuários e espécies são inativados, não excluídos; Restrict evita remoções implícitas.
        builder.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Species>().WithMany().HasForeignKey(x => x.SpeciesId).OnDelete(DeleteBehavior.Restrict);
    }
}
