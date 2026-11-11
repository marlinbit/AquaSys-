using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace AquaSys.Aplication.Result;

public class Resultado
{
    [JsonPropertyName("exito")]
    public bool Exito { get; set; }

    [JsonPropertyName("mensaje")]
    public string Mensaje { get; set; } = string.Empty;

    [JsonPropertyName("datos")]
    public virtual object? Datos { get; set; }

    [JsonPropertyName("errores")]
    public List<string> Errores { get; set; } = new();

    public static Resultado Ok(string mensaje = "") => new()
    {
        Exito = true,
        Mensaje = mensaje,
        Datos = null,
        Errores = new()
    };

    public static Resultado Falla(string mensaje, List<string>? errores = null) => new()
    {
        Exito = false,
        Mensaje = mensaje,
        Datos = null,
        Errores = errores ?? (string.IsNullOrWhiteSpace(mensaje) ? new() : new() { mensaje })
    };
}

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
        Errores = new()
    };

    public new static Resultado<T> Falla(string mensaje, List<string>? errores = null) => new()
    {
        Exito = false,
        Datos = default,
        Mensaje = mensaje,
        Errores = errores ?? (string.IsNullOrWhiteSpace(mensaje) ? new() : new() { mensaje })
    };
}
