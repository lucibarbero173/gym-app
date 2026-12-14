namespace GymApp.Api.Models;

public static class Roles
{
    public const string Administrador = "Administrador";
    public const string Profesor = "Profesor";
    public const string Socio = "Socio";

    public static readonly string[] Todos = [Administrador, Profesor, Socio];

    /// <summary>
    /// No es un rol de Identity: lo llevan los lectores de acceso autenticados con su token de dispositivo.
    /// </summary>
    public const string Dispositivo = "Dispositivo";
}
