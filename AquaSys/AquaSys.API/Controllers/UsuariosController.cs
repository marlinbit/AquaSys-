using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Utilities;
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
    /// HU-14: Ficha técnica y catálogo oficial de roles y departamentos permitidos (sin tildes) para registrar usuarios.
    /// </summary>
    [HttpGet("catalogo")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult ObtenerCatalogoRolesYDepartamentos()
    {
        return Ok(new
        {
            nota = "Los campos 'rol' y 'departamento' pertenecen a una lista cerrada oficial y deben escribirse sin tildes (no distingue mayúsculas ni minúsculas).",
            algoritmoSeguridad = SeguridadUsuarios.AlgoritmoHashActual,
            rolesPermitidos = new[]
            {
                new
                {
                    valor = "Administrador",
                    departamentoRecomendado = "Gestion Administrativa",
                    permisos = "Acceso total: gestión de usuarios, desbloqueo de cuentas, almacén, umbrales, siembras, alimentación, sanidad, muestreos, cosechas, ventas, rentabilidad (FCA) y respaldos."
                },
                new
                {
                    valor = "Encargado de Crianza",
                    departamentoRecomendado = "Produccion y Crianza",
                    permisos = "Operación de estanques, oxigenación, siembras, dosificación, alimentación, aplicaciones sanitarias, muestreos biométricos y cosechas."
                },
                new
                {
                    valor = "Encargado de Ventas",
                    departamentoRecomendado = "Ventas y Despacho",
                    permisos = "Cotización y registro de ventas, emisión/reimpresión de comprobantes y cierre diario de caja."
                }
            },
            departamentosPermitidos = SeguridadUsuarios.DepartamentosPermitidos,
            reglasRegistro = new[]
            {
                "nombreCompleto: obligatorio, entre 3 y 120 caracteres.",
                "nombreUsuario: obligatorio, único, entre 3 y 50 caracteres.",
                "password: obligatorio, mínimo 4 caracteres (se almacena con hash PBKDF2-SHA256 con sal).",
                "rol: obligatorio, debe coincidir con uno de los valores de 'rolesPermitidos' (sin tildes).",
                "departamento: obligatorio, debe coincidir con uno de los valores de 'departamentosPermitidos' (sin tildes)."
            }
        });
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

        if (!SeguridadUsuarios.TryNormalizarRol(dto.Rol, out string rolValido))
        {
            return BadRequest(new
            {
                exito = false,
                mensaje = $"El rol '{dto.Rol?.Trim()}' no es válido. Debe elegir uno del catálogo oficial (sin tildes): {string.Join(", ", SeguridadUsuarios.RolesPermitidos)}. Consulte GET /api/Usuarios/catalogo.",
                rolesPermitidos = SeguridadUsuarios.RolesPermitidos
            });
        }

        if (!SeguridadUsuarios.TryNormalizarDepartamento(dto.Departamento, out string departamentoValido))
        {
            return BadRequest(new
            {
                exito = false,
                mensaje = $"El departamento '{dto.Departamento?.Trim()}' no es válido. Debe elegir uno del catálogo oficial (sin tildes): {string.Join(", ", SeguridadUsuarios.DepartamentosPermitidos)}. Consulte GET /api/Usuarios/catalogo.",
                departamentosPermitidos = SeguridadUsuarios.DepartamentosPermitidos
            });
        }

        if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 4)
        {
            return BadRequest(new { exito = false, mensaje = "La contraseña debe tener al menos 4 caracteres." });
        }

        string hash = SeguridadUsuarios.HashearPassword(dto.Password);
        var nuevoUsuario = new Usuario
        {
            NombreCompleto = dto.NombreCompleto!.Trim(),
            NombreUsuario = dto.NombreUsuario!.Trim(),
            Rol = rolValido,
            Departamento = departamentoValido,
            PasswordHash = hash,
            AlgoritmoHash = SeguridadUsuarios.AlgoritmoHashActual,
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
    /// HU-14: Edita los datos de un usuario existente (nombre, usuario, rol, departamento, contraseña o estado activo).
    /// Solo un Administrador activo tiene autorización. Los campos enviados en null conservan su valor actual.
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ActualizarUsuario(
        int id,
        [FromBody] ActualizarUsuarioDto dto,
        [FromQuery] int administradorId = 1)
    {
        if (administradorId <= 0)
        {
            return BadRequest(new { exito = false, mensaje = "El identificador del administrador solicitante no es válido." });
        }

        var administrador = await _context.Usuarios.FindAsync(administradorId);
        if (administrador == null || !administrador.Activo || !SeguridadUsuarios.EsRolAdministrador(administrador.Rol))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                exito = false,
                mensaje = "Acceso denegado: Solo un usuario activo con rol de Administrador / Propietario tiene autorización para editar usuarios."
            });
        }

        if (administrador.CuentaBloqueada)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                exito = false,
                mensaje = $"Acceso denegado: La cuenta del administrador '{administrador.NombreUsuario}' se encuentra bloqueada."
            });
        }

        if (id <= 0)
        {
            return BadRequest(new { exito = false, mensaje = "El identificador del usuario a editar no es válido." });
        }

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
                0 => "Los datos enviados para actualizar el usuario no son válidos.",
                1 => errores[0],
                _ => $"Se encontraron {errores.Count} errores al actualizar el usuario: {string.Join(" | ", errores)}"
            };

            return BadRequest(new { exito = false, mensaje, errores });
        }

        bool sinCambiosEnviados = dto.NombreCompleto is null &&
                                  dto.NombreUsuario is null &&
                                  dto.Rol is null &&
                                  dto.Departamento is null &&
                                  dto.NuevaPassword is null &&
                                  dto.Activo is null;

        if (sinCambiosEnviados)
        {
            return BadRequest(new { exito = false, mensaje = "Debe enviar al menos un campo para actualizar el usuario." });
        }

        var usuario = await _context.Usuarios.FindAsync(id);
        if (usuario == null)
        {
            return NotFound(new { exito = false, mensaje = $"El usuario con ID #{id} no existe en el sistema." });
        }

        var camposActualizados = new List<string>();

        if (dto.NombreCompleto is not null)
        {
            string nombreLimpio = dto.NombreCompleto.Trim();
            if (nombreLimpio.Length < 3)
            {
                return BadRequest(new { exito = false, mensaje = "El nombre completo debe tener al menos 3 caracteres." });
            }

            usuario.NombreCompleto = nombreLimpio;
            camposActualizados.Add("NombreCompleto");
        }

        if (dto.NombreUsuario is not null)
        {
            string usuarioLimpio = dto.NombreUsuario.Trim();
            string usuarioNormalizado = usuarioLimpio.ToLower();
            if (usuarioNormalizado.Length < 3)
            {
                return BadRequest(new { exito = false, mensaje = "El nombre de usuario debe tener al menos 3 caracteres." });
            }

            bool duplicado = await _context.Usuarios
                .AnyAsync(u => u.Id != id && u.NombreUsuario.ToLower() == usuarioNormalizado);
            if (duplicado)
            {
                return BadRequest(new { exito = false, mensaje = $"El nombre de usuario '{usuarioLimpio}' ya está registrado por otra cuenta." });
            }

            usuario.NombreUsuario = usuarioLimpio;
            camposActualizados.Add("NombreUsuario");
        }

        if (dto.Rol is not null)
        {
            if (!SeguridadUsuarios.TryNormalizarRol(dto.Rol, out string rolValido))
            {
                return BadRequest(new
                {
                    exito = false,
                    mensaje = $"El rol '{dto.Rol.Trim()}' no es válido. Debe elegir uno del catálogo oficial (sin tildes): {string.Join(", ", SeguridadUsuarios.RolesPermitidos)}. Consulte GET /api/Usuarios/catalogo.",
                    rolesPermitidos = SeguridadUsuarios.RolesPermitidos
                });
            }

            usuario.Rol = rolValido;
            camposActualizados.Add("Rol");
        }

        if (dto.Departamento is not null)
        {
            if (!SeguridadUsuarios.TryNormalizarDepartamento(dto.Departamento, out string departamentoValido))
            {
                return BadRequest(new
                {
                    exito = false,
                    mensaje = $"El departamento '{dto.Departamento.Trim()}' no es válido. Debe elegir uno del catálogo oficial (sin tildes): {string.Join(", ", SeguridadUsuarios.DepartamentosPermitidos)}. Consulte GET /api/Usuarios/catalogo.",
                    departamentosPermitidos = SeguridadUsuarios.DepartamentosPermitidos
                });
            }

            usuario.Departamento = departamentoValido;
            camposActualizados.Add("Departamento");
        }

        if (dto.NuevaPassword is not null)
        {
            if (string.IsNullOrWhiteSpace(dto.NuevaPassword) || dto.NuevaPassword.Length < 4)
            {
                return BadRequest(new { exito = false, mensaje = "La nueva contraseña debe tener al menos 4 caracteres." });
            }

            usuario.PasswordHash = SeguridadUsuarios.HashearPassword(dto.NuevaPassword);
            usuario.AlgoritmoHash = SeguridadUsuarios.AlgoritmoHashActual;
            camposActualizados.Add("Password");
        }

        if (dto.Activo.HasValue)
        {
            if (usuario.Id == administrador.Id && !dto.Activo.Value)
            {
                return BadRequest(new { exito = false, mensaje = "Un administrador no puede desactivar su propia cuenta." });
            }

            usuario.Activo = dto.Activo.Value;
            camposActualizados.Add("Activo");
        }

        _context.BitacorasAuditoria.Add(new BitacoraAuditoria
        {
            UsuarioId = administrador.Id,
            RolUsuarioEnEvento = administrador.Rol,
            Modulo = "Seguridad",
            TipoOperacion = "EditarUsuario",
            EntidadAfectada = "Usuario",
            RegistroAfectadoId = usuario.Id,
            DescripcionOperacion = $"El administrador '{administrador.NombreUsuario}' actualizó al usuario '{usuario.NombreUsuario}' (campos: {string.Join(", ", camposActualizados)})."
        });

        await _context.SaveChangesAsync();

        return Ok(new
        {
            exito = true,
            mensaje = $"Usuario '{usuario.NombreUsuario}' actualizado exitosamente.",
            camposActualizados,
            usuario = new
            {
                usuario.Id,
                usuario.NombreCompleto,
                usuario.NombreUsuario,
                usuario.Rol,
                usuario.Departamento,
                usuario.Activo
            }
        });
    }

    /// <summary>
    /// HU-14 / RNF-03: Desbloquea la cuenta de un usuario. Solo un usuario activo con rol de Administrador / Propietario tiene autorización.
    /// Valida además si el usuario ya se encuentra desbloqueado.
    /// </summary>
    [HttpPost("{id:int}/desbloquear")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DesbloquearUsuario(int id, [FromQuery] int administradorId = 1)
    {
        // 1. Validar que el solicitante exista, esté activo, no esté bloqueado y tenga rol de Administrador / Propietario
        if (administradorId <= 0)
        {
            return BadRequest(new { exito = false, mensaje = "El identificador del administrador solicitante no es válido." });
        }

        var administrador = await _context.Usuarios.FindAsync(administradorId);
        if (administrador == null || !administrador.Activo || !SeguridadUsuarios.EsRolAdministrador(administrador.Rol))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                exito = false,
                mensaje = "Acceso denegado: Solo un usuario activo con rol de Administrador / Propietario tiene autorización para desbloquear cuentas."
            });
        }

        if (administrador.CuentaBloqueada)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                exito = false,
                mensaje = $"Acceso denegado: La cuenta del administrador '{administrador.NombreUsuario}' se encuentra bloqueada."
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
        usuario.DesbloqueadoPorPropietarioId = administrador.Id;

        _context.BitacorasAuditoria.Add(new BitacoraAuditoria
        {
            UsuarioId = administrador.Id,
            RolUsuarioEnEvento = administrador.Rol,
            Modulo = "Seguridad",
            TipoOperacion = "DesbloqueoCuenta",
            EntidadAfectada = "Usuario",
            RegistroAfectadoId = usuario.Id,
            DescripcionOperacion = $"El administrador '{administrador.NombreUsuario}' ({administrador.Rol}) desbloqueó la cuenta del usuario '{usuario.NombreUsuario}' tras bloqueo de seguridad."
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
}
