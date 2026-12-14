using GymApp.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymApp.Api.Data.Configurations;

public class AsistenciaConfiguration : IEntityTypeConfiguration<Asistencia>
{
    public void Configure(EntityTypeBuilder<Asistencia> builder)
    {
        builder.ToTable("Asistencias");
        builder.Property(a => a.Metodo).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(a => a.FechaEntrada);
        builder.HasIndex(a => new { a.SocioId, a.FechaEntrada });
        builder.HasIndex(a => a.MembresiaId);
        // Para contar rápido quién está adentro.
        builder.HasIndex(a => a.FechaSalida).HasFilter("\"FechaSalida\" IS NULL");

        builder.HasOne(a => a.Socio).WithMany().HasForeignKey(a => a.SocioId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.Membresia).WithMany().HasForeignKey(a => a.MembresiaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.Dispositivo).WithMany().HasForeignKey(a => a.DispositivoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.RegistradoPor).WithMany().HasForeignKey(a => a.RegistradoPorId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class IntentoAccesoConfiguration : IEntityTypeConfiguration<IntentoAcceso>
{
    public void Configure(EntityTypeBuilder<IntentoAcceso> builder)
    {
        builder.ToTable("IntentosAcceso");
        builder.Property(i => i.Metodo).HasConversion<string>().HasMaxLength(20);
        builder.Property(i => i.DniIngresado).HasMaxLength(20);
        builder.Property(i => i.Motivos).HasMaxLength(1000).IsRequired();
        builder.HasIndex(i => i.Fecha);

        builder.HasOne(i => i.Socio).WithMany().HasForeignKey(i => i.SocioId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(i => i.Dispositivo).WithMany().HasForeignKey(i => i.DispositivoId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class DispositivoConfiguration : IEntityTypeConfiguration<Dispositivo>
{
    public void Configure(EntityTypeBuilder<Dispositivo> builder)
    {
        builder.ToTable("Dispositivos");
        builder.Property(d => d.Nombre).HasMaxLength(100).IsRequired();
        builder.Property(d => d.TokenHash).HasMaxLength(64).IsRequired();
        builder.HasIndex(d => d.TokenHash).IsUnique();
    }
}
