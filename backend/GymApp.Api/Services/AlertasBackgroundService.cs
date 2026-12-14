using GymApp.Api.Services.Common;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

/// <summary>
/// Corre las alertas una vez por día, pasada la hora configurada (Alertas:Hora, en la zona del gimnasio).
/// Revisa cada 5 minutos: si el servidor estaba apagado a esa hora, corre apenas arranca.
/// Si una corrida falla, se reintenta en la próxima revisión.
/// </summary>
public class AlertasBackgroundService(
    IServiceScopeFactory scopes,
    IReloj reloj,
    IOptions<AlertasOptions> opciones,
    ILogger<AlertasBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        do
        {
            try
            {
                if (TimeOnly.FromDateTime(reloj.ALocal(reloj.AhoraUtc)) < opciones.Value.Hora) continue;

                using var scope = scopes.CreateScope();
                var alertas = scope.ServiceProvider.GetRequiredService<IAlertasService>();
                if (await alertas.YaCorrioHoyAsync(stoppingToken)) continue;
                await alertas.EjecutarAsync(manual: false, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Error en el proceso diario de alertas");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
