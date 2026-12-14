using GymApp.Api.Data;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;

namespace GymApp.Api.Services;

/// <summary>
/// Registra cambios en el Historial. No guarda por sí solo: agrega el registro al DbContext
/// para que se persista en el mismo SaveChanges que el cambio (todo o nada).
/// </summary>
public interface IHistorialService
{
    void Registrar(string entidad, object entidadId, string accion, string detalle, int? socioId = null);
}

public class HistorialService(AppDbContext db, IUsuarioActual usuarioActual, IReloj reloj) : IHistorialService
{
    public void Registrar(string entidad, object entidadId, string accion, string detalle, int? socioId = null)
    {
        db.Historial.Add(new Historial
        {
            Fecha = reloj.AhoraUtc,
            UsuarioId = usuarioActual.Id,
            SocioId = socioId,
            Entidad = entidad,
            EntidadId = entidadId.ToString() ?? string.Empty,
            Accion = accion,
            Detalle = detalle.Length > 2000 ? detalle[..2000] : detalle
        });
    }
}
