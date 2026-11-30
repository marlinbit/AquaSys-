using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;
using AquaSys.Aplication.Contracts.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AquaSys.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class SistemaRespaldosController : ControllerBase
{
    private const int UsuarioPropietarioPorDefecto = 1; // Don Ramón Santana (Propietario)
    private readonly IRespaldoSincronizacionService _servicio;

    public SistemaRespaldosController(IRespaldoSincronizacionService servicio)
    {
        _servicio = servicio;
    }

    /// <summary>
    /// HU-15 / Escenario 1: Consulta el estado de operación local sin conexión (Offline-First / RNF-02),
    /// conectividad externa y total de registros pendientes de sincronización en Neyba.
    /// </summary>
    [HttpGet("estado-operativo")]
    [ProducesResponseType(typeof(Resultado<EstadoOperacionLocalDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerEstadoOperativo()
    {
        var resultado = await _servicio.ObtenerEstadoOperativoAsync();
        return Ok(resultado);
    }

    /// <summary>
    /// HU-15 / Escenario 2: Genera una copia de respaldo íntegra y comprimida (.zip) hacia disco local o memoria USB.
    /// Calcula el hash criptográfico SHA-256 y registra la auditoría (Restringido al Propietario / Administrador).
    /// </summary>
    [HttpPost("respaldos/generar")]
    [ProducesResponseType(typeof(Resultado<RespaldoResumenDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GenerarRespaldo([FromBody] GenerarRespaldoRequestDto dto)
    {
        if (!ModelState.IsValid)
        {
            var errores = ObtenerErroresValidacion();
            return BadRequest(Resultado<RespaldoResumenDto>.Falla("Datos de solicitud de respaldo no válidos.", errores));
        }

        if (dto.UsuarioId <= 0)
        {
            dto.UsuarioId = UsuarioPropietarioPorDefecto;
        }

        var resultado = await _servicio.GenerarRespaldoAsync(dto);

        if (resultado.Exito)
        {
            return StatusCode(StatusCodes.Status201Created, resultado);
        }

        if (resultado.Mensaje.Contains("Acceso denegado", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCode(StatusCodes.Status403Forbidden, resultado);
        }

        return BadRequest(resultado);
    }

    /// <summary>
    /// HU-15 / Escenario 2: Consulta el historial de respaldos comprimidos generados con su hash SHA-256 y tamaño.
    /// </summary>
    [HttpGet("respaldos/historial")]
    [ProducesResponseType(typeof(Resultado<List<RespaldoResumenDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerHistorialRespaldos()
    {
        var resultado = await _servicio.ObtenerHistorialRespaldosAsync();
        return Ok(resultado);
    }

    /// <summary>
    /// HU-15 / Escenario 2: Descarga directamente el archivo comprimido .zip del respaldo hacia la memoria USB o disco del usuario.
    /// </summary>
    [HttpGet("respaldos/descargar/{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DescargarRespaldo(int id)
    {
        var (exito, rutaArchivo, nombreArchivo, mensaje) = await _servicio.ObtenerArchivoParaDescargaAsync(id);

        if (!exito || string.IsNullOrWhiteSpace(rutaArchivo) || !System.IO.File.Exists(rutaArchivo))
        {
            return NotFound(Resultado.Falla(mensaje));
        }

        var stream = new FileStream(rutaArchivo, FileMode.Open, FileAccess.Read, FileShare.Read);
        return File(stream, "application/zip", nombreArchivo ?? "AquaSys_Respaldo.zip");
    }

    /// <summary>
    /// HU-15 / Escenario 3: Ejecuta la sincronización periódica incremental de transacciones locales pendientes.
    /// Garantiza idempotencia por Guid evitando transacciones duplicadas ante caídas de red.
    /// </summary>
    [HttpPost("sincronizar")]
    [ProducesResponseType(typeof(Resultado<ResultadoSincronizacionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Sincronizar([FromQuery] int usuarioId = UsuarioPropietarioPorDefecto)
    {
        var resultado = await _servicio.SincronizarAsync(usuarioId);

        if (resultado.Mensaje.Contains("Acceso denegado", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCode(StatusCodes.Status403Forbidden, resultado);
        }

        return Ok(resultado);
    }

    private List<string> ObtenerErroresValidacion()
    {
        return ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => e.ErrorMessage)
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct()
            .ToList();
    }
}

