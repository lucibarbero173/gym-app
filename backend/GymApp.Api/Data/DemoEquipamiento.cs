using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace GymApp.Api.Data;

/// <summary>Equipos de demostración con sus fallas y mantenimientos. Usa los gastos que ya cargó DemoSeeder (no los duplica).</summary>
internal static class DemoEquipamiento
{
    public static async Task SembrarAsync(AppDbContext db, IReloj reloj, Guid? adminId)
    {
        var hoy = reloj.Hoy;
        DateTime Momento(DateOnly dia, int hora) => reloj.InicioDelDiaUtc(dia).AddHours(hora);
        var profes = await db.Profesores.OrderBy(p => p.Id).Select(p => p.UsuarioId).ToListAsync();
        Guid? Profe(int i) => i < profes.Count ? profes[i] : adminId;

        Equipo Nuevo(string nombre, CategoriaEquipo categoria, string marca, string? modelo, string? serie, int mesesCompra, decimal precio,
            int cantidad = 1, int mesesGarantia = 12)
        {
            var compra = hoy.AddMonths(-mesesCompra);
            var e = new Equipo
            {
                Nombre = nombre, Categoria = categoria, Marca = marca, Modelo = modelo, NumeroSerie = serie, Cantidad = cantidad,
                FechaCompra = compra, PrecioCompra = precio, GarantiaHasta = compra.AddMonths(mesesGarantia), FechaAlta = Momento(compra, 10)
            };
            db.Equipos.Add(e);
            return e;
        }

        var cinta1 = Nuevo("Cinta de correr 1", CategoriaEquipo.Cardio, "FitLine", "T-800", "FL-T8-10234", 20, 1_850_000);
        var cinta2 = Nuevo("Cinta de correr 2", CategoriaEquipo.Cardio, "FitLine", "T-800", "FL-T8-10235", 20, 1_850_000);
        var cinta3 = Nuevo("Cinta de correr 3", CategoriaEquipo.Cardio, "FitLine", "T-600", "FL-T6-07781", 8, 1_400_000);
        var bici1 = Nuevo("Bicicleta de spinning 1", CategoriaEquipo.Cardio, "RodaMax", "S3", "RM-S3-5501", 14, 520_000);
        var bici2 = Nuevo("Bicicleta de spinning 2", CategoriaEquipo.Cardio, "RodaMax", "S3", "RM-S3-5502", 14, 520_000);
        var eliptica = Nuevo("Elíptico", CategoriaEquipo.Cardio, "FitLine", "E-40", "FL-E4-2210", 16, 980_000);
        var polea = Nuevo("Polea doble", CategoriaEquipo.Fuerza, "HierroSur", "PD-200", "HS-PD2-118", 24, 1_300_000);
        var prensa = Nuevo("Prensa 45°", CategoriaEquipo.Fuerza, "HierroSur", "PR-45", "HS-PR4-093", 24, 1_150_000);
        Nuevo("Banco plano", CategoriaEquipo.Fuerza, "HierroSur", "BP-10", null, 24, 240_000, cantidad: 3);
        Nuevo("Rack de sentadillas", CategoriaEquipo.Fuerza, "HierroSur", "RS-3", "HS-RS3-041", 24, 760_000);
        var mancuernas = Nuevo("Mancuernas hexagonales (2 a 30 kg)", CategoriaEquipo.PesoLibre, "Deportes Sur", null, null, 3, 420_000, cantidad: 30, mesesGarantia: 6);
        Nuevo("Discos olímpicos", CategoriaEquipo.PesoLibre, "Deportes Sur", null, null, 24, 690_000, cantidad: 40, mesesGarantia: 6);
        var colchonetas = Nuevo("Colchonetas", CategoriaEquipo.Accesorios, "Deportes Sur", null, null, 10, 180_000, cantidad: 20, mesesGarantia: 3);
        var remo = Nuevo("Remo viejo", CategoriaEquipo.Cardio, "RodaMax", "R1", "RM-R1-0087", 30, 300_000);
        remo.FechaBaja = hoy.AddDays(-45);
        remo.MotivoBaja = "Roto el sistema de resistencia: no se consiguen repuestos.";

        // La compra de las mancuernas ya está en los gastos de la demo.
        var gastoMancuernas = await db.Gastos.FirstOrDefaultAsync(g => g.Descripcion.StartsWith("Mancuernas hexagonales"));
        if (gastoMancuernas is not null)
        {
            mancuernas.GastoCompra = gastoMancuernas;
            mancuernas.FechaCompra = gastoMancuernas.Fecha;
            mancuernas.GarantiaHasta = gastoMancuernas.Fecha.AddMonths(6);
        }

        // ---------- Mantenimiento ----------
        // "dias" es cuántos días faltan para la próxima (negativo: vencida).
        TareaMantenimiento Tarea(Equipo equipo, string nombre, int cada, int dias, int veces)
        {
            var proxima = hoy.AddDays(dias);
            var t = new TareaMantenimiento { Equipo = equipo, Nombre = nombre, CadaDias = cada, ProximaFecha = proxima };
            for (var i = 1; i <= veces; i++)
            {
                var fecha = proxima.AddDays(-cada * i);
                t.Realizados.Add(new MantenimientoRealizado { Equipo = equipo, Fecha = fecha, RegistradoPorId = adminId, FechaRegistro = Momento(fecha, 11) });
            }
            db.TareasMantenimiento.Add(t);
            return t;
        }
        Tarea(cinta1, "Lubricar la banda", 30, 4, 4);
        Tarea(cinta2, "Lubricar la banda", 30, -6, 3);
        Tarea(cinta3, "Lubricar la banda", 30, 11, 3);
        Tarea(bici1, "Ajustar transmisión y frenos", 60, 20, 2);
        Tarea(bici2, "Ajustar transmisión y frenos", 60, 20, 2);
        Tarea(eliptica, "Engrasar articulaciones", 90, 38, 2);
        Tarea(polea, "Revisar cables y poleas", 30, 6, 4);
        Tarea(prensa, "Engrasar guías", 45, 25, 3);

        // Los "Service de cintas" que ya están en los gastos.
        var service = new TareaMantenimiento { Equipo = cinta1, Nombre = "Service general", CadaDias = 180, ProximaFecha = hoy.AddDays(180) };
        foreach (var g in await db.Gastos.Where(g => g.Descripcion == "Service de cintas").OrderBy(g => g.Fecha).ToListAsync())
        {
            service.Realizados.Add(new MantenimientoRealizado
            {
                Equipo = cinta1, Fecha = g.Fecha, Tecnico = g.Proveedor, Costo = g.Importe, Gasto = g, RegistradoPorId = adminId,
                FechaRegistro = g.FechaRegistro, Notas = "Incluyó la cinta 2."
            });
            service.ProximaFecha = g.Fecha.AddDays(180);
        }
        db.TareasMantenimiento.Add(service);

        // ---------- Fallas ----------
        db.FallasEquipo.AddRange(
            new FallaEquipo
            {
                Equipo = cinta3, Gravedad = GravedadFalla.Grave, Descripcion = "Se frena de golpe a los pocos minutos y marca error E02.",
                FechaReporte = Momento(hoy.AddDays(-3), 18), ReportadoPorId = Profe(0)
            },
            new FallaEquipo
            {
                Equipo = prensa, Gravedad = GravedadFalla.Leve, Descripcion = "Hace ruido al bajar, parece el rodamiento derecho.",
                Estado = EstadoFalla.EnReparacion, FechaReporte = Momento(hoy.AddDays(-9), 10), ReportadoPorId = Profe(1),
                FechaReparacion = hoy.AddDays(-5), Tecnico = "Fitness Service"
            },
            new FallaEquipo
            {
                Equipo = colchonetas, Gravedad = GravedadFalla.Grave, Descripcion = "Hay 2 con la funda rota.",
                FechaReporte = Momento(hoy.AddDays(-1), 20), ReportadoPorId = Profe(2)
            },
            new FallaEquipo
            {
                Equipo = bici2, Gravedad = GravedadFalla.Grave, Descripcion = "Se salió la cadena.", Estado = EstadoFalla.Resuelta,
                FechaReporte = Momento(hoy.AddDays(-70), 19), ReportadoPorId = Profe(0), FechaReparacion = hoy.AddDays(-69),
                FechaResolucion = hoy.AddDays(-66), Tecnico = "RodaMax", Trabajo = "Se cambió la cadena. Lo cubrió la garantía."
            });
        var cables = await db.Gastos.FirstOrDefaultAsync(g => g.Descripcion == "Cambio de cables de poleas");
        if (cables is not null)
            db.FallasEquipo.Add(new FallaEquipo
            {
                Equipo = polea, Gravedad = GravedadFalla.Grave, Descripcion = "El cable izquierdo está deshilachado.", Estado = EstadoFalla.Resuelta,
                FechaReporte = Momento(cables.Fecha.AddDays(-4), 17), ReportadoPorId = Profe(1), FechaReparacion = cables.Fecha.AddDays(-2),
                FechaResolucion = cables.Fecha, Tecnico = cables.Proveedor, Trabajo = "Se cambiaron los dos cables.", Costo = cables.Importe, Gasto = cables
            });
        await db.SaveChangesAsync();
    }
}
