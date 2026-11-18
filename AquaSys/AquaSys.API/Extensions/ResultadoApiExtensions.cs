using System;
using AquaSys.Aplication.Result;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AquaSys.API.Extensions;

/// <summary>
/// Métodos de extensión para 'aterrizar' objetos Resultado / Resultado&lt;T&gt; (TResult)
/// directamente en ActionResult desde cualquier controlador.
/// </summary>
public static class ResultadoApiExtensions
{
    public static ActionResult Aterrizar<T>(this Resultado<T> resultado, ControllerBase controller, int? statusCodeExito = null)
    {
        if (resultado == null)
        {
            return controller.NotFound(Resultado<T>.NoEncontrado("El recurso solicitado no fue localizado."));
        }

        if (resultado.Exito)
        {
            int status = statusCodeExito ?? (resultado.CodigoEstado > 0 ? resultado.CodigoEstado : StatusCodes.Status200OK);
            return controller.StatusCode(status, resultado);
        }

        int statusFalla = resultado.CodigoEstado switch
        {
            404 => StatusCodes.Status404NotFound,
            403 => StatusCodes.Status403Forbidden,
            401 => StatusCodes.Status401Unauthorized,
            409 => StatusCodes.Status409Conflict,
            _ => MapearStatusPorMensaje(resultado.Mensaje)
        };

        return controller.StatusCode(statusFalla, resultado);
    }

    public static ActionResult Aterrizar(this Resultado resultado, ControllerBase controller, int? statusCodeExito = null)
    {
        if (resultado == null)
        {
            return controller.NotFound(Resultado.NoEncontrado("El recurso solicitado no fue localizado."));
        }

        if (resultado.Exito)
        {
            int status = statusCodeExito ?? (resultado.CodigoEstado > 0 ? resultado.CodigoEstado : StatusCodes.Status200OK);
            return controller.StatusCode(status, resultado);
        }

        int statusFalla = resultado.CodigoEstado switch
        {
            404 => StatusCodes.Status404NotFound,
            403 => StatusCodes.Status403Forbidden,
            401 => StatusCodes.Status401Unauthorized,
            409 => StatusCodes.Status409Conflict,
            _ => MapearStatusPorMensaje(resultado.Mensaje)
        };

        return controller.StatusCode(statusFalla, resultado);
    }

    private static int MapearStatusPorMensaje(string mensaje)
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

        return StatusCodes.Status400BadRequest;
    }
}
