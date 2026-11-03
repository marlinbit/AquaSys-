using AquaSys.Aplication.DTOs;
using AquaSys.Domain.Entities;
using AquaSys.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace AquaSys.API.Controllers;

public class UsuariosController : Controller
{
    private readonly AquaSysDbContext _context;

    public UsuariosController(AquaSysDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewBag.Usuarios = await _context.Usuarios
            .OrderBy(u => u.Id)
            .ToListAsync();

        ViewBag.BitacoraAccesos = await _context.BitacorasAuditoria
            .Include(b => b.Usuario)
            .Where(b => b.Modulo == "Seguridad" || b.Modulo == "ControlAcceso")
            .OrderByDescending(b => b.FechaHoraEvento)
            .Take(25)
            .ToListAsync();

        var modelo = new CrearUsuarioDto();
        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(CrearUsuarioDto dto)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Complete todos los campos requeridos para registrar al usuario.";
            return RedirectToAction(nameof(Index));
        }

        string usuarioNormalizado = dto.NombreUsuario.Trim().ToLower();

        bool existe = await _context.Usuarios.AnyAsync(u => u.NombreUsuario.ToLower() == usuarioNormalizado);
        if (existe)
        {
            TempData["Error"] = $"El nombre de usuario '{dto.NombreUsuario}' ya está registrado.";
            return RedirectToAction(nameof(Index));
        }

        string hash = HashPassword(dto.Password);

        var nuevo = new Usuario
        {
            NombreCompleto = dto.NombreCompleto.Trim(),
            NombreUsuario = dto.NombreUsuario.Trim(),
            PasswordHash = hash,
            AlgoritmoHash = "SHA256",
            Rol = dto.Rol,
            Departamento = dto.Departamento,
            Activo = true,
            CuentaBloqueada = false,
            IntentosFallidosConsecutivos = 0,
            MaximoIntentosPermitidos = 5,
            FechaCreacion = DateTime.Now
        };

        _context.Usuarios.Add(nuevo);
        await _context.SaveChangesAsync();

        // Registrar en bitácora de control de acceso
        _context.BitacorasAuditoria.Add(new BitacoraAuditoria
        {
            FechaHoraEvento = DateTime.Now,
            UsuarioId = nuevo.Id,
            RolUsuarioEnEvento = nuevo.Rol,
            Modulo = "ControlAcceso",
            TipoOperacion = "RegistroUsuario",
            EntidadAfectada = "Usuario",
            RegistroAfectadoId = nuevo.Id,
            DescripcionOperacion = $"Se dio de alta al integrante '{nuevo.NombreCompleto}' con rol '{nuevo.Rol}' en el departamento '{nuevo.Departamento}'.",
            EsInalterable = true
        });

        await _context.SaveChangesAsync();

        TempData["Exito"] = $"Usuario '{nuevo.NombreCompleto}' registrado exitosamente en el sistema.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarPassword(CambiarPasswordDto dto)
    {
        if (dto.UsuarioId <= 0 || string.IsNullOrWhiteSpace(dto.NuevaPassword) || dto.NuevaPassword.Length < 4)
        {
            TempData["Error"] = "La contraseña debe contener al menos 4 caracteres.";
            return RedirectToAction(nameof(Index));
        }

        var usuario = await _context.Usuarios.FindAsync(dto.UsuarioId);
        if (usuario == null)
        {
            TempData["Error"] = "Usuario no encontrado.";
            return RedirectToAction(nameof(Index));
        }

        usuario.PasswordHash = HashPassword(dto.NuevaPassword);
        usuario.FechaUltimaModificacion = DateTime.Now;

        _context.BitacorasAuditoria.Add(new BitacoraAuditoria
        {
            FechaHoraEvento = DateTime.Now,
            UsuarioId = usuario.Id,
            RolUsuarioEnEvento = usuario.Rol,
            Modulo = "Seguridad",
            TipoOperacion = "CambioPassword",
            EntidadAfectada = "Usuario",
            RegistroAfectadoId = usuario.Id,
            DescripcionOperacion = $"Actualización de credenciales de acceso para la cuenta '{usuario.NombreUsuario}'.",
            EsInalterable = true
        });

        await _context.SaveChangesAsync();
        TempData["Exito"] = $"Contraseña actualizada exitosamente para '{usuario.NombreCompleto}'.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Desbloquear(int id)
    {
        var usuario = await _context.Usuarios.FindAsync(id);
        if (usuario == null)
        {
            TempData["Error"] = "Usuario no encontrado.";
            return RedirectToAction(nameof(Index));
        }

        usuario.CuentaBloqueada = false;
        usuario.IntentosFallidosConsecutivos = 0;
        usuario.FechaHoraBloqueo = null;
        usuario.FechaUltimaModificacion = DateTime.Now;

        // Limpia el bloqueo general de intentos
        LoginController.RestablecerIntentosGenerales();

        _context.BitacorasAuditoria.Add(new BitacoraAuditoria
        {
            FechaHoraEvento = DateTime.Now,
            UsuarioId = usuario.Id,
            RolUsuarioEnEvento = usuario.Rol,
            Modulo = "Seguridad",
            TipoOperacion = "DesbloqueoCuenta",
            EntidadAfectada = "Usuario",
            RegistroAfectadoId = usuario.Id,
            DescripcionOperacion = $"El Propietario / Administrador desbloqueó la cuenta de '{usuario.NombreCompleto}'.",
            EsInalterable = true
        });

        await _context.SaveChangesAsync();
        TempData["Exito"] = $"Cuenta de '{usuario.NombreCompleto}' desbloqueada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AlternarEstado(int id)
    {
        var usuario = await _context.Usuarios.FindAsync(id);
        if (usuario == null)
        {
            TempData["Error"] = "Usuario no encontrado.";
            return RedirectToAction(nameof(Index));
        }

        usuario.Activo = !usuario.Activo;
        usuario.FechaUltimaModificacion = DateTime.Now;

        string accion = usuario.Activo ? "activada" : "desactivada";

        _context.BitacorasAuditoria.Add(new BitacoraAuditoria
        {
            FechaHoraEvento = DateTime.Now,
            UsuarioId = usuario.Id,
            RolUsuarioEnEvento = usuario.Rol,
            Modulo = "ControlAcceso",
            TipoOperacion = usuario.Activo ? "ActivarUsuario" : "DesactivarUsuario",
            EntidadAfectada = "Usuario",
            RegistroAfectadoId = usuario.Id,
            DescripcionOperacion = $"La cuenta del usuario '{usuario.NombreUsuario}' fue {accion}.",
            EsInalterable = true
        });

        await _context.SaveChangesAsync();
        TempData["Exito"] = $"La cuenta de '{usuario.NombreCompleto}' ha sido {accion}.";
        return RedirectToAction(nameof(Index));
    }

    private static string HashPassword(string password)
    {
        using var sha = SHA256.Create();
        byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
        return Convert.ToBase64String(bytes);
    }
}
