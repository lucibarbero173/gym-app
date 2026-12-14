using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GymApp.Api.Services;

public interface IProfesorService
{
    Task<IReadOnlyList<ProfesorDto>> ListarAsync(bool incluirInactivos);
    Task<ProfesorDto> ObtenerAsync(int id);
    Task<ProfesorDto> CrearAsync(CrearProfesorRequest request);
    Task<ProfesorDto> EditarAsync(int id, EditarProfesorRequest request);
    Task<ProfesorDto> CambiarActivoAsync(int id, bool activo);
    Task<ProfesorDto> GuardarHorariosAsync(int id, IReadOnlyList<HorarioDto> horarios);
    Task ReenviarConfirmacionAsync(int id);

    /// <summary>Grilla semanal de todos los profesores activos.</summary>
    Task<IReadOnlyList<FranjaHorarioDto>> ListarHorariosAsync();

    /// <summary>Id del profesor logueado. Falla si el usuario no es un profesor activo.</summary>
    Task<int> IdActualAsync();
    Task<ProfesorDto> ObtenerActualAsync();
    Task<ProfesorDto> GuardarMisHorariosAsync(IReadOnlyList<HorarioDto> horarios);
}

public class ProfesorService(
    AppDbContext db,
    UserManager<ApplicationUser> userManager,
    IHistorialService historial,
    IEmailCuentaService emailCuenta,
    IAuthService authService,
    IUsuarioActual usuarioActual,
    IReloj reloj) : IProfesorService
{
    public async Task<IReadOnlyList<ProfesorDto>> ListarAsync(bool incluirInactivos)
    {
        var query = Consulta().AsNoTracking();
        if (!incluirInactivos) query = query.Where(p => p.Activo);
        var profesores = await query.OrderBy(p => p.Apellido).ThenBy(p => p.Nombre).ToListAsync();
        var alumnos = await ContarAlumnosAsync(profesores.Select(p => p.Id).ToList());
        return profesores.Select(p => ADto(p, alumnos.GetValueOrDefault(p.Id))).ToList();
    }

    public async Task<ProfesorDto> ObtenerAsync(int id)
    {
        var profesor = await Consulta().AsNoTracking().FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new NoEncontradoException("El profesor no existe.");
        return ADto(profesor, (await ContarAlumnosAsync([id])).GetValueOrDefault(id));
    }

    public async Task<ProfesorDto> CrearAsync(CrearProfesorRequest request)
    {
        var dni = request.Dni.Trim();
        var email = request.Email.Trim().ToLowerInvariant();
        await ValidarUnicosAsync(dni, email, null);

        var usuario = new ApplicationUser { UserName = email, Email = email };
        await using var transaccion = await db.Database.BeginTransactionAsync();

        (await userManager.CreateAsync(usuario, request.Password)).AsegurarExito();
        (await userManager.AddToRoleAsync(usuario, Roles.Profesor)).AsegurarExito();

        var profesor = new Profesor
        {
            UsuarioId = usuario.Id,
            Nombre = request.Nombre.Trim(),
            Apellido = request.Apellido.Trim(),
            Dni = dni,
            Telefono = Limpiar(request.Telefono),
            Especialidad = Limpiar(request.Especialidad),
            FechaAlta = reloj.AhoraUtc
        };
        db.Profesores.Add(profesor);
        await db.SaveChangesAsync();
        historial.Registrar(nameof(Profesor), profesor.Id, "Alta", $"Alta del profesor {profesor.Nombre} {profesor.Apellido} (DNI {dni}).");
        await db.SaveChangesAsync();
        await transaccion.CommitAsync();

        await emailCuenta.EnviarConfirmacionAsync(usuario, profesor.Nombre);
        return await ObtenerAsync(profesor.Id);
    }

    public async Task<ProfesorDto> EditarAsync(int id, EditarProfesorRequest request)
    {
        var profesor = await db.Profesores.Include(p => p.Usuario).FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new NoEncontradoException("El profesor no existe.");
        var dni = request.Dni.Trim();
        var email = request.Email.Trim().ToLowerInvariant();
        await ValidarUnicosAsync(dni, email, profesor.UsuarioId);

        var cambios = new List<string>();
        void Comparar(string campo, string? antes, string? despues)
        {
            if ((antes ?? "") != (despues ?? "")) cambios.Add($"{campo}: '{antes}' → '{despues}'");
        }
        Comparar("Nombre", profesor.Nombre, request.Nombre.Trim());
        Comparar("Apellido", profesor.Apellido, request.Apellido.Trim());
        Comparar("DNI", profesor.Dni, dni);
        Comparar("Teléfono", profesor.Telefono, Limpiar(request.Telefono));
        Comparar("Especialidad", profesor.Especialidad, Limpiar(request.Especialidad));

        profesor.Nombre = request.Nombre.Trim();
        profesor.Apellido = request.Apellido.Trim();
        profesor.Dni = dni;
        profesor.Telefono = Limpiar(request.Telefono);
        profesor.Especialidad = Limpiar(request.Especialidad);

        var emailCambio = !string.Equals(profesor.Usuario.Email, email, StringComparison.OrdinalIgnoreCase);
        await using var transaccion = await db.Database.BeginTransactionAsync();
        if (emailCambio)
        {
            Comparar("Email", profesor.Usuario.Email, email);
            profesor.Usuario.Email = email;
            profesor.Usuario.UserName = email;
            profesor.Usuario.EmailConfirmed = false;
            (await userManager.UpdateAsync(profesor.Usuario)).AsegurarExito();
        }
        if (cambios.Count > 0)
            historial.Registrar(nameof(Profesor), profesor.Id, "Edicion", string.Join("; ", cambios));
        await db.SaveChangesAsync();
        await transaccion.CommitAsync();

        if (emailCambio) await emailCuenta.EnviarConfirmacionAsync(profesor.Usuario, profesor.Nombre);
        return await ObtenerAsync(id);
    }

    public async Task<ProfesorDto> CambiarActivoAsync(int id, bool activo)
    {
        var profesor = await db.Profesores.FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new NoEncontradoException("El profesor no existe.");
        if (profesor.Activo == activo) return await ObtenerAsync(id);

        profesor.Activo = activo;
        historial.Registrar(nameof(Profesor), id, activo ? "Reactivacion" : "Baja",
            activo ? "Se reactivó al profesor." : "Se dio de baja al profesor: ya no puede iniciar sesión. Sus rutinas siguen visibles para los socios.");
        await db.SaveChangesAsync();
        return await ObtenerAsync(id);
    }

    public async Task<ProfesorDto> GuardarHorariosAsync(int id, IReadOnlyList<HorarioDto> horarios)
    {
        var profesor = await db.Profesores.Include(p => p.Horarios).FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new NoEncontradoException("El profesor no existe.");
        ValidarHorarios(horarios);

        db.HorariosProfesores.RemoveRange(profesor.Horarios);
        profesor.Horarios = horarios.Select(h => new HorarioProfesor
        {
            Dia = h.Dia!.Value,
            Desde = h.Desde!.Value,
            Hasta = h.Hasta!.Value,
            Actividad = Limpiar(h.Actividad)
        }).ToList();
        await db.SaveChangesAsync();
        return await ObtenerAsync(id);
    }

    public async Task ReenviarConfirmacionAsync(int id)
    {
        var usuarioId = await db.Profesores.Where(p => p.Id == id).Select(p => (Guid?)p.UsuarioId).FirstOrDefaultAsync()
            ?? throw new NoEncontradoException("El profesor no existe.");
        await authService.ReenviarConfirmacionAsync(usuarioId);
    }

    public async Task<IReadOnlyList<FranjaHorarioDto>> ListarHorariosAsync()
    {
        var filas = await db.HorariosProfesores.AsNoTracking()
            .Where(h => h.Profesor.Activo)
            .Select(h => new { h.ProfesorId, h.Profesor.Nombre, h.Profesor.Apellido, h.Dia, h.Desde, h.Hasta, h.Actividad })
            .ToListAsync();
        return filas
            .OrderBy(f => f.Dia).ThenBy(f => f.Desde)
            .Select(f => new FranjaHorarioDto(f.ProfesorId, $"{f.Nombre} {f.Apellido}", f.Dia, f.Desde, f.Hasta, f.Actividad))
            .ToList();
    }

    public async Task<int> IdActualAsync()
    {
        var usuarioId = usuarioActual.IdRequerido;
        var profesor = await db.Profesores.AsNoTracking()
            .Where(p => p.UsuarioId == usuarioId)
            .Select(p => new { p.Id, p.Activo })
            .FirstOrDefaultAsync()
            ?? throw new SinPermisoException("Tu usuario no tiene una ficha de profesor. Pedile al administrador que la cree.");
        if (!profesor.Activo) throw new SinPermisoException("Tu usuario de profesor está dado de baja.");
        return profesor.Id;
    }

    public async Task<ProfesorDto> ObtenerActualAsync() => await ObtenerAsync(await IdActualAsync());

    public async Task<ProfesorDto> GuardarMisHorariosAsync(IReadOnlyList<HorarioDto> horarios) =>
        await GuardarHorariosAsync(await IdActualAsync(), horarios);

    private IQueryable<Profesor> Consulta() => db.Profesores.Include(p => p.Usuario).Include(p => p.Horarios);

    /// <summary>Alumnos activos: socios distintos con una rutina activa de cada profesor.</summary>
    private async Task<Dictionary<int, int>> ContarAlumnosAsync(List<int> ids) =>
        await db.Rutinas
            .Where(r => ids.Contains(r.ProfesorId) && r.Estado == EstadoRutina.Activa)
            .GroupBy(r => r.ProfesorId)
            .Select(g => new { g.Key, Cantidad = g.Select(r => r.SocioId).Distinct().Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Cantidad);

    private static void ValidarHorarios(IReadOnlyList<HorarioDto> horarios)
    {
        if (horarios.Count > 50) throw new ReglaNegocioException("Son demasiadas franjas horarias.");
        foreach (var h in horarios)
            if (h.Hasta <= h.Desde)
                throw new ReglaNegocioException($"El horario del {Texto(h.Dia!.Value)} termina antes de empezar ({h.Desde:HH\\:mm} a {h.Hasta:HH\\:mm}).");

        foreach (var dia in horarios.GroupBy(h => h.Dia))
        {
            var ordenadas = dia.OrderBy(h => h.Desde).ToList();
            for (var i = 1; i < ordenadas.Count; i++)
                if (ordenadas[i].Desde < ordenadas[i - 1].Hasta)
                    throw new ReglaNegocioException($"Hay dos franjas que se superponen el {Texto(dia.Key!.Value)}.");
        }
    }

    private static string Texto(DiaSemana dia) => dia switch
    {
        DiaSemana.Miercoles => "miércoles",
        DiaSemana.Sabado => "sábado",
        _ => dia.ToString().ToLowerInvariant()
    };

    private async Task ValidarUnicosAsync(string dni, string email, Guid? usuarioIdExcluido)
    {
        if (await db.Profesores.AnyAsync(p => p.Dni == dni && p.UsuarioId != usuarioIdExcluido))
            throw new ReglaNegocioException($"Ya existe un profesor con el DNI {dni}.");
        var normalizado = userManager.NormalizeEmail(email);
        if (await db.Users.AnyAsync(u => u.NormalizedEmail == normalizado && u.Id != usuarioIdExcluido))
            throw new ReglaNegocioException($"Ya existe un usuario con el email {email}.");
    }

    private static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

    private static ProfesorDto ADto(Profesor p, int alumnos) => new(
        p.Id, p.Nombre, p.Apellido, p.Dni, p.Usuario.Email!, p.Usuario.EmailConfirmed, p.Telefono, p.Especialidad,
        p.Activo, p.FechaAlta, alumnos,
        p.Horarios.OrderBy(h => h.Dia).ThenBy(h => h.Desde).Select(h => new HorarioDto(h.Dia, h.Desde, h.Hasta, h.Actividad)).ToList());
}
