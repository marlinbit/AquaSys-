using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using AquaSys.Aplication.Result;
using AquaSys.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace AquaSys.API.Middleware;

/// <summary>
/// Middleware global para manejo homogéneo de excepciones de dominio y enmascaramiento de errores técnicos.
/// Si se lanza una DomainException, responde automáticamente con HTTP 400/404 y el mensaje de negocio.
/// Si ocurre un error de infraestructura o base de datos, enmascara el detalle devolviendo HTTP 500.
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
        catch (DomainException dex)
        {
            _logger.LogWarning("Infracción de regla de dominio capturada [{CodigoError}]: {Mensaje}", dex.CodigoError, dex.Message);
            await HandleDomainExceptionAsync(context, dex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Excepción técnica no controlada interceptada en el pipeline HTTP para la ruta {Path}", context.Request.Path);
            await HandleTechnicalExceptionAsync(context);
        }
    }

    private static Task HandleDomainExceptionAsync(HttpContext context, DomainException dex)
    {
        context.Response.ContentType = "application/json";
        int statusCode = dex is EntidadNoEncontradaException ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest;
        context.Response.StatusCode = statusCode;

        var respuesta = Resultado.DesdeExcepcion(dex);

        var opciones = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        var json = JsonSerializer.Serialize(respuesta, opciones);
        return context.Response.WriteAsync(json);
    }

    private static Task HandleTechnicalExceptionAsync(HttpContext context)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;

        var respuesta = new Resultado
        {
            Exito = false,
            CodigoEstado = StatusCodes.Status500InternalServerError,
            CodigoError = "ERR-500",
            Mensaje = "Ocurrió un inconveniente al procesar la solicitud en el servidor local de la granja. La operación fue cancelada de forma segura.",
            Datos = null,
            Errores = new List<string>
            {
                "No se pudo completar la operación debido a un inconveniente interno en el servidor."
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
