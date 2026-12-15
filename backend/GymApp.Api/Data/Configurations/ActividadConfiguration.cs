using GymApp.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymApp.Api.Data.Configurations;

public class ActividadConfiguration : IEntityTypeConfiguration<Actividad>
{
    public void Configure(EntityTypeBuilder<Actividad> builder)
    {
        builder.ToTable("Actividades");
        builder.Property(a => a.Nombre).HasMaxLength(60).IsRequired();
        builder.HasIndex(a => a.Nombre).IsUnique();
    }
}

public class PlanActividadConfiguration : IEntityTypeConfiguration<PlanActividad>
{
    public void Configure(EntityTypeBuilder<PlanActividad> builder)
    {
        builder.ToTable("PlanActividades");
        builder.HasKey(a => new { a.PlanId, a.ActividadId });
        builder.Property(a => a.Importe).HasPrecision(12, 2);
        builder.HasOne<Plan>().WithMany(p => p.Actividades).HasForeignKey(a => a.PlanId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(a => a.Actividad).WithMany().HasForeignKey(a => a.ActividadId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class MembresiaActividadConfiguration : IEntityTypeConfiguration<MembresiaActividad>
{
    public void Configure(EntityTypeBuilder<MembresiaActividad> builder)
    {
        builder.ToTable("MembresiaActividades");
        builder.HasKey(a => new { a.MembresiaId, a.ActividadId });
        builder.Property(a => a.Importe).HasPrecision(12, 2);
        builder.HasOne<Membresia>().WithMany(m => m.Actividades).HasForeignKey(a => a.MembresiaId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(a => a.Actividad).WithMany().HasForeignKey(a => a.ActividadId).OnDelete(DeleteBehavior.Restrict);
    }
}
