using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Services.Common;

/// <summary>Convierte las excepciones de los services en respuestas ProblemDetails con el código HTTP correcto.</summary>
public class ApiExceptionHandler(IProblemDetailsService problemDetails, ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ProblemDetails problem;
        switch (exception)
        {
            case ReglaNegocioException ex when ex.Errores is not null:
                problem = new ValidationProblemDetails(ex.Errores) { Status = StatusCodes.Status400BadRequest, Title = ex.Message };
                break;
            case ReglaNegocioException ex:
                problem = new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = ex.Message };
                break;
            case NoEncontradoException ex:
                problem = new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = ex.Message };
                break;
            case SinPermisoException ex:
                problem = new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = ex.Message };
                break;
            default:
                logger.LogError(exception, "Error no controlado");
                problem = new ProblemDetails { Status = StatusCodes.Status500InternalServerError, Title = "Ocurrió un error inesperado." };
                break;
        }

        httpContext.Response.StatusCode = problem.Status!.Value;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }
}
