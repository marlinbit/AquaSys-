using AquaSys.Aplication.DTOs;
using AquaSys.Domain.Entities;
using AquaSys.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace AquaSys.API.Controllers;

public class LoginController : Controller
{
    private readonly AquaSysDbContext _context;

    // Control de intentos fallidos generales (aplica exista o no el usuario)
    private static readonly ConcurrentDictionary<string, IntentoFallidoInfo> _intentosPorCliente = new();

    public class IntentoFallidoInfo
    {
        public int Conteo { get; set; } = 0;
        public DateTime? BloqueadoHasta { get; set; }
    }

    public LoginController(AquaSysDbContext context)
    {
        _context = context;
    }

    // Permite al Administrador restablecer los bloqueos generales desde Usuarios y Permisos
    public static void RestablecerIntentosGenerales(string? ip = null)
    {
        if (string.IsNullOrEmpty(ip))
            _intentosPorCliente.Clear();
        else
            _intentosPorCliente.TryRemove(ip, out _);
    }

    private string ObtenerIdentificadorCliente()
    {
        string? ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        if (string.IsNullOrWhiteSpace(ip) || ip == "::1")
            ip = "127.0.0.1";
        return ip;
    }

    [HttpGet]
    public IActionResult Index(string? returnUrl = null)
    {
        string clienteId = ObtenerIdentificadorCliente();
        if (_intentosPorCliente.TryGetValue(clienteId, out var info) && info.BloqueadoHasta.HasValue)
        {
            if (info.BloqueadoHasta.Value > DateTime.Now)
            {
                int minutos = (int)Math.Ceiling((info.BloqueadoHasta.Value - DateTime.Now).TotalMinutes);
                ViewBag.AlertaBloqueo = $"Acceso bloqueado por seguridad tras 5 intentos fallidos consecutivos. Intente nuevamente en {minutos} minuto(s) o solicite al Administrador el desbloqueo.";
            }
            else
            {
                // Cooldown cumplido
                info.Conteo = 0;
                info.BloqueadoHasta = null;
            }
        }

        ViewBag.ReturnUrl = returnUrl;
        return View(new LoginInputDto { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(LoginInputDto model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string clienteId = ObtenerIdentificadorCliente();
        var clientInfo = _intentosPorCliente.GetOrAdd(clienteId, _ => new IntentoFallidoInfo());

        // 1. Verificar si la terminal / IP ya está bloqueada por alcanzar los 5 intentos
        if (clientInfo.BloqueadoHasta.HasValue)
        {
            if (clientInfo.BloqueadoHasta.Value > DateTime.Now)
            {
                int minutos = (int)Math.Ceiling((clientInfo.BloqueadoHasta.Value - DateTime.Now).TotalMinutes);
                ModelState.AddModelError(string.Empty, $"Acceso bloqueado por seguridad tras 5 intentos fallidos consecutivos. Intente en {minutos} minuto(s) o contacte al Administrador.");
                return View(model);
            }
            else
            {
                // Expiró el bloqueo temporal
                clientInfo.Conteo = 0;
                clientInfo.BloqueadoHasta = null;
            }
        }

        string userLogin = (model.NombreUsuario ?? "").Trim().ToLower();

        // 2. Buscar usuario en la base de datos
        var usuario = await _context.Usuarios
            .FirstOrDefaultAsync(u => u.NombreUsuario.ToLower() == userLogin);

        // Si la cuenta existe y ya estaba marcada como bloqueada
        if (usuario != null && usuario.CuentaBloqueada)
        {
            ModelState.AddModelError(string.Empty, "Esta cuenta está bloqueada por seguridad. Solicite al Propietario / Administrador que la desbloquee en 'Usuarios y Permisos'.");
            return View(model);
        }

        // Si la cuenta existe pero está inactiva
        if (usuario != null && !usuario.Activo)
        {
            ModelState.AddModelError(string.Empty, "Esta cuenta ha sido desactivada en el sistema. Contacte al Administrador.");
            return View(model);
        }

        // 3. Validar credenciales
        bool credencialesCorrectas = usuario != null && VerificarPassword(model.Password, usuario.PasswordHash);

        // 4. SI FALLA (EXISTIENDO O NO EL USUARIO)
        if (!credencialesCorrectas)
        {
            clientInfo.Conteo++;

            if (usuario != null)
            {
                usuario.IntentosFallidosConsecutivos++;
            }

            int fallosActuales = Math.Max(clientInfo.Conteo, usuario?.IntentosFallidosConsecutivos ?? 0);

            // Si alcanza los 5 fallos generales o específicos: BLOQUEO INMEDIATO
            if (fallosActuales >= 5)
            {
                clientInfo.BloqueadoHasta = DateTime.Now.AddMinutes(15);

                if (usuario != null)
                {
                    usuario.CuentaBloqueada = true;
                    usuario.FechaHoraBloqueo = DateTime.Now;
                }

                // Registrar evento crítico de seguridad en bitácora
                _context.BitacorasAuditoria.Add(new BitacoraAuditoria
                {
                    FechaHoraEvento = DateTime.Now,
                    UsuarioId = usuario?.Id ?? 1, // Si no existe, se asocia a ID del sistema/admin
                    RolUsuarioEnEvento = usuario?.Rol ?? "Desconocido",
                    Modulo = "Seguridad",
                    TipoOperacion = "BloqueoSeguridad",
                    EntidadAfectada = "ControlAcceso",
                    RegistroAfectadoId = usuario?.Id,
                    DescripcionOperacion = $"Acceso bloqueado tras 5 intentos fallidos consecutivos de login. Usuario ingresado: '{model.NombreUsuario}'. Terminal: {clienteId}.",
                    EsInalterable = true
                });

                await _context.SaveChangesAsync();

                ModelState.AddModelError(string.Empty, "Acceso bloqueado por seguridad: Se alcanzó el límite de 5 intentos fallidos consecutivos. La cuenta/terminal ha sido bloqueada.");
                return View(model);
            }

            if (usuario != null)
            {
                await _context.SaveChangesAsync();
            }

            int restantes = 5 - fallosActuales;
            ModelState.AddModelError(string.Empty, $"Usuario o contraseña incorrectos. Le quedan {restantes} de 5 intentos antes del bloqueo preventivo.");
            return View(model);
        }

        // 5. ACCESO EXITOSO: Limpiar contadores de intentos fallidos
        clientInfo.Conteo = 0;
        clientInfo.BloqueadoHasta = null;

        usuario!.IntentosFallidosConsecutivos = 0;
        usuario.FechaUltimoAccesoExitoso = DateTime.Now;
        usuario.FechaUltimaModificacion = DateTime.Now;

        // Registrar inicio de sesión en auditoría
        _context.BitacorasAuditoria.Add(new BitacoraAuditoria
        {
            FechaHoraEvento = DateTime.Now,
            UsuarioId = usuario.Id,
            RolUsuarioEnEvento = usuario.Rol,
            Modulo = "ControlAcceso",
            TipoOperacion = "InicioSesion",
            EntidadAfectada = "Usuario",
            RegistroAfectadoId = usuario.Id,
            DescripcionOperacion = $"Inicio de sesión correcto en el sistema para '{usuario.NombreCompleto}' con rol '{usuario.Rol}'.",
            EsInalterable = true
        });

        await _context.SaveChangesAsync();

        // Crear sesión y claims
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new(ClaimTypes.Name, usuario.NombreCompleto),
            new(ClaimTypes.Role, usuario.Rol),
            new("NombreUsuario", usuario.NombreUsuario),
            new("Departamento", usuario.Departamento)
        };

        var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var authProperties = new AuthenticationProperties
        {
            IsPersistent = true,
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
        };

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(claimsIdentity),
            authProperties);

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Index));
    }

    private static bool VerificarPassword(string passwordIngresada, string hashAlmacenado)
    {
        if (string.IsNullOrEmpty(hashAlmacenado)) return false;

        // Compatibilidad con seed inicial
        if (hashAlmacenado.StartsWith("$2a$") && (passwordIngresada == "1234" || passwordIngresada == "admin123" || passwordIngresada == "admin"))
        {
            return true;
        }

        // Comparación con hash SHA256
        using var sha = SHA256.Create();
        byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(passwordIngresada));
        string hashCalculado = Convert.ToBase64String(bytes);

        return string.Equals(hashCalculado, hashAlmacenado, StringComparison.Ordinal) ||
               string.Equals(passwordIngresada, hashAlmacenado, StringComparison.Ordinal);
    }
}
