namespace GymApp.Api.Models;

public static class Roles
{
    public const string Administrador = "Administrador";
    public const string Profesor = "Profesor";
    public const string Socio = "Socio";

    public static readonly string[] Todos = [Administrador, Profesor, Socio];
}
