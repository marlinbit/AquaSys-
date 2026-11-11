using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Domain.Entities;
using AquaSys.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AquaSys.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class UsuariosController : ControllerBase
{
    private readonly AquaSysDbContext _context;

    public UsuariosController(AquaSysDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// HU-14: Obtiene la lista de usuarios registrados en el sistema.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerUsuarios()
    {
        var usuarios = await _context.Usuarios
            .OrderBy(u => u.Id)
            .Select(u => new
            {
                u.Id,
                u.NombreCompleto,
                u.NombreUsuario,
                u.Rol,
                u.Departamento,
                u.Activo,
                u.CuentaBloqueada,
                u.IntentosFallidosConsecutivos,
                u.FechaCreacion,
                u.FechaUltimoAccesoExitoso
            })
            .ToListAsync();

        return Ok(usuarios);
    }

    /// <summary>
    /// HU-14: Registra una nueva cuenta de usuario con rol asignado. Disfraza y valida todos los campos.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CrearUsuario([FromBody] CrearUsuarioDto dto)
    {
        if (!ModelState.IsValid)
        {
            var errores = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .Distinct()
                .ToList();

            string mensaje = errores.Count switch
            {
                0 => "Los datos ingresados para el nuevo usuario no son válidos.",
                1 => errores[0],
                _ => $"Se encontraron {errores.Count} errores al registrar el usuario: {string.Join(" | ", errores)}"
            };

            return BadRequest(new { exito = false, mensaje, errores });
        }

        if (string.IsNullOrWhiteSpace(dto.NombreCompleto) || dto.NombreCompleto.Trim().Length < 3)
        {
            return BadRequest(new { exito = false, mensaje = "Debe ingresar el nombre completo del trabajador (mínimo 3 caracteres)." });
        }

        string usuarioNormalizado = dto.NombreUsuario?.Trim().ToLower() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(usuarioNormalizado) || usuarioNormalizado.Length < 3)
        {
            return BadRequest(new { exito = false, mensaje = "Debe asignar un nombre de usuario para el inicio de sesión (mínimo 3 caracteres)." });
        }

        bool existe = await _context.Usuarios.AnyAsync(u => u.NombreUsuario.ToLower() == usuarioNormalizado);
        if (existe)
        {
            return BadRequest(new { exito = false, mensaje = $"El nombre de usuario '{dto.NombreUsuario?.Trim()}' ya está registrado. Por favor elija otro nombre." });
        }

        if (string.IsNullOrWhiteSpace(dto.Rol))
        {
            return BadRequest(new { exito = false, mensaje = "Debe seleccionar un rol válido para el usuario ('Propietario / Administrador', 'Encargado de Crianza' o 'Encargada de Ventas')." });
        }

        if (string.IsNullOrWhiteSpace(dto.Departamento))
        {
            return BadRequest(new { exito = false, mensaje = "Debe indicar el departamento de la granja al que pertenece el usuario." });
        }

        if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 4)
        {
            return BadRequest(new { exito = false, mensaje = "La contraseña debe tener al menos 4 caracteres." });
        }

        string hash = HashPassword(dto.Password);
        var nuevoUsuario = new Usuario
        {
            NombreCompleto = dto.NombreCompleto!.Trim(),
            NombreUsuario = dto.NombreUsuario!.Trim(),
            Rol = dto.Rol!.Trim(),
            Departamento = dto.Departamento!.Trim(),
            PasswordHash = hash,
            AlgoritmoHash = "SHA-256",
            Activo = true,
            FechaCreacion = DateTime.Now
        };

        _context.Usuarios.Add(nuevoUsuario);
        await _context.SaveChangesAsync();

        _context.BitacorasAuditoria.Add(new BitacoraAuditoria
        {
            UsuarioId = nuevoUsuario.Id,
            RolUsuarioEnEvento = nuevoUsuario.Rol,
            Modulo = "Seguridad",
            TipoOperacion = "CrearUsuario",
            EntidadAfectada = "Usuario",
            RegistroAfectadoId = nuevoUsuario.Id,
            DescripcionOperacion = $"Se creó el usuario '{nuevoUsuario.NombreUsuario}' con rol '{nuevoUsuario.Rol}'."
        });
        await _context.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, new
        {
            exito = true,
            mensaje = $"Usuario '{nuevoUsuario.NombreUsuario}' creado exitosamente.",
            usuarioId = nuevoUsuario.Id
        });
    }

    /// <summary>
    /// HU-14 / RNF-03: Desbloquea la cuenta de un usuario. Solo el usuario 1 (Propietario principal) tiene autorización.
    /// Valida además si el usuario ya se encuentra desbloqueado.
    /// </summary>
    [HttpPost("{id:int}/desbloquear")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DesbloquearUsuario(int id, [FromQuery] int administradorId = 1)
    {
        // 1. Solo el usuario 1 (Propietario Don Ramón Santana) puede desbloquear
        if (administradorId != 1)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                exito = false,
                mensaje = "Acceso denegado: Solo el Propietario principal (Usuario #1 - Don Ramón Santana) tiene autorización para desbloquear cuentas."
            });
        }

        if (id <= 0)
        {
            return BadRequest(new { exito = false, mensaje = "El identificador del usuario no es válido." });
        }

        var usuario = await _context.Usuarios.FindAsync(id);
        if (usuario == null)
        {
            return NotFound(new { exito = false, mensaje = $"El usuario con ID #{id} no existe en el sistema." });
        }

        // 2. Si el usuario ya está desbloqueado, responder con mensaje amigable
        if (!usuario.CuentaBloqueada)
        {
            return BadRequest(new
            {
                exito = false,
                mensaje = $"La cuenta del usuario '{usuario.NombreUsuario}' ya se encuentra desbloqueada y lista para iniciar sesión."
            });
        }

        // 3. Desbloquear usuario y restablecer intentos fallidos
        usuario.CuentaBloqueada = false;
        usuario.IntentosFallidosConsecutivos = 0;
        usuario.FechaHoraBloqueo = null;
        usuario.DesbloqueadoPorPropietarioId = administradorId;

        _context.BitacorasAuditoria.Add(new BitacoraAuditoria
        {
            UsuarioId = administradorId,
            RolUsuarioEnEvento = "Propietario / Administrador",
            Modulo = "Seguridad",
            TipoOperacion = "DesbloqueoCuenta",
            EntidadAfectada = "Usuario",
            RegistroAfectadoId = usuario.Id,
            DescripcionOperacion = $"El Propietario desbloqueó la cuenta del usuario '{usuario.NombreUsuario}' tras bloqueo de seguridad."
        });

        await _context.SaveChangesAsync();

        return Ok(new
        {
            exito = true,
            mensaje = $"La cuenta del usuario '{usuario.NombreUsuario}' ha sido desbloqueada exitosamente."
        });
    }

    /// <summary>
    /// HU-14 / RNF-06: Consulta la bitácora inalterable de auditoría para accesos y eventos de seguridad.
    /// </summary>
    [HttpGet("auditoria")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerAuditoria([FromQuery] int limite = 50)
    {
        var registros = await _context.BitacorasAuditoria
            .OrderByDescending(b => b.FechaHoraEvento)
            .Take(Math.Min(limite, 200))
            .Select(b => new
            {
                b.Id,
                b.FechaHoraEvento,
                b.UsuarioId,
                b.RolUsuarioEnEvento,
                b.Modulo,
                b.TipoOperacion,
                b.EntidadAfectada,
                b.RegistroAfectadoId,
                b.DescripcionOperacion
            })
            .ToListAsync();

        return Ok(registros);
    }

    private static string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes);
    }
}
