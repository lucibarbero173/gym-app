using GymApp.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymApp.Api.Data.Configurations;

public class NotificacionConfiguration : IEntityTypeConfiguration<Notificacion>
{
    public void Configure(EntityTypeBuilder<Notificacion> builder)
    {
        builder.ToTable("Notificaciones");
        builder.Property(n => n.Tipo).HasConversion<string>().HasMaxLength(30);
        builder.Property(n => n.Titulo).HasMaxLength(150).IsRequired();
        builder.Property(n => n.Mensaje).HasMaxLength(1000).IsRequired();
        builder.Property(n => n.Link).HasMaxLength(200);
        builder.Property(n => n.Clave).HasMaxLength(150).IsRequired();

        builder.HasIndex(n => new { n.UsuarioId, n.Clave }).IsUnique();
        builder.HasIndex(n => new { n.UsuarioId, n.FechaLeida, n.Fecha });
        builder.HasOne(n => n.Usuario).WithMany().HasForeignKey(n => n.UsuarioId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Socio>().WithMany().HasForeignKey(n => n.SocioId).OnDelete(DeleteBehavior.SetNull);
    }
}

public class EjecucionAlertasConfiguration : IEntityTypeConfiguration<EjecucionAlertas>
{
    public void Configure(EntityTypeBuilder<EjecucionAlertas> builder)
    {
        builder.ToTable("EjecucionesAlertas");
        builder.Property(e => e.Error).HasMaxLength(2000);
        builder.HasIndex(e => e.Dia);
    }
}
