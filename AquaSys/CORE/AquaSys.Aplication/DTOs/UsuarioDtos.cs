using System;
using System.ComponentModel.DataAnnotations;

namespace AquaSys.Aplication.DTOs;

public class CrearUsuarioDto
{
    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    [MaxLength(120, ErrorMessage = "El nombre no puede superar los 120 caracteres.")]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre de usuario es obligatorio.")]
    [MaxLength(50, ErrorMessage = "El usuario no puede superar los 50 caracteres.")]
    public string NombreUsuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "Seleccione el rol o puesto.")]
    [MaxLength(50)]
    public string Rol { get; set; } = "Encargado de Crianza";

    [Required(ErrorMessage = "Seleccione el departamento.")]
    [MaxLength(100)]
    public string Departamento { get; set; } = "Producción y Crianza";

    [Required(ErrorMessage = "Ingrese una contraseña o PIN inicial.")]
    [MinLength(4, ErrorMessage = "La contraseña debe tener al menos 4 caracteres.")]
    public string Password { get; set; } = string.Empty;
}

public class CambiarPasswordDto
{
    [Required]
    public int UsuarioId { get; set; }

    [Required(ErrorMessage = "Ingrese la nueva contraseña.")]
    [MinLength(4, ErrorMessage = "La contraseña debe tener al menos 4 caracteres.")]
    public string NuevaPassword { get; set; } = string.Empty;
}

public class LoginInputDto
{
    [Required(ErrorMessage = "Ingrese su nombre de usuario.")]
    public string NombreUsuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingrese su contraseña o PIN.")]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

