namespace AquaSys.Aplication.Result;

public class Resultado
{
    public bool Exito { get; set; }
    public string Mensaje { get; set; } = string.Empty;

    public static Resultado Ok(string mensaje = "") => new() { Exito = true, Mensaje = mensaje };
    public static Resultado Falla(string mensaje) => new() { Exito = false, Mensaje = mensaje };
}

public class Resultado<T> : Resultado
{
    public T? Datos { get; set; }

    public static Resultado<T> Ok(T datos, string mensaje = "") => new() { Exito = true, Datos = datos, Mensaje = mensaje };
    public new static Resultado<T> Falla(string mensaje) => new() { Exito = false, Mensaje = mensaje };
}
