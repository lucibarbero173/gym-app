using GymApp.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymApp.Api.Data.Configurations;

public class MedicionCorporalConfiguration : IEntityTypeConfiguration<MedicionCorporal>
{
    public void Configure(EntityTypeBuilder<MedicionCorporal> builder)
    {
        builder.ToTable("MedicionesCorporales");
        foreach (var p in new[] { "Peso", "Cintura", "Cadera", "Pecho", "Brazo", "Pierna" })
            builder.Property<decimal?>(p).HasPrecision(5, 1);
        builder.Property(m => m.Nota).HasMaxLength(300);

        builder.HasIndex(m => new { m.SocioId, m.Fecha }).IsUnique();
        builder.HasOne(m => m.Socio).WithMany().HasForeignKey(m => m.SocioId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class FotoProgresoConfiguration : IEntityTypeConfiguration<FotoProgreso>
{
    public void Configure(EntityTypeBuilder<FotoProgreso> builder)
    {
        builder.ToTable("FotosProgreso");
        builder.Property(f => f.Pose).HasConversion<string>().HasMaxLength(15);
        builder.Property(f => f.Archivo).HasMaxLength(200).IsRequired();
        builder.Property(f => f.Miniatura).HasMaxLength(200).IsRequired();

        builder.HasIndex(f => new { f.SocioId, f.Fecha });
        builder.HasOne(f => f.Socio).WithMany().HasForeignKey(f => f.SocioId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class CertificadoAptitudConfiguration : IEntityTypeConfiguration<CertificadoAptitud>
{
    public void Configure(EntityTypeBuilder<CertificadoAptitud> builder)
    {
        builder.ToTable("CertificadosAptitud");
        builder.Property(c => c.Estado).HasConversion<string>().HasMaxLength(15);
        builder.Property(c => c.Archivo).HasMaxLength(200).IsRequired();
        builder.Property(c => c.ContentType).HasMaxLength(50).IsRequired();
        builder.Property(c => c.MotivoRechazo).HasMaxLength(300);

        builder.HasIndex(c => new { c.SocioId, c.FechaSubida });
        builder.HasIndex(c => c.Estado);
        builder.HasOne(c => c.Socio).WithMany().HasForeignKey(c => c.SocioId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(c => c.SubidoPor).WithMany().HasForeignKey(c => c.SubidoPorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(c => c.RevisadoPor).WithMany().HasForeignKey(c => c.RevisadoPorId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ObjetivoSocioConfiguration : IEntityTypeConfiguration<ObjetivoSocio>
{
    public void Configure(EntityTypeBuilder<ObjetivoSocio> builder)
    {
        builder.ToTable("ObjetivosSocios");
        builder.Property(o => o.Tipo).HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.Valor).HasPrecision(5, 1);
        builder.Property(o => o.ValorInicial).HasPrecision(5, 1);

        // Un solo objetivo activo por tipo y socio.
        builder.HasIndex(o => new { o.SocioId, o.Tipo }).IsUnique().HasFilter("\"Activo\"");
        builder.HasOne(o => o.Socio).WithMany().HasForeignKey(o => o.SocioId).OnDelete(DeleteBehavior.Cascade);
    }
}
