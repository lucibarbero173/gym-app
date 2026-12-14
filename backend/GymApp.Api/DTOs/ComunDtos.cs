namespace GymApp.Api.DTOs;

public record PaginaDto<T>(IReadOnlyList<T> Items, int Total, int Pagina, int TamanioPagina);
