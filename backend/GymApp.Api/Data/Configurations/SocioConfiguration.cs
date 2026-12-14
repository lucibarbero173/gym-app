using GymApp.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymApp.Api.Data.Configurations;

public class SocioConfiguration : IEntityTypeConfiguration<Socio>
{
    public void Configure(EntityTypeBuilder<Socio> builder)
    {
        builder.ToTable("Socios");

        builder.Property(s => s.Nombre).HasMaxLength(100).IsRequired();
        builder.Property(s => s.Apellido).HasMaxLength(100).IsRequired();
        builder.Property(s => s.Dni).HasMaxLength(20).IsRequired();
        builder.Property(s => s.Telefono).HasMaxLength(30);
        builder.Property(s => s.Estado).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(s => s.Dni).IsUnique();
        builder.HasIndex(s => s.UsuarioId).IsUnique();
        builder.HasIndex(s => new { s.Apellido, s.Nombre });

        builder.HasOne(s => s.Usuario)
            .WithOne(u => u.Socio)
            .HasForeignKey<Socio>(s => s.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ComplexProperty(s => s.ContactoEmergencia, c =>
        {
            c.Property(x => x.Nombre).HasMaxLength(150);
            c.Property(x => x.Telefono).HasMaxLength(30);
            c.Property(x => x.Vinculo).HasMaxLength(50);
        });
    }
}
