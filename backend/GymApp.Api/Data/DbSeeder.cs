using GymApp.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GymApp.Api.Data;

/// <summary>
/// Datos iniciales. Siempre: los roles y el administrador inicial (SeedAdmin:Email / SeedAdmin:Password en user-secrets).
/// Solo en Development: un profesor, un socio y planes de prueba (SeedDev:Password en user-secrets).
/// Es idempotente: no crea lo que ya existe.
/// </summary>
public static class DbSeeder
{
    /// <param name="demo">Carga los datos de demo (<see cref="DemoSeeder"/>) en vez de los usuarios de prueba.</param>
    public static async Task SeedAsync(IServiceProvider services, bool demo = false)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<AppDbContext>();
        var config = sp.GetRequiredService<IConfiguration>();
        var env = sp.GetRequiredService<IHostEnvironment>();
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DbSeeder));

        if ((await db.Database.GetPendingMigrationsAsync()).Any())
        {
            logger.LogWarning("Hay migraciones pendientes: no se cargan datos iniciales. Corré 'dotnet ef database update'.");
            return;
        }

        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var rol in Roles.Todos)
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole<Guid>(rol));

        var adminEmail = config["SeedAdmin:Email"];
        var adminPassword = config["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
            logger.LogWarning("SeedAdmin:Email / SeedAdmin:Password no configurados: no se crea el administrador inicial.");
        else
            await CrearUsuarioAsync(userManager, logger, adminEmail, adminPassword, Roles.Administrador);

        if (!env.IsDevelopment()) return;

        var devPassword = config["SeedDev:Password"];
        if (string.IsNullOrWhiteSpace(devPassword))
        {
            logger.LogInformation("SeedDev:Password no configurado: no se crean usuarios de prueba.");
            return;
        }

        if (demo)
        {
            await DemoSeeder.SeedAsync(sp, devPassword, logger);
            return;
        }

        var profesorUsuario = await CrearUsuarioAsync(userManager, logger, "profesor@gym.local", devPassword, Roles.Profesor);
        if (profesorUsuario is not null && !await db.Profesores.AnyAsync(p => p.UsuarioId == profesorUsuario.Id))
        {
            db.Profesores.Add(new Profesor
            {
                UsuarioId = profesorUsuario.Id,
                Nombre = "Carla",
                Apellido = "Profe",
                Dni = "28999111",
                Telefono = "11 5555-2222",
                Especialidad = "Musculación y funcional",
                FechaAlta = DateTime.UtcNow,
                Horarios =
                [
                    new HorarioProfesor { Dia = DiaSemana.Lunes, Desde = new TimeOnly(8, 0), Hasta = new TimeOnly(14, 0), Actividad = "Sala de musculación" },
                    new HorarioProfesor { Dia = DiaSemana.Miercoles, Desde = new TimeOnly(8, 0), Hasta = new TimeOnly(14, 0), Actividad = "Sala de musculación" },
                    new HorarioProfesor { Dia = DiaSemana.Viernes, Desde = new TimeOnly(16, 0), Hasta = new TimeOnly(22, 0), Actividad = "Funcional" }
                ]
            });
            await db.SaveChangesAsync();
            logger.LogInformation("Ficha de profesor de prueba creada: profesor@gym.local");
        }

        await SembrarEjerciciosAsync(db);

        if (!await db.Planes.AnyAsync())
        {
            db.Planes.AddRange(
                new Plan { Nombre = "Mensual libre", Precio = 30000, DuracionDias = 30, CantidadAccesos = null },
                new Plan { Nombre = "Mensual 3 veces por semana", Precio = 24000, DuracionDias = 30, CantidadAccesos = 12 },
                new Plan { Nombre = "Trimestral libre", Precio = 81000, DuracionDias = 90, CantidadAccesos = null });
            await db.SaveChangesAsync();
        }

        var socioUsuario = await CrearUsuarioAsync(userManager, logger, "socio@gym.local", devPassword, Roles.Socio);
        if (socioUsuario is not null && !await db.Socios.AnyAsync(s => s.UsuarioId == socioUsuario.Id))
        {
            var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
            var plan = await db.Planes.OrderBy(p => p.Id).FirstAsync();
            var socio = new Socio
            {
                UsuarioId = socioUsuario.Id,
                Nombre = "Juan",
                Apellido = "Prueba",
                Dni = "30111222",
                Telefono = "11 5555-0000",
                FechaNacimiento = new DateOnly(1990, 5, 20),
                FechaInscripcion = DateTime.UtcNow,
                ContactoEmergencia = new ContactoEmergencia { Nombre = "María Prueba", Telefono = "11 5555-1111", Vinculo = "Hermana" }
            };
            socio.Membresias.Add(new Membresia
            {
                PlanId = plan.Id,
                FechaInicio = hoy.AddDays(-25),
                FechaVencimiento = hoy.AddDays(4),
                Precio = plan.Precio,
                FechaCreacion = DateTime.UtcNow
            });
            db.Socios.Add(socio);
            await db.SaveChangesAsync();
            logger.LogInformation("Socio de prueba creado: socio@gym.local");
        }

        await SembrarRutinaDeEjemploAsync(db, logger);
        await SembrarMedicionesDeEjemploAsync(db, logger);
    }

    /// <summary>Biblioteca inicial con ejercicios comunes (sin videos: los carga el gimnasio).</summary>
    internal static async Task SembrarEjerciciosAsync(AppDbContext db)
    {
        if (await db.Ejercicios.AnyAsync()) return;
        (string Nombre, GrupoMuscular Grupo)[] ejercicios =
        [
            ("Press de banca plano", GrupoMuscular.Pecho), ("Press inclinado con mancuernas", GrupoMuscular.Pecho),
            ("Aperturas con mancuernas", GrupoMuscular.Pecho), ("Flexiones de brazos", GrupoMuscular.Pecho),
            ("Dominadas", GrupoMuscular.Espalda), ("Jalón al pecho", GrupoMuscular.Espalda), ("Remo con barra", GrupoMuscular.Espalda),
            ("Remo con mancuerna a una mano", GrupoMuscular.Espalda), ("Peso muerto", GrupoMuscular.Espalda),
            ("Press militar", GrupoMuscular.Hombros), ("Elevaciones laterales", GrupoMuscular.Hombros), ("Face pull", GrupoMuscular.Hombros),
            ("Curl con barra", GrupoMuscular.Biceps), ("Curl martillo", GrupoMuscular.Biceps),
            ("Fondos en paralelas", GrupoMuscular.Triceps), ("Extensión de tríceps en polea", GrupoMuscular.Triceps), ("Press francés", GrupoMuscular.Triceps),
            ("Sentadilla", GrupoMuscular.Piernas), ("Prensa", GrupoMuscular.Piernas), ("Estocadas", GrupoMuscular.Piernas),
            ("Sillón de cuádriceps", GrupoMuscular.Piernas), ("Camilla de isquiotibiales", GrupoMuscular.Piernas), ("Gemelos de pie", GrupoMuscular.Piernas),
            ("Hip thrust", GrupoMuscular.Gluteos), ("Peso muerto rumano", GrupoMuscular.Gluteos), ("Patada de glúteo en polea", GrupoMuscular.Gluteos),
            ("Plancha", GrupoMuscular.Abdomen), ("Crunch abdominal", GrupoMuscular.Abdomen), ("Elevación de piernas colgado", GrupoMuscular.Abdomen),
            ("Cinta", GrupoMuscular.Cardio), ("Bicicleta fija", GrupoMuscular.Cardio), ("Remo ergómetro", GrupoMuscular.Cardio),
            ("Burpees", GrupoMuscular.CuerpoCompleto), ("Kettlebell swing", GrupoMuscular.CuerpoCompleto)
        ];
        db.Ejercicios.AddRange(ejercicios.Select(e => new Ejercicio { Nombre = e.Nombre, GrupoMuscular = e.Grupo }));
        await db.SaveChangesAsync();
    }

    /// <summary>Una rutina activa para el socio de prueba, armada por el profesor de prueba.</summary>
    private static async Task SembrarRutinaDeEjemploAsync(AppDbContext db, ILogger logger)
    {
        var socio = await db.Socios.FirstOrDefaultAsync(s => s.Usuario.Email == "socio@gym.local");
        var profesor = await db.Profesores.FirstOrDefaultAsync(p => p.Usuario.Email == "profesor@gym.local");
        if (socio is null || profesor is null || await db.Rutinas.AnyAsync(r => r.SocioId == socio.Id)) return;

        var ej = await db.Ejercicios.ToDictionaryAsync(e => e.Nombre, e => e.Id);
        RutinaEjercicio E(string nombre, int series, int min, int? max, decimal? peso, int descanso = 90) => new()
        {
            EjercicioId = ej[nombre], Series = series, RepeticionesMin = min, RepeticionesMax = max, PesoSugerido = peso, DescansoSegundos = descanso
        };
        void Numerar(RutinaDia d) { for (var i = 0; i < d.Ejercicios.Count; i++) d.Ejercicios[i].Orden = i + 1; }

        var diaA = new RutinaDia
        {
            Orden = 1, Nombre = "Día A – Pecho, hombros y tríceps",
            DiasSemana = DiasSemana.AMascara([DiaSemana.Lunes, DiaSemana.Jueves]),
            Ejercicios = [E("Press de banca plano", 4, 8, 10, 40), E("Press inclinado con mancuernas", 3, 10, 12, 14),
                E("Elevaciones laterales", 3, 12, 15, 6, 60), E("Extensión de tríceps en polea", 3, 12, null, 20, 60)]
        };
        var diaB = new RutinaDia
        {
            Orden = 2, Nombre = "Día B – Piernas y abdomen",
            DiasSemana = DiasSemana.AMascara([DiaSemana.Martes, DiaSemana.Viernes]),
            Ejercicios = [E("Sentadilla", 4, 8, 10, 50, 120), E("Prensa", 3, 10, 12, 100), E("Camilla de isquiotibiales", 3, 12, null, 25, 60),
                new RutinaEjercicio { EjercicioId = ej["Plancha"], Series = 3, Segundos = 40, DescansoSegundos = 45 }]
        };
        var diaC = new RutinaDia
        {
            Orden = 3, Nombre = "Día C – Espalda y bíceps",
            DiasSemana = DiasSemana.AMascara([DiaSemana.Miercoles]),
            Ejercicios = [E("Jalón al pecho", 4, 8, 10, 45), E("Remo con mancuerna a una mano", 3, 10, 12, 18), E("Curl con barra", 3, 10, 12, 20, 60)]
        };
        foreach (var d in new[] { diaA, diaB, diaC }) Numerar(d);

        var ahora = DateTime.UtcNow;
        db.Rutinas.Add(new Rutina
        {
            SocioId = socio.Id, ProfesorId = profesor.Id, Nombre = "Hipertrofia 3 días", Objetivo = ObjetivoRutina.Hipertrofia,
            FechaInicio = DateOnly.FromDateTime(ahora), Estado = EstadoRutina.Activa,
            Observaciones = "Entrá en calor 10 minutos antes. Si algún ejercicio molesta, avisame.",
            FechaCreacion = ahora, FechaModificacion = ahora, Dias = [diaA, diaB, diaC]
        });
        await db.SaveChangesAsync();
        logger.LogInformation("Rutina de ejemplo creada para socio@gym.local");
    }

    /// <summary>Cuatro meses de peso y medidas para el socio de prueba, para ver los gráficos de evolución.</summary>
    private static async Task SembrarMedicionesDeEjemploAsync(AppDbContext db, ILogger logger)
    {
        var socio = await db.Socios.FirstOrDefaultAsync(s => s.Usuario.Email == "socio@gym.local");
        if (socio is null || await db.MedicionesCorporales.AnyAsync(m => m.SocioId == socio.Id)) return;

        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        var ahora = DateTime.UtcNow;
        decimal[] pesos = [84.0m, 83.4m, 82.9m, 82.1m, 81.6m, 81.2m, 80.5m, 80.1m];
        for (var i = 0; i < pesos.Length; i++)
        {
            var semanasAtras = (pesos.Length - 1 - i) * 2;
            var completa = i % 2 == 0; // las medidas, cada 4 semanas; el peso, cada 2
            db.MedicionesCorporales.Add(new MedicionCorporal
            {
                SocioId = socio.Id,
                Fecha = hoy.AddDays(-semanasAtras * 7 - 1),
                Peso = pesos[i],
                Cintura = completa ? 94m - i * 0.8m : null,
                Cadera = completa ? 102m - i * 0.4m : null,
                Pecho = completa ? 104m + i * 0.2m : null,
                Brazo = completa ? 35m + i * 0.15m : null,
                Pierna = completa ? 58m + i * 0.1m : null,
                FechaRegistro = ahora
            });
        }

        db.ObjetivosSocios.Add(new ObjetivoSocio
        {
            SocioId = socio.Id, Tipo = TipoObjetivo.PesoCorporal, Valor = 78m, ValorInicial = 84m, FechaInicio = hoy.AddDays(-99)
        });
        db.ObjetivosSocios.Add(new ObjetivoSocio
        {
            SocioId = socio.Id, Tipo = TipoObjetivo.DiasPorSemana, Valor = 3m, FechaInicio = hoy.AddDays(-99)
        });
        await db.SaveChangesAsync();
        logger.LogInformation("Mediciones y objetivos de ejemplo creados para socio@gym.local");
    }

    private static async Task<ApplicationUser?> CrearUsuarioAsync(
        UserManager<ApplicationUser> userManager, ILogger logger, string email, string password, string rol)
    {
        var existente = await userManager.FindByEmailAsync(email);
        if (existente is not null) return existente;

        var usuario = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
        var resultado = await userManager.CreateAsync(usuario, password);
        if (!resultado.Succeeded)
        {
            logger.LogError("No se pudo crear el usuario {Email}: {Errores}", email,
                string.Join(" ", resultado.Errors.Select(e => e.Description)));
            return null;
        }
        await userManager.AddToRoleAsync(usuario, rol);
        logger.LogInformation("Usuario {Rol} creado: {Email}", rol, email);
        return usuario;
    }
}
