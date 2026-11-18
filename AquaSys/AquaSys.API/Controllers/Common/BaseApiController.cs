using System;
using System.Collections.Generic;
using System.Linq;
using AquaSys.Aplication.Result;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AquaSys.API.Controllers.Common;

/// <summary>
/// Controlador base genérico para todos los endpoints de AquaSys.API.
/// Proporciona una implementación genérica y reutilizable para 'aterrizar' (transformar y enviar)
/// los objetos Resultado / Resultado&lt;T&gt; (TResult) en respuestas HTTP con códigos de estado semánticos.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public abstract class BaseApiController : ControllerBase
{
    /// <summary>
    /// Aterriza y envía de forma genérica un Resultado tipado (Resultado&lt;T&gt;) como IActionResult.
    /// </summary>
    /// <typeparam name="T">Tipo del dato de respuesta.</typeparam>
    /// <param name="resultado">Objeto de resultado genérico.</param>
    /// <param name="statusCodeExito">Código HTTP a usar si la operación fue exitosa (por defecto toma resultado.CodigoEstado o 200 OK).</param>
    protected ActionResult AterrizarRespuesta<T>(Resultado<T> resultado, int? statusCodeExito = null)
    {
        if (resultado == null)
        {
            return NotFound(Resultado<T>.NoEncontrado("El recurso solicitado no fue localizado."));
        }

        if (resultado.Exito)
        {
            int status = statusCodeExito ?? (resultado.CodigoEstado > 0 ? resultado.CodigoEstado : StatusCodes.Status200OK);
            return StatusCode(status, resultado);
        }

        // Determinar código HTTP según CodigoEstado explícito o análisis semántico del mensaje
        int statusFalla = resultado.CodigoEstado switch
        {
            404 => StatusCodes.Status404NotFound,
            403 => StatusCodes.Status403Forbidden,
            401 => StatusCodes.Status401Unauthorized,
            409 => StatusCodes.Status409Conflict,
            _ => DeterminarStatusPorMensaje(resultado.Mensaje)
        };

        return StatusCode(statusFalla, resultado);
    }

    /// <summary>
    /// Aterriza y envía de forma genérica un Resultado no genérico como IActionResult.
    /// </summary>
    /// <param name="resultado">Objeto de resultado no genérico.</param>
    /// <param name="statusCodeExito">Código HTTP de éxito.</param>
    protected ActionResult AterrizarRespuesta(Resultado resultado, int? statusCodeExito = null)
    {
        if (resultado == null)
        {
            return NotFound(Resultado.NoEncontrado("El recurso solicitado no fue localizado."));
        }

        if (resultado.Exito)
        {
            int status = statusCodeExito ?? (resultado.CodigoEstado > 0 ? resultado.CodigoEstado : StatusCodes.Status200OK);
            return StatusCode(status, resultado);
        }

        int statusFalla = resultado.CodigoEstado switch
        {
            404 => StatusCodes.Status404NotFound,
            403 => StatusCodes.Status403Forbidden,
            401 => StatusCodes.Status401Unauthorized,
            409 => StatusCodes.Status409Conflict,
            _ => DeterminarStatusPorMensaje(resultado.Mensaje)
        };

        return StatusCode(statusFalla, resultado);
    }

    /// <summary>
    /// Extrae los errores de validación de ModelState de forma homogénea.
    /// </summary>
    protected List<string> ObtenerErroresValidacion()
    {
        return ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => e.ErrorMessage)
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct()
            .ToList();
    }

    /// <summary>
    /// Mapea semánticamente palabras clave comunes en errores de negocio a códigos de estado HTTP estándar.
    /// </summary>
    private static int DeterminarStatusPorMensaje(string mensaje)
    {
        if (string.IsNullOrWhiteSpace(mensaje))
            return StatusCodes.Status400BadRequest;

        if (mensaje.Contains("no existe", StringComparison.OrdinalIgnoreCase) ||
            mensaje.Contains("no se encontró", StringComparison.OrdinalIgnoreCase) ||
            mensaje.Contains("no encontrado", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCodes.Status404NotFound;
        }

        if (mensaje.Contains("acceso denegado", StringComparison.OrdinalIgnoreCase) ||
            mensaje.Contains("no autorizado", StringComparison.OrdinalIgnoreCase) ||
            mensaje.Contains("no tiene permisos", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCodes.Status403Forbidden;
        }

        if (mensaje.Contains("ya existe", StringComparison.OrdinalIgnoreCase) ||
            mensaje.Contains("conflicto", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCodes.Status409Conflict;
        }

        return StatusCodes.Status400BadRequest;
    }
}
