using GymApp.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymApp.Api.Data.Configurations;

public class EquipoConfiguration : IEntityTypeConfiguration<Equipo>
{
    public void Configure(EntityTypeBuilder<Equipo> builder)
    {
        builder.ToTable("Equipos");
        builder.Property(e => e.Nombre).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Categoria).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Marca).HasMaxLength(60);
        builder.Property(e => e.Modelo).HasMaxLength(60);
        builder.Property(e => e.NumeroSerie).HasMaxLength(60);
        builder.Property(e => e.PrecioCompra).HasPrecision(12, 2);
        builder.Property(e => e.Notas).HasMaxLength(500);
        builder.Property(e => e.Foto).HasMaxLength(200);
        builder.Property(e => e.MotivoBaja).HasMaxLength(300);

        builder.HasIndex(e => e.NumeroSerie).IsUnique();
        builder.HasOne(e => e.GastoCompra).WithMany().HasForeignKey(e => e.GastoCompraId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class FallaEquipoConfiguration : IEntityTypeConfiguration<FallaEquipo>
{
    public void Configure(EntityTypeBuilder<FallaEquipo> builder)
    {
        builder.ToTable("FallasEquipo");
        builder.Property(f => f.Descripcion).HasMaxLength(500).IsRequired();
        builder.Property(f => f.Gravedad).HasConversion<string>().HasMaxLength(20);
        builder.Property(f => f.Estado).HasConversion<string>().HasMaxLength(20);
        builder.Property(f => f.Foto).HasMaxLength(200);
        builder.Property(f => f.Tecnico).HasMaxLength(120);
        builder.Property(f => f.Trabajo).HasMaxLength(500);
        builder.Property(f => f.Costo).HasPrecision(12, 2);

        builder.HasIndex(f => f.Estado);
        builder.HasOne(f => f.Equipo).WithMany(e => e.Fallas).HasForeignKey(f => f.EquipoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(f => f.ReportadoPor).WithMany().HasForeignKey(f => f.ReportadoPorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(f => f.Gasto).WithMany().HasForeignKey(f => f.GastoId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class TareaMantenimientoConfiguration : IEntityTypeConfiguration<TareaMantenimiento>
{
    public void Configure(EntityTypeBuilder<TareaMantenimiento> builder)
    {
        builder.ToTable("TareasMantenimiento");
        builder.Property(t => t.Nombre).HasMaxLength(100).IsRequired();
        builder.HasIndex(t => t.ProximaFecha);
        builder.HasOne(t => t.Equipo).WithMany(e => e.Tareas).HasForeignKey(t => t.EquipoId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class MantenimientoRealizadoConfiguration : IEntityTypeConfiguration<MantenimientoRealizado>
{
    public void Configure(EntityTypeBuilder<MantenimientoRealizado> builder)
    {
        builder.ToTable("MantenimientosRealizados");
        builder.Property(m => m.Tecnico).HasMaxLength(120);
        builder.Property(m => m.Notas).HasMaxLength(500);
        builder.Property(m => m.Costo).HasPrecision(12, 2);

        // La misma tarea no se registra dos veces el mismo día (evita el doble clic).
        builder.HasIndex(m => new { m.TareaId, m.Fecha }).IsUnique();
        builder.HasOne(m => m.Equipo).WithMany(e => e.Mantenimientos).HasForeignKey(m => m.EquipoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(m => m.Tarea).WithMany(t => t.Realizados).HasForeignKey(m => m.TareaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(m => m.Gasto).WithMany().HasForeignKey(m => m.GastoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(m => m.RegistradoPor).WithMany().HasForeignKey(m => m.RegistradoPorId).OnDelete(DeleteBehavior.Restrict);
    }
}
