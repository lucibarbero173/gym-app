namespace GymApp.Api.Services;

/// <summary>
/// Cada 5 minutos cierra las visitas de quienes no registraron la salida (después del máximo de horas),
/// para que el contador de "adentro" no quede inflado.
/// </summary>
public class CierreAsistenciasBackgroundService(IServiceScopeFactory scopes, ILogger<CierreAsistenciasBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var cerradas = await scope.ServiceProvider.GetRequiredService<IAsistenciaService>().CerrarVencidasAsync();
                if (cerradas > 0) logger.LogInformation("Se cerraron {Cantidad} visitas sin salida registrada.", cerradas);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Error al cerrar visitas vencidas");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
