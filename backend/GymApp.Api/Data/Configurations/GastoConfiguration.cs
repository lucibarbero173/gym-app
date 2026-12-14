using GymApp.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymApp.Api.Data.Configurations;

public class CategoriaGastoConfiguration : IEntityTypeConfiguration<CategoriaGasto>
{
    public void Configure(EntityTypeBuilder<CategoriaGasto> builder)
    {
        builder.ToTable("CategoriasGasto");
        builder.Property(c => c.Nombre).HasMaxLength(60).IsRequired();
        builder.HasIndex(c => c.Nombre).IsUnique();

        // Las de siempre; el admin puede sumar otras o desactivarlas.
        string[] iniciales = ["Alquiler", "Sueldos", "Servicios", "Mantenimiento", "Equipamiento", "Limpieza", "Impuestos", "Marketing", "Otros"];
        builder.HasData(iniciales.Select((nombre, i) => new CategoriaGasto { Id = i + 1, Nombre = nombre, Activa = true }));
    }
}

public class GastoConfiguration : IEntityTypeConfiguration<Gasto>
{
    public void Configure(EntityTypeBuilder<Gasto> builder)
    {
        builder.ToTable("Gastos");
        builder.Property(g => g.Descripcion).HasMaxLength(200).IsRequired();
        builder.Property(g => g.Importe).HasPrecision(12, 2);
        builder.Property(g => g.MedioPago).HasConversion<string>().HasMaxLength(20);
        builder.Property(g => g.Estado).HasConversion<string>().HasMaxLength(20);
        builder.Property(g => g.Proveedor).HasMaxLength(120);
        builder.Property(g => g.Comprobante).HasMaxLength(200);
        builder.Property(g => g.ComprobanteContentType).HasMaxLength(50);
        builder.Property(g => g.MotivoAnulacion).HasMaxLength(300);

        builder.HasIndex(g => g.Fecha);
        builder.HasOne(g => g.Categoria).WithMany().HasForeignKey(g => g.CategoriaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(g => g.RegistradoPor).WithMany().HasForeignKey(g => g.RegistradoPorId).OnDelete(DeleteBehavior.Restrict);
    }
}
