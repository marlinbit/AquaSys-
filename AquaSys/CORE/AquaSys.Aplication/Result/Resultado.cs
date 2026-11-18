using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using AquaSys.Domain.Exceptions;

namespace AquaSys.Aplication.Result;

/// <summary>
/// Contenedor genérico para estandarizar el flujo de respuestas (Railway-Oriented Programming).
/// Permite manejar y transportar de forma homogénea éxitos, errores de validación y excepciones de dominio.
/// </summary>
public class Resultado
{
    [JsonPropertyName("exito")]
    public bool Exito { get; set; }

    [JsonPropertyName("mensaje")]
    public string Mensaje { get; set; } = string.Empty;

    [JsonPropertyName("codigoEstado")]
    public int CodigoEstado { get; set; } = 200;

    [JsonPropertyName("codigoError")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CodigoError { get; set; }

    [JsonPropertyName("datos")]
    public virtual object? Datos { get; set; }

    [JsonPropertyName("errores")]
    public List<string> Errores { get; set; } = new();

    public static Resultado Ok(string mensaje = "") => new()
    {
        Exito = true,
        Mensaje = mensaje,
        CodigoEstado = 200,
        Datos = null,
        Errores = new()
    };

    public static Resultado Creado(string mensaje = "") => new()
    {
        Exito = true,
        Mensaje = mensaje,
        CodigoEstado = 201,
        Datos = null,
        Errores = new()
    };

    public static Resultado NoEncontrado(string mensaje) => new()
    {
        Exito = false,
        Mensaje = mensaje,
        CodigoEstado = 404,
        CodigoError = "ERR-404",
        Datos = null,
        Errores = new() { mensaje }
    };

    public static Resultado NoAutorizado(string mensaje) => new()
    {
        Exito = false,
        Mensaje = mensaje,
        CodigoEstado = 403,
        CodigoError = "ERR-403",
        Datos = null,
        Errores = new() { mensaje }
    };

    public static Resultado Falla(string mensaje, List<string>? errores = null, int codigoEstado = 400, string? codigoError = null) => new()
    {
        Exito = false,
        Mensaje = mensaje,
        CodigoEstado = codigoEstado,
        CodigoError = codigoError,
        Datos = null,
        Errores = errores ?? (string.IsNullOrWhiteSpace(mensaje) ? new() : new() { mensaje })
    };

    /// <summary>
    /// Construye un Resultado homogéneo a partir de una excepción de la capa de Dominio.
    /// </summary>
    public static Resultado DesdeExcepcion(DomainException ex) => new()
    {
        Exito = false,
        Mensaje = ex.Message,
        CodigoEstado = ex is EntidadNoEncontradaException ? 404 : 400,
        CodigoError = ex.CodigoError,
        Datos = null,
        Errores = new() { ex.Message }
    };
}

/// <summary>
/// Contenedor genérico tipado (TResult) para transportar datos y estado hacia los controladores de la API.
/// </summary>
/// <typeparam name="T">Tipo del objeto de datos transportado.</typeparam>
public class Resultado<T> : Resultado
{
    [JsonPropertyName("datos")]
    public new T? Datos
    {
        get => base.Datos is T val ? val : default;
        set => base.Datos = value;
    }

    public static Resultado<T> Ok(T datos, string mensaje = "") => new()
    {
        Exito = true,
        Datos = datos,
        Mensaje = mensaje,
        CodigoEstado = 200,
        Errores = new()
    };

    public static Resultado<T> Creado(T datos, string mensaje = "") => new()
    {
        Exito = true,
        Datos = datos,
        Mensaje = mensaje,
        CodigoEstado = 201,
        Errores = new()
    };

    public new static Resultado<T> NoEncontrado(string mensaje) => new()
    {
        Exito = false,
        Datos = default,
        Mensaje = mensaje,
        CodigoEstado = 404,
        CodigoError = "ERR-404",
        Errores = new() { mensaje }
    };

    public new static Resultado<T> NoAutorizado(string mensaje) => new()
    {
        Exito = false,
        Datos = default,
        Mensaje = mensaje,
        CodigoEstado = 403,
        CodigoError = "ERR-403",
        Errores = new() { mensaje }
    };

    public new static Resultado<T> Falla(string mensaje, List<string>? errores = null, int codigoEstado = 400, string? codigoError = null) => new()
    {
        Exito = false,
        Datos = default,
        Mensaje = mensaje,
        CodigoEstado = codigoEstado,
        CodigoError = codigoError,
        Errores = errores ?? (string.IsNullOrWhiteSpace(mensaje) ? new() : new() { mensaje })
    };

    /// <summary>
    /// Construye un Resultado tipado homogéneo a partir de una excepción de la capa de Dominio.
    /// </summary>
    public new static Resultado<T> DesdeExcepcion(DomainException ex) => new()
    {
        Exito = false,
        Datos = default,
        Mensaje = ex.Message,
        CodigoEstado = ex is EntidadNoEncontradaException ? 404 : 400,
        CodigoError = ex.CodigoError,
        Errores = new() { ex.Message }
    };
}
