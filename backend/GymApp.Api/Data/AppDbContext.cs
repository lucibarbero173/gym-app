using GymApp.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GymApp.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Socio> Socios => Set<Socio>();
    public DbSet<Plan> Planes => Set<Plan>();
    public DbSet<Membresia> Membresias => Set<Membresia>();
    public DbSet<Pago> Pagos => Set<Pago>();
    public DbSet<Historial> Historial => Set<Historial>();
    public DbSet<Asistencia> Asistencias => Set<Asistencia>();
    public DbSet<IntentoAcceso> IntentosAcceso => Set<IntentoAcceso>();
    public DbSet<Dispositivo> Dispositivos => Set<Dispositivo>();
    public DbSet<Profesor> Profesores => Set<Profesor>();
    public DbSet<HorarioProfesor> HorariosProfesores => Set<HorarioProfesor>();
    public DbSet<Ejercicio> Ejercicios => Set<Ejercicio>();
    public DbSet<Rutina> Rutinas => Set<Rutina>();
    public DbSet<RutinaDia> RutinaDias => Set<RutinaDia>();
    public DbSet<RutinaEjercicio> RutinaEjercicios => Set<RutinaEjercicio>();
    public DbSet<SesionEntrenamiento> SesionesEntrenamiento => Set<SesionEntrenamiento>();
    public DbSet<RegistroSerie> RegistrosSeries => Set<RegistroSerie>();
    public DbSet<MedicionCorporal> MedicionesCorporales => Set<MedicionCorporal>();
    public DbSet<FotoProgreso> FotosProgreso => Set<FotoProgreso>();
    public DbSet<CertificadoAptitud> CertificadosAptitud => Set<CertificadoAptitud>();
    public DbSet<ObjetivoSocio> ObjetivosSocios => Set<ObjetivoSocio>();
    public DbSet<Notificacion> Notificaciones => Set<Notificacion>();
    public DbSet<EjecucionAlertas> EjecucionesAlertas => Set<EjecucionAlertas>();
    public DbSet<CategoriaGasto> CategoriasGasto => Set<CategoriaGasto>();
    public DbSet<Gasto> Gastos => Set<Gasto>();
    public DbSet<MovimientoPuntos> MovimientosPuntos => Set<MovimientoPuntos>();
    public DbSet<Medalla> Medallas => Set<Medalla>();
    public DbSet<MedallaSocio> MedallasSocios => Set<MedallaSocio>();
    public DbSet<Desafio> Desafios => Set<Desafio>();
    public DbSet<DesafioCumplido> DesafiosCumplidos => Set<DesafioCumplido>();
    public DbSet<Premio> Premios => Set<Premio>();
    public DbSet<Canje> Canjes => Set<Canje>();
    public DbSet<Equipo> Equipos => Set<Equipo>();
    public DbSet<FallaEquipo> FallasEquipo => Set<FallaEquipo>();
    public DbSet<TareaMantenimiento> TareasMantenimiento => Set<TareaMantenimiento>();
    public DbSet<MantenimientoRealizado> MantenimientosRealizados => Set<MantenimientoRealizado>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        // unaccent: búsquedas que ignoran acentos ("gomez" encuentra "Gómez").
        builder.HasPostgresExtension("unaccent");
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
