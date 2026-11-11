using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using AquaSys.Aplication.Result;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace AquaSys.API.Middleware;

/// <summary>
/// Middleware global para enmascaramiento estricto de excepciones (Exception Masking).
/// Garantiza que jamás se filtren detalles de SqlException, DbUpdateException, nombres de tablas,
/// restricciones de llaves foráneas ni StackTrace hacia Swagger UI o clientes externos.
/// </summary>
public class ErrorMaskingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorMaskingMiddleware> _logger;

    public ErrorMaskingMiddleware(RequestDelegate next, ILogger<ErrorMaskingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Excepción no controlada interceptada en el pipeline HTTP para la ruta {Path}", context.Request.Path);
            await HandleExceptionAsync(context);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;

        var respuesta = new Resultado
        {
            Exito = false,
            Mensaje = "Ocurrió un error interno al procesar la operación en la base de datos. Por favor, verifique los datos o contacte al administrador.",
            Datos = null,
            Errores = new List<string>
            {
                "No se pudo completar la operación debido a un error interno del servidor."
            }
        };

        var opciones = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        var json = JsonSerializer.Serialize(respuesta, opciones);
        return context.Response.WriteAsync(json);
    }
}

