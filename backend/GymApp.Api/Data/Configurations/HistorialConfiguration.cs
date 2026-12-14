using GymApp.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymApp.Api.Data.Configurations;

public class HistorialConfiguration : IEntityTypeConfiguration<Historial>
{
    public void Configure(EntityTypeBuilder<Historial> builder)
    {
        builder.ToTable("Historial");

        builder.Property(h => h.Entidad).HasMaxLength(50).IsRequired();
        builder.Property(h => h.EntidadId).HasMaxLength(50).IsRequired();
        builder.Property(h => h.Accion).HasMaxLength(50).IsRequired();
        builder.Property(h => h.Detalle).HasMaxLength(2000).IsRequired();

        builder.HasIndex(h => h.Fecha);
        builder.HasIndex(h => new { h.SocioId, h.Fecha });
        builder.HasIndex(h => new { h.Entidad, h.EntidadId });

        builder.HasOne(h => h.Usuario)
            .WithMany()
            .HasForeignKey(h => h.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(h => h.Socio)
            .WithMany()
            .HasForeignKey(h => h.SocioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
