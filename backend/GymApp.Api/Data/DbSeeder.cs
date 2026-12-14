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
    public static async Task SeedAsync(IServiceProvider services)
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

        await CrearUsuarioAsync(userManager, logger, "profesor@gym.local", devPassword, Roles.Profesor);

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
