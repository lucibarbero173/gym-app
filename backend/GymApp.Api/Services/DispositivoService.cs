using System.Security.Cryptography;
using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace GymApp.Api.Services;

public interface IDispositivoService
{
    Task<IReadOnlyList<DispositivoDto>> ListarAsync();
    Task<DispositivoCreadoDto> CrearAsync(string nombre);
    Task<DispositivoCreadoDto> RegenerarTokenAsync(int id);
    Task<DispositivoDto> CambiarActivoAsync(int id, bool activo);
}

public class DispositivoService(AppDbContext db, IHistorialService historial, IReloj reloj) : IDispositivoService
{
    public async Task<IReadOnlyList<DispositivoDto>> ListarAsync() =>
        await db.Dispositivos.AsNoTracking().OrderBy(d => d.Nombre)
            .Select(d => new DispositivoDto(d.Id, d.Nombre, d.Activo, d.FechaAlta, d.UltimaConexion))
            .ToListAsync();

    public async Task<DispositivoCreadoDto> CrearAsync(string nombre)
    {
        nombre = nombre.Trim();
        if (await db.Dispositivos.AnyAsync(d => d.Nombre.ToLower() == nombre.ToLower()))
            throw new ReglaNegocioException($"Ya existe un dispositivo llamado '{nombre}'.");

        var token = NuevoToken();
        var dispositivo = new Dispositivo { Nombre = nombre, TokenHash = DispositivoAuthHandler.Hash(token), Activo = true, FechaAlta = reloj.AhoraUtc };
        db.Dispositivos.Add(dispositivo);
        await db.SaveChangesAsync();
        historial.Registrar(nameof(Dispositivo), dispositivo.Id, "Alta", $"Alta del lector de acceso '{nombre}'.");
        await db.SaveChangesAsync();
        return new DispositivoCreadoDto(ADto(dispositivo), token);
    }

    public async Task<DispositivoCreadoDto> RegenerarTokenAsync(int id)
    {
        var dispositivo = await BuscarAsync(id);
        var token = NuevoToken();
        dispositivo.TokenHash = DispositivoAuthHandler.Hash(token);
        historial.Registrar(nameof(Dispositivo), id, "RegenerarToken", $"Nuevo código de vinculación para '{dispositivo.Nombre}' (el anterior dejó de funcionar).");
        await db.SaveChangesAsync();
        return new DispositivoCreadoDto(ADto(dispositivo), token);
    }

    public async Task<DispositivoDto> CambiarActivoAsync(int id, bool activo)
    {
        var dispositivo = await BuscarAsync(id);
        dispositivo.Activo = activo;
        historial.Registrar(nameof(Dispositivo), id, activo ? "Activacion" : "Desactivacion", $"Lector '{dispositivo.Nombre}' {(activo ? "activado" : "desactivado")}.");
        await db.SaveChangesAsync();
        return ADto(dispositivo);
    }

    private async Task<Dispositivo> BuscarAsync(int id) =>
        await db.Dispositivos.FirstOrDefaultAsync(d => d.Id == id) ?? throw new NoEncontradoException("El dispositivo no existe.");

    /// <summary>Token largo y aleatorio (32 bytes). Solo se muestra al crearlo; se guarda su hash.</summary>
    private static string NuevoToken() => "dev_" + WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

    private static DispositivoDto ADto(Dispositivo d) => new(d.Id, d.Nombre, d.Activo, d.FechaAlta, d.UltimaConexion);
}
