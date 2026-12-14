using GymApp.Api.DTOs;
using GymApp.Api.Services.Common;

namespace GymApp.Api.Services;

/// <summary>
/// Operaciones del socio sobre sus propios datos. El socio siempre se toma del usuario autenticado,
/// nunca de un id recibido en el pedido: así no puede ver datos de otro socio.
/// </summary>
public interface IMiCuentaService
{
    Task<SocioDetalleDto> ObtenerPerfilAsync();
    Task<SocioDetalleDto> EditarPerfilAsync(EditarMiPerfilRequest request);
    Task<IReadOnlyList<MembresiaDto>> ListarMembresiasAsync();
    Task<IReadOnlyList<PagoDto>> ListarPagosAsync();
    Task ReenviarConfirmacionAsync();
}

public class MiCuentaService(
    IUsuarioActual usuarioActual,
    ISocioService socios,
    IMembresiaService membresias,
    IPagoService pagos,
    IAuthService auth) : IMiCuentaService
{
    public Task<SocioDetalleDto> ObtenerPerfilAsync() => socios.ObtenerPorUsuarioAsync(usuarioActual.IdRequerido);

    public Task<SocioDetalleDto> EditarPerfilAsync(EditarMiPerfilRequest request) =>
        socios.EditarMiPerfilAsync(usuarioActual.IdRequerido, request);

    public async Task<IReadOnlyList<MembresiaDto>> ListarMembresiasAsync() =>
        await membresias.ListarDeSocioAsync(await socios.ObtenerIdPorUsuarioAsync(usuarioActual.IdRequerido));

    public async Task<IReadOnlyList<PagoDto>> ListarPagosAsync() =>
        await pagos.ListarDeSocioAsync(await socios.ObtenerIdPorUsuarioAsync(usuarioActual.IdRequerido));

    public Task ReenviarConfirmacionAsync() => auth.ReenviarConfirmacionAsync(usuarioActual.IdRequerido);
}
