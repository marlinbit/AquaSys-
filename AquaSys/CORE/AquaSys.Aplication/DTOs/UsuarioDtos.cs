using System;
using System.ComponentModel.DataAnnotations;

namespace AquaSys.Aplication.DTOs;

public class CrearUsuarioDto
{
    [Required(ErrorMessage = "Debe ingresar el nombre completo del trabajador o usuario.")]
    [MinLength(3, ErrorMessage = "El nombre completo debe tener al menos 3 caracteres.")]
    [MaxLength(120, ErrorMessage = "El nombre no puede superar los 120 caracteres.")]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debe asignar un nombre de usuario para el inicio de sesión.")]
    [MinLength(3, ErrorMessage = "El nombre de usuario debe tener al menos 3 caracteres.")]
    [MaxLength(50, ErrorMessage = "El usuario no puede superar los 50 caracteres.")]
    public string NombreUsuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debe seleccionar un rol válido para el usuario.")]
    [MaxLength(50, ErrorMessage = "El rol no puede superar los 50 caracteres.")]
    public string Rol { get; set; } = "Encargado de Crianza";

    [Required(ErrorMessage = "Debe indicar el departamento de la granja al que pertenece.")]
    [MaxLength(100, ErrorMessage = "El departamento no puede superar los 100 caracteres.")]
    public string Departamento { get; set; } = "Produccion y Crianza";

    [Required(ErrorMessage = "Debe ingresar una contraseña o clave de acceso.")]
    [MinLength(4, ErrorMessage = "La contraseña debe tener al menos 4 caracteres.")]
    public string Password { get; set; } = string.Empty;
}

public class CambiarPasswordDto
{
    [Required(ErrorMessage = "El identificador del usuario es obligatorio.")]
    [Range(1, int.MaxValue, ErrorMessage = "El identificador del usuario debe ser válido.")]
    public int UsuarioId { get; set; }

    [Required(ErrorMessage = "Debe ingresar la nueva contraseña.")]
    [MinLength(4, ErrorMessage = "La contraseña debe tener al menos 4 caracteres.")]
    public string NuevaPassword { get; set; } = string.Empty;
}

public class ActualizarUsuarioDto
{
    [MinLength(3, ErrorMessage = "El nombre completo debe tener al menos 3 caracteres.")]
    [MaxLength(120, ErrorMessage = "El nombre no puede superar los 120 caracteres.")]
    public string? NombreCompleto { get; set; }

    [MinLength(3, ErrorMessage = "El nombre de usuario debe tener al menos 3 caracteres.")]
    [MaxLength(50, ErrorMessage = "El usuario no puede superar los 50 caracteres.")]
    public string? NombreUsuario { get; set; }

    [MaxLength(50, ErrorMessage = "El rol no puede superar los 50 caracteres.")]
    public string? Rol { get; set; }

    [MaxLength(100, ErrorMessage = "El departamento no puede superar los 100 caracteres.")]
    public string? Departamento { get; set; }

    [MinLength(4, ErrorMessage = "La nueva contraseña debe tener al menos 4 caracteres.")]
    public string? NuevaPassword { get; set; }

    public bool? Activo { get; set; }
}

public class LoginInputDto
{
    [Required(ErrorMessage = "Ingrese su nombre de usuario.")]
    public string NombreUsuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingrese su contraseña o PIN.")]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}
