using GymApp.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymApp.Api.Data.Configurations;

public class MovimientoPuntosConfiguration : IEntityTypeConfiguration<MovimientoPuntos>
{
    public void Configure(EntityTypeBuilder<MovimientoPuntos> builder)
    {
        builder.ToTable("MovimientosPuntos");
        builder.Property(m => m.Tipo).HasConversion<string>().HasMaxLength(20);
        builder.Property(m => m.Descripcion).HasMaxLength(200).IsRequired();
        builder.Property(m => m.Clave).HasMaxLength(80).IsRequired();
        builder.HasIndex(m => new { m.SocioId, m.Clave }).IsUnique();
        builder.HasIndex(m => m.Fecha);
        builder.HasOne(m => m.Socio).WithMany().HasForeignKey(m => m.SocioId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class MedallaConfiguration : IEntityTypeConfiguration<Medalla>
{
    public void Configure(EntityTypeBuilder<Medalla> builder)
    {
        builder.ToTable("Medallas");
        builder.Property(m => m.Tipo).HasConversion<string>().HasMaxLength(20);
        builder.Property(m => m.Nombre).HasMaxLength(60).IsRequired();
        builder.Property(m => m.Descripcion).HasMaxLength(200).IsRequired();

        // Catálogo inicial: el admin ajusta umbrales y puntos, desactiva o suma otras.
        builder.HasData(
            new Medalla { Id = 1, Tipo = TipoMedalla.VisitasTotales, Nombre = "Primer paso", Descripcion = "Tu primera visita al gimnasio.", Umbral = 1, Puntos = 20 },
            new Medalla { Id = 2, Tipo = TipoMedalla.AsistenciasMes, Nombre = "Mes a fondo", Descripcion = "12 días entrenando en un mismo mes.", Umbral = 12, Puntos = 50 },
            new Medalla { Id = 3, Tipo = TipoMedalla.RachaSemanas, Nombre = "Constancia", Descripcion = "4 semanas seguidas cumpliendo tu meta de días.", Umbral = 4, Puntos = 40 },
            new Medalla { Id = 4, Tipo = TipoMedalla.RachaSemanas, Nombre = "Imparable", Descripcion = "8 semanas seguidas cumpliendo tu meta de días.", Umbral = 8, Puntos = 80 },
            new Medalla { Id = 5, Tipo = TipoMedalla.RachaSemanas, Nombre = "Hábito de hierro", Descripcion = "12 semanas seguidas cumpliendo tu meta de días.", Umbral = 12, Puntos = 150 },
            new Medalla { Id = 6, Tipo = TipoMedalla.VisitasTotales, Nombre = "50 visitas", Descripcion = "50 días entrenando en el gimnasio.", Umbral = 50, Puntos = 60 },
            new Medalla { Id = 7, Tipo = TipoMedalla.VisitasTotales, Nombre = "100 visitas", Descripcion = "100 días entrenando en el gimnasio.", Umbral = 100, Puntos = 120 },
            new Medalla { Id = 8, Tipo = TipoMedalla.MetasPeso, Nombre = "Meta cumplida", Descripcion = "Llegaste a tu primera meta de peso.", Umbral = 1, Puntos = 60 },
            new Medalla { Id = 9, Tipo = TipoMedalla.Antiguedad, Nombre = "Un año juntos", Descripcion = "Un año desde que te inscribiste.", Umbral = 12, Puntos = 100 });
    }
}

public class MedallaSocioConfiguration : IEntityTypeConfiguration<MedallaSocio>
{
    public void Configure(EntityTypeBuilder<MedallaSocio> builder)
    {
        builder.ToTable("MedallasSocios");
        builder.Property(m => m.Periodo).HasMaxLength(7).IsRequired();
        builder.HasIndex(m => new { m.SocioId, m.MedallaId, m.Periodo }).IsUnique();
        builder.HasOne(m => m.Socio).WithMany().HasForeignKey(m => m.SocioId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(m => m.Medalla).WithMany().HasForeignKey(m => m.MedallaId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class DesafioConfiguration : IEntityTypeConfiguration<Desafio>
{
    public void Configure(EntityTypeBuilder<Desafio> builder)
    {
        builder.ToTable("Desafios");
        builder.Property(d => d.Tipo).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.Nombre).HasMaxLength(80).IsRequired();
        builder.Property(d => d.Descripcion).HasMaxLength(300);
        builder.HasMany(d => d.Cumplidos).WithOne(c => c.Desafio).HasForeignKey(c => c.DesafioId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class DesafioCumplidoConfiguration : IEntityTypeConfiguration<DesafioCumplido>
{
    public void Configure(EntityTypeBuilder<DesafioCumplido> builder)
    {
        builder.ToTable("DesafiosCumplidos");
        builder.HasIndex(c => new { c.DesafioId, c.SocioId }).IsUnique();
        builder.HasOne(c => c.Socio).WithMany().HasForeignKey(c => c.SocioId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class PremioConfiguration : IEntityTypeConfiguration<Premio>
{
    public void Configure(EntityTypeBuilder<Premio> builder)
    {
        builder.ToTable("Premios");
        builder.Property(p => p.Nombre).HasMaxLength(80).IsRequired();
        builder.Property(p => p.Descripcion).HasMaxLength(300);
    }
}

public class CanjeConfiguration : IEntityTypeConfiguration<Canje>
{
    public void Configure(EntityTypeBuilder<Canje> builder)
    {
        builder.ToTable("Canjes");
        builder.Property(c => c.Estado).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.MotivoCancelacion).HasMaxLength(300);
        builder.HasIndex(c => c.Estado);
        builder.HasOne(c => c.Socio).WithMany().HasForeignKey(c => c.SocioId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(c => c.Premio).WithMany().HasForeignKey(c => c.PremioId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(c => c.ResueltoPorId).OnDelete(DeleteBehavior.Restrict);
    }
}
