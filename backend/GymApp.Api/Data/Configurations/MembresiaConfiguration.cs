using GymApp.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymApp.Api.Data.Configurations;

public class MembresiaConfiguration : IEntityTypeConfiguration<Membresia>
{
    public void Configure(EntityTypeBuilder<Membresia> builder)
    {
        builder.ToTable("Membresias");

        builder.Property(m => m.Precio).HasPrecision(12, 2);
        builder.Property(m => m.Estado).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(m => new { m.SocioId, m.FechaVencimiento });
        builder.HasIndex(m => m.FechaVencimiento);

        builder.HasOne(m => m.Socio)
            .WithMany(s => s.Membresias)
            .HasForeignKey(m => m.SocioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.Plan)
            .WithMany()
            .HasForeignKey(m => m.PlanId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
