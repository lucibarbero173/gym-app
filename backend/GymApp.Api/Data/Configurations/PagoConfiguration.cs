using GymApp.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymApp.Api.Data.Configurations;

public class PagoConfiguration : IEntityTypeConfiguration<Pago>
{
    public void Configure(EntityTypeBuilder<Pago> builder)
    {
        builder.ToTable("Pagos");

        builder.Property(p => p.Importe).HasPrecision(12, 2);
        builder.Property(p => p.MedioPago).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.Estado).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.Observaciones).HasMaxLength(500);
        builder.Property(p => p.MotivoAnulacion).HasMaxLength(500);

        builder.HasIndex(p => p.Fecha);

        builder.HasOne(p => p.Membresia)
            .WithMany(m => m.Pagos)
            .HasForeignKey(p => p.MembresiaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.RegistradoPor)
            .WithMany()
            .HasForeignKey(p => p.RegistradoPorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
