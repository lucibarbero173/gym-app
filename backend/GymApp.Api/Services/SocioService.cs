using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

public interface ISocioService
{
    Task<PaginaDto<SocioListadoDto>> ListarAsync(string? busqueda, EstadoSocio? estado, int pagina, int tamanioPagina);
    Task<SocioDetalleDto> ObtenerAsync(int id);
    Task<SocioDetalleDto> CrearAsync(CrearSocioRequest request);
    Task<SocioDetalleDto> EditarAsync(int id, EditarSocioRequest request);
    Task<SocioDetalleDto> CambiarEstadoAsync(int id, CambiarEstadoSocioRequest request);
    Task ReenviarConfirmacionAsync(int id);
    Task<SocioDetalleDto> CambiarAptoAsync(int id, DateOnly? vencimiento);

    Task<SocioDetalleDto> ObtenerPorUsuarioAsync(Guid usuarioId);
    Task<SocioDetalleDto> EditarMiPerfilAsync(Guid usuarioId, EditarMiPerfilRequest request);
    Task<int> ObtenerIdPorUsuarioAsync(Guid usuarioId);
}

public class SocioService(
    AppDbContext db,
    UserManager<ApplicationUser> userManager,
    IHistorialService historial,
    IEmailCuentaService emailCuenta,
    IAuthService authService,
    IReloj reloj,
    IOptions<GimnasioOptions> gimnasio) : ISocioService
{
    private readonly int _diasAviso = gimnasio.Value.DiasAvisoVencimiento;

    public async Task<PaginaDto<SocioListadoDto>> ListarAsync(string? busqueda, EstadoSocio? estado, int pagina, int tamanioPagina)
    {
        pagina = Math.Max(1, pagina);
        tamanioPagina = Math.Clamp(tamanioPagina, 1, 100);
        var hoy = reloj.Hoy;

        var query = db.Socios.AsNoTracking();

        if (estado is not null)
            query = query.Where(s => s.Estado == estado);

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            // Ignora mayúsculas y acentos: "gomez" encuentra "Gómez".
            var patron = $"%{busqueda.Trim()}%";
            query = query.Where(s =>
                EF.Functions.ILike(EF.Functions.Unaccent(s.Nombre + " " + s.Apellido), EF.Functions.Unaccent(patron)) ||
                EF.Functions.ILike(EF.Functions.Unaccent(s.Apellido + " " + s.Nombre), EF.Functions.Unaccent(patron)) ||
                EF.Functions.ILike(s.Dni, patron) ||
                EF.Functions.ILike(s.Usuario.Email!, patron));
        }

        var total = await query.CountAsync();

        var filas = await query
            .OrderBy(s => s.Apellido).ThenBy(s => s.Nombre)
            .Skip((pagina - 1) * tamanioPagina)
            .Take(tamanioPagina)
            .Select(s => new
            {
                s.Id, s.Nombre, s.Apellido, s.Dni, Email = s.Usuario.Email!, s.Telefono, s.Estado,
                EmailConfirmado = s.Usuario.EmailConfirmed,
                Ultima = s.Membresias
                    .Where(m => m.Estado == EstadoMembresia.Activa)
                    .OrderByDescending(m => m.FechaVencimiento)
                    .Select(m => new { m.Estado, m.FechaInicio, m.FechaVencimiento })
                    .FirstOrDefault(),
                TieneDeuda = s.Membresias.Any(m =>
                    m.Estado == EstadoMembresia.Activa && m.FechaInicio <= hoy &&
                    m.Precio > (m.Pagos.Where(p => p.Estado == EstadoPago.Pagado).Sum(p => (decimal?)p.Importe) ?? 0))
            })
            .ToListAsync();

        var items = filas.Select(f => new SocioListadoDto(
            f.Id, f.Nombre, f.Apellido, f.Dni, f.Email, f.Telefono, f.Estado, f.EmailConfirmado,
            f.Ultima?.FechaVencimiento,
            f.Ultima is null ? null : CuotaCalculo.Situacion(f.Ultima.Estado, f.Ultima.FechaInicio, f.Ultima.FechaVencimiento, hoy, _diasAviso),
            f.TieneDeuda)).ToList();

        return new PaginaDto<SocioListadoDto>(items, total, pagina, tamanioPagina);
    }

    public async Task<SocioDetalleDto> ObtenerAsync(int id)
    {
        var socio = await db.Socios.AsNoTracking().Include(s => s.Usuario).FirstOrDefaultAsync(s => s.Id == id)
            ?? throw new NoEncontradoException("El socio no existe.");
        return ADetalle(socio);
    }

    public async Task<SocioDetalleDto> CrearAsync(CrearSocioRequest request)
    {
        var dni = request.Dni.Trim();
        var email = request.Email.Trim().ToLowerInvariant();
        await ValidarUnicosAsync(dni, email, socioIdExcluido: null);

        var usuario = new ApplicationUser { UserName = email, Email = email };

        await using var transaccion = await db.Database.BeginTransactionAsync();

        (await userManager.CreateAsync(usuario, request.Password)).AsegurarExito();
        (await userManager.AddToRoleAsync(usuario, Roles.Socio)).AsegurarExito();

        var socio = new Socio
        {
            UsuarioId = usuario.Id,
            Nombre = request.Nombre.Trim(),
            Apellido = request.Apellido.Trim(),
            Dni = dni,
            Telefono = Limpiar(request.Telefono),
            FechaNacimiento = request.FechaNacimiento,
            Estado = EstadoSocio.Activo,
            FechaInscripcion = reloj.AhoraUtc,
            ContactoEmergencia = AContacto(request.ContactoEmergencia)
        };
        ValidarFechaNacimiento(socio.FechaNacimiento);
        db.Socios.Add(socio);
        await db.SaveChangesAsync();

        historial.Registrar(nameof(Socio), socio.Id, "Alta", $"Alta del socio {socio.Nombre} {socio.Apellido} (DNI {socio.Dni}).", socio.Id);
        await db.SaveChangesAsync();
        await transaccion.CommitAsync();

        await emailCuenta.EnviarConfirmacionAsync(usuario, socio.Nombre);

        socio.Usuario = usuario;
        return ADetalle(socio);
    }

    public async Task<SocioDetalleDto> EditarAsync(int id, EditarSocioRequest request)
    {
        var socio = await db.Socios.Include(s => s.Usuario).FirstOrDefaultAsync(s => s.Id == id)
            ?? throw new NoEncontradoException("El socio no existe.");

        var dni = request.Dni.Trim();
        var email = request.Email.Trim().ToLowerInvariant();
        await ValidarUnicosAsync(dni, email, socio.Id);
        ValidarFechaNacimiento(request.FechaNacimiento);

        var cambios = new List<string>();
        void Comparar(string campo, string? antes, string? despues)
        {
            if ((antes ?? "") != (despues ?? "")) cambios.Add($"{campo}: '{antes}' → '{despues}'");
        }

        var contacto = AContacto(request.ContactoEmergencia);
        Comparar("Nombre", socio.Nombre, request.Nombre.Trim());
        Comparar("Apellido", socio.Apellido, request.Apellido.Trim());
        Comparar("DNI", socio.Dni, dni);
        Comparar("Teléfono", socio.Telefono, Limpiar(request.Telefono));
        Comparar("Fecha de nacimiento", socio.FechaNacimiento?.ToString("dd/MM/yyyy"), request.FechaNacimiento?.ToString("dd/MM/yyyy"));
        Comparar("Contacto de emergencia", FormatoContacto(socio.ContactoEmergencia), FormatoContacto(contacto));

        socio.Nombre = request.Nombre.Trim();
        socio.Apellido = request.Apellido.Trim();
        socio.Dni = dni;
        socio.Telefono = Limpiar(request.Telefono);
        socio.FechaNacimiento = request.FechaNacimiento;
        socio.ContactoEmergencia = contacto;

        var emailCambio = !string.Equals(socio.Usuario.Email, email, StringComparison.OrdinalIgnoreCase);

        await using var transaccion = await db.Database.BeginTransactionAsync();

        if (emailCambio)
        {
            Comparar("Email", socio.Usuario.Email, email);
            socio.Usuario.Email = email;
            socio.Usuario.UserName = email;
            socio.Usuario.EmailConfirmed = false;
            (await userManager.UpdateAsync(socio.Usuario)).AsegurarExito();
        }

        if (cambios.Count > 0)
            historial.Registrar(nameof(Socio), socio.Id, "Edicion", string.Join("; ", cambios), socio.Id);

        await db.SaveChangesAsync();
        await transaccion.CommitAsync();

        if (emailCambio)
            await emailCuenta.EnviarConfirmacionAsync(socio.Usuario, socio.Nombre);

        return ADetalle(socio);
    }

    public async Task<SocioDetalleDto> CambiarEstadoAsync(int id, CambiarEstadoSocioRequest request)
    {
        var socio = await db.Socios.Include(s => s.Usuario).FirstOrDefaultAsync(s => s.Id == id)
            ?? throw new NoEncontradoException("El socio no existe.");

        var nuevo = request.Estado!.Value;
        if (socio.Estado == nuevo)
            throw new ReglaNegocioException($"El socio ya está en estado {nuevo}.");

        var detalle = $"Estado: {socio.Estado} → {nuevo}.";
        if (!string.IsNullOrWhiteSpace(request.Motivo)) detalle += $" Motivo: {request.Motivo.Trim()}";

        socio.Estado = nuevo;
        historial.Registrar(nameof(Socio), socio.Id, "CambioEstado", detalle, socio.Id);
        await db.SaveChangesAsync();

        return ADetalle(socio);
    }

    public async Task<SocioDetalleDto> CambiarAptoAsync(int id, DateOnly? vencimiento)
    {
        var socio = await db.Socios.Include(s => s.Usuario).FirstOrDefaultAsync(s => s.Id == id)
            ?? throw new NoEncontradoException("El socio no existe.");
        if (vencimiento is not null && vencimiento < reloj.Hoy.AddYears(-5))
            throw new ReglaNegocioException("La fecha de vencimiento del apto no es válida.");

        var antes = socio.AptoFisicoVencimiento?.ToString("dd/MM/yyyy") ?? "sin cargar";
        var despues = vencimiento?.ToString("dd/MM/yyyy") ?? "sin cargar";
        if (antes == despues) return ADetalle(socio);

        socio.AptoFisicoVencimiento = vencimiento;
        historial.Registrar(nameof(Socio), socio.Id, "AptoFisico", $"Vencimiento del apto físico: {antes} → {despues}.", socio.Id);
        await db.SaveChangesAsync();
        return ADetalle(socio);
    }

    public async Task ReenviarConfirmacionAsync(int id)
    {
        var usuarioId = await db.Socios.Where(s => s.Id == id).Select(s => (Guid?)s.UsuarioId).FirstOrDefaultAsync()
            ?? throw new NoEncontradoException("El socio no existe.");
        await authService.ReenviarConfirmacionAsync(usuarioId);
    }

    public async Task<SocioDetalleDto> ObtenerPorUsuarioAsync(Guid usuarioId)
    {
        var socio = await db.Socios.AsNoTracking().Include(s => s.Usuario).FirstOrDefaultAsync(s => s.UsuarioId == usuarioId)
            ?? throw new NoEncontradoException("No se encontró tu ficha de socio.");
        return ADetalle(socio);
    }

    public async Task<SocioDetalleDto> EditarMiPerfilAsync(Guid usuarioId, EditarMiPerfilRequest request)
    {
        var socio = await db.Socios.Include(s => s.Usuario).FirstOrDefaultAsync(s => s.UsuarioId == usuarioId)
            ?? throw new NoEncontradoException("No se encontró tu ficha de socio.");

        var contacto = AContacto(request.ContactoEmergencia);
        var cambios = new List<string>();
        if ((socio.Telefono ?? "") != (Limpiar(request.Telefono) ?? ""))
            cambios.Add($"Teléfono: '{socio.Telefono}' → '{Limpiar(request.Telefono)}'");
        if (FormatoContacto(socio.ContactoEmergencia) != FormatoContacto(contacto))
            cambios.Add($"Contacto de emergencia: '{FormatoContacto(socio.ContactoEmergencia)}' → '{FormatoContacto(contacto)}'");

        socio.Telefono = Limpiar(request.Telefono);
        socio.ContactoEmergencia = contacto;

        if (cambios.Count > 0)
            historial.Registrar(nameof(Socio), socio.Id, "EdicionPropia", string.Join("; ", cambios), socio.Id);

        await db.SaveChangesAsync();
        return ADetalle(socio);
    }

    public async Task<int> ObtenerIdPorUsuarioAsync(Guid usuarioId) =>
        await db.Socios.Where(s => s.UsuarioId == usuarioId).Select(s => (int?)s.Id).FirstOrDefaultAsync()
        ?? throw new NoEncontradoException("No se encontró tu ficha de socio.");

    private async Task ValidarUnicosAsync(string dni, string email, int? socioIdExcluido)
    {
        if (await db.Socios.AnyAsync(s => s.Dni == dni && s.Id != socioIdExcluido))
            throw new ReglaNegocioException($"Ya existe un socio con el DNI {dni}.");

        var normalizado = userManager.NormalizeEmail(email);
        var usuarioExistente = await db.Users.AsNoTracking()
            .Where(u => u.NormalizedEmail == normalizado)
            .Select(u => new { u.Id, SocioId = u.Socio != null ? (int?)u.Socio.Id : null })
            .FirstOrDefaultAsync();
        if (usuarioExistente is not null && (socioIdExcluido is null || usuarioExistente.SocioId != socioIdExcluido))
            throw new ReglaNegocioException($"Ya existe un usuario con el email {email}.");
    }

    private void ValidarFechaNacimiento(DateOnly? fecha)
    {
        if (fecha is null) return;
        if (fecha > reloj.Hoy || fecha < new DateOnly(1900, 1, 1))
            throw new ReglaNegocioException("La fecha de nacimiento no es válida.");
    }

    private static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

    private static ContactoEmergencia AContacto(ContactoEmergenciaDto? dto) => new()
    {
        Nombre = Limpiar(dto?.Nombre),
        Telefono = Limpiar(dto?.Telefono),
        Vinculo = Limpiar(dto?.Vinculo)
    };

    private static string FormatoContacto(ContactoEmergencia c) =>
        string.Join(" / ", new[] { c.Nombre, c.Telefono, c.Vinculo }.Where(x => !string.IsNullOrEmpty(x)));

    private static SocioDetalleDto ADetalle(Socio s) => new(
        s.Id, s.Nombre, s.Apellido, s.Dni, s.Usuario.Email!, s.Usuario.EmailConfirmed, s.Telefono, s.FechaNacimiento,
        s.Estado, s.FechaInscripcion,
        new ContactoEmergenciaDto(s.ContactoEmergencia.Nombre, s.ContactoEmergencia.Telefono, s.ContactoEmergencia.Vinculo),
        s.AptoFisicoVencimiento);
}
