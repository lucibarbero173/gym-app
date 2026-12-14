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
    Task<QrSocioDto> GenerarQrAsync();
    Task<MisAsistenciasDto> ListarAsistenciasAsync();
}

public class MiCuentaService(
    IUsuarioActual usuarioActual,
    ISocioService socios,
    IMembresiaService membresias,
    IPagoService pagos,
    IAuthService auth,
    IQrTokenService qr,
    IAccesoService acceso,
    IAsistenciaService asistencias,
    Microsoft.Extensions.Options.IOptions<GymApp.Api.Services.Common.GimnasioOptions> gimnasio) : IMiCuentaService
{
    public Task<SocioDetalleDto> ObtenerPerfilAsync() => socios.ObtenerPorUsuarioAsync(usuarioActual.IdRequerido);

    public Task<SocioDetalleDto> EditarPerfilAsync(EditarMiPerfilRequest request) =>
        socios.EditarMiPerfilAsync(usuarioActual.IdRequerido, request);

    public async Task<IReadOnlyList<MembresiaDto>> ListarMembresiasAsync() =>
        await membresias.ListarDeSocioAsync(await socios.ObtenerIdPorUsuarioAsync(usuarioActual.IdRequerido));

    public async Task<IReadOnlyList<PagoDto>> ListarPagosAsync() =>
        await pagos.ListarDeSocioAsync(await socios.ObtenerIdPorUsuarioAsync(usuarioActual.IdRequerido));

    public Task ReenviarConfirmacionAsync() => auth.ReenviarConfirmacionAsync(usuarioActual.IdRequerido);

    /// <summary>QR dinámico del socio, junto con su estado de acceso (para avisarle antes de llegar si está bloqueado).</summary>
    public async Task<QrSocioDto> GenerarQrAsync()
    {
        var socioId = await socios.ObtenerIdPorUsuarioAsync(usuarioActual.IdRequerido);
        var (token, expira) = qr.Generar(socioId);
        return new QrSocioDto(token, expira, gimnasio.Value.QrValidezSegundos, await acceso.EvaluarAsync(socioId));
    }

    public async Task<MisAsistenciasDto> ListarAsistenciasAsync() =>
        await asistencias.ListarDeSocioAsync(await socios.ObtenerIdPorUsuarioAsync(usuarioActual.IdRequerido));
}
