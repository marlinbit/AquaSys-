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
    /// HU-14: Registra una nueva cuenta de usuario con rol asignado.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CrearUsuario([FromBody] CrearUsuarioDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        string usuarioNormalizado = dto.NombreUsuario.Trim().ToLower();
        bool existe = await _context.Usuarios.AnyAsync(u => u.NombreUsuario.ToLower() == usuarioNormalizado);
        if (existe)
        {
            return BadRequest(new { exito = false, mensaje = $"El nombre de usuario '{dto.NombreUsuario}' ya está registrado." });
        }

        string hash = HashPassword(dto.Password);
        var nuevoUsuario = new Usuario
        {
            NombreCompleto = dto.NombreCompleto.Trim(),
            NombreUsuario = dto.NombreUsuario.Trim(),
            Rol = dto.Rol.Trim(),
            Departamento = dto.Departamento.Trim(),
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
    /// HU-14 / RNF-03: Desbloquea la cuenta de un usuario y restablece el contador de intentos fallidos.
    /// </summary>
    [HttpPost("{id:int}/desbloquear")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DesbloquearUsuario(int id, [FromQuery] int administradorId = 1)
    {
        var usuario = await _context.Usuarios.FindAsync(id);
        if (usuario == null)
        {
            return NotFound(new { exito = false, mensaje = $"Usuario con ID {id} no encontrado." });
        }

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
            DescripcionOperacion = $"El administrador desbloqueó la cuenta del usuario '{usuario.NombreUsuario}'."
        });

        await _context.SaveChangesAsync();

        return Ok(new { exito = true, mensaje = $"Cuenta del usuario '{usuario.NombreUsuario}' desbloqueada correctamente." });
    }

    /// <summary>
    /// HU-14 / RNF-06: Consulta la bitácora inalterable de auditoría para accesos y eventos de seguridad.
    /// </summary>
    [HttpGet("auditoria")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerBitacoraAuditoria([FromQuery] int limite = 50)
    {
        var logs = await _context.BitacorasAuditoria
            .Include(b => b.Usuario)
            .OrderByDescending(b => b.FechaHoraEvento)
            .Take(limite)
            .Select(b => new
            {
                b.Id,
                b.FechaHoraEvento,
                b.Modulo,
                b.TipoOperacion,
                b.EntidadAfectada,
                b.RegistroAfectadoId,
                b.DescripcionOperacion,
                b.EsInalterable,
                Usuario = b.Usuario != null ? b.Usuario.NombreUsuario : "Sistema"
            })
            .ToListAsync();

        return Ok(logs);
    }

    private static string HashPassword(string password)
    {
        using var sha = SHA256.Create();
        var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
        return Convert.ToBase64String(bytes);
    }
}
