namespace GymApp.Api.Models;

/// <summary>
/// Lector de acceso (tablet, PC con lector QR, molinete) que funciona sin una persona logueada.
/// Se autentica con un token propio; en la base solo se guarda su hash.
/// </summary>
public class Dispositivo
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;

    /// <summary>SHA-256 del token, en hexadecimal.</summary>
    public string TokenHash { get; set; } = string.Empty;

    public bool Activo { get; set; } = true;

    /// <summary>En UTC.</summary>
    public DateTime FechaAlta { get; set; }

    /// <summary>Último pedido recibido del dispositivo, en UTC.</summary>
    public DateTime? UltimaConexion { get; set; }
}
