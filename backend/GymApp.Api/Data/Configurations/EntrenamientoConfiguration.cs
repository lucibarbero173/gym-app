using GymApp.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymApp.Api.Data.Configurations;

public class ProfesorConfiguration : IEntityTypeConfiguration<Profesor>
{
    public void Configure(EntityTypeBuilder<Profesor> builder)
    {
        builder.ToTable("Profesores");
        builder.Property(p => p.Nombre).HasMaxLength(100).IsRequired();
        builder.Property(p => p.Apellido).HasMaxLength(100).IsRequired();
        builder.Property(p => p.Dni).HasMaxLength(20).IsRequired();
        builder.Property(p => p.Telefono).HasMaxLength(30);
        builder.Property(p => p.Especialidad).HasMaxLength(150);

        builder.HasIndex(p => p.Dni).IsUnique();
        builder.HasIndex(p => p.UsuarioId).IsUnique();

        builder.HasOne(p => p.Usuario)
            .WithOne(u => u.Profesor)
            .HasForeignKey<Profesor>(p => p.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class HorarioProfesorConfiguration : IEntityTypeConfiguration<HorarioProfesor>
{
    public void Configure(EntityTypeBuilder<HorarioProfesor> builder)
    {
        builder.ToTable("HorariosProfesores");
        builder.Property(h => h.Dia).HasConversion<string>().HasMaxLength(15);
        builder.Property(h => h.Actividad).HasMaxLength(100);
        builder.HasOne(h => h.Profesor).WithMany(p => p.Horarios).HasForeignKey(h => h.ProfesorId).OnDelete(DeleteBehavior.Cascade);
        builder.ToTable(t => t.HasCheckConstraint("CK_HorariosProfesores_Rango", "\"Hasta\" > \"Desde\""));
    }
}

public class EjercicioConfiguration : IEntityTypeConfiguration<Ejercicio>
{
    public void Configure(EntityTypeBuilder<Ejercicio> builder)
    {
        builder.ToTable("Ejercicios");
        builder.Property(e => e.Nombre).HasMaxLength(120).IsRequired();
        builder.Property(e => e.GrupoMuscular).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Descripcion).HasMaxLength(1000);
        builder.Property(e => e.VideoUrl).HasMaxLength(500);
        builder.HasIndex(e => e.Nombre).IsUnique();
    }
}

public class RutinaConfiguration : IEntityTypeConfiguration<Rutina>
{
    public void Configure(EntityTypeBuilder<Rutina> builder)
    {
        builder.ToTable("Rutinas");
        builder.Property(r => r.Nombre).HasMaxLength(120).IsRequired();
        builder.Property(r => r.Objetivo).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.Estado).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.Observaciones).HasMaxLength(2000);

        builder.HasOne(r => r.Socio).WithMany().HasForeignKey(r => r.SocioId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.Profesor).WithMany().HasForeignKey(r => r.ProfesorId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.SocioId, r.Estado });
        builder.HasIndex(r => r.ProfesorId);
        // Una sola rutina activa por socio.
        builder.HasIndex(r => r.SocioId).IsUnique().HasFilter("\"Estado\" = 'Activa'").HasDatabaseName("IX_Rutinas_SocioId_UnaActiva");
    }
}

public class RutinaDiaConfiguration : IEntityTypeConfiguration<RutinaDia>
{
    public void Configure(EntityTypeBuilder<RutinaDia> builder)
    {
        builder.ToTable("RutinaDias");
        builder.Property(d => d.Nombre).HasMaxLength(100).IsRequired();
        builder.HasOne(d => d.Rutina).WithMany(r => r.Dias).HasForeignKey(d => d.RutinaId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class RutinaEjercicioConfiguration : IEntityTypeConfiguration<RutinaEjercicio>
{
    public void Configure(EntityTypeBuilder<RutinaEjercicio> builder)
    {
        builder.ToTable("RutinaEjercicios");
        builder.Property(e => e.PesoSugerido).HasPrecision(6, 2);
        builder.Property(e => e.Nota).HasMaxLength(300);
        builder.HasOne(e => e.RutinaDia).WithMany(d => d.Ejercicios).HasForeignKey(e => e.RutinaDiaId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Ejercicio).WithMany().HasForeignKey(e => e.EjercicioId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class SesionEntrenamientoConfiguration : IEntityTypeConfiguration<SesionEntrenamiento>
{
    public void Configure(EntityTypeBuilder<SesionEntrenamiento> builder)
    {
        builder.ToTable("SesionesEntrenamiento");
        builder.Property(s => s.NombreDia).HasMaxLength(100);
        builder.Property(s => s.Comentario).HasMaxLength(500);
        builder.HasOne(s => s.Socio).WithMany().HasForeignKey(s => s.SocioId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.Rutina).WithMany().HasForeignKey(s => s.RutinaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.RutinaDia).WithMany().HasForeignKey(s => s.RutinaDiaId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(s => new { s.SocioId, s.Fecha });
    }
}

public class RegistroSerieConfiguration : IEntityTypeConfiguration<RegistroSerie>
{
    public void Configure(EntityTypeBuilder<RegistroSerie> builder)
    {
        builder.ToTable("RegistrosSeries");
        builder.Property(r => r.Peso).HasPrecision(6, 2);
        builder.HasOne(r => r.Sesion).WithMany(s => s.Series).HasForeignKey(r => r.SesionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(r => r.Ejercicio).WithMany().HasForeignKey(r => r.EjercicioId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.RutinaEjercicio).WithMany().HasForeignKey(r => r.RutinaEjercicioId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(r => new { r.EjercicioId, r.SesionId });
    }
}
