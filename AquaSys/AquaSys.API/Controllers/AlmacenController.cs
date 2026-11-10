using System.Collections.Generic;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AquaSys.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AlmacenController : ControllerBase
{
    private const int UsuarioPropietarioPorDefecto = 1;
    private readonly IAlmacenAppService _almacenService;

    public AlmacenController(IAlmacenAppService almacenService)
    {
        _almacenService = almacenService;
    }

    /// <summary>
    /// HU-09: Obtiene el inventario actual de alimento balanceado (en quintales y libras) e insumos sanitarios con alertas de stock crítico.
    /// </summary>
    [HttpGet("stock")]
    [ProducesResponseType(typeof(List<InsumoResumenStockDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerStock()
    {
        var stock = await _almacenService.ObtenerEstadoAlmacenAsync();
        return Ok(stock);
    }

    /// <summary>
    /// HU-09: Consulta el historial de compras y entradas al almacén.
    /// </summary>
    [HttpGet("entradas")]
    [ProducesResponseType(typeof(List<EntradaAlmacenListadoDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerHistorialEntradas()
    {
        var entradas = await _almacenService.ObtenerHistorialEntradasAsync();
        return Ok(entradas);
    }

    /// <summary>
    /// HU-09: Registra una nueva compra o entrada de alimento por quintales o insumo sanitario en libras.
    /// </summary>
    [HttpPost("entradas")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RegistrarEntrada([FromBody] CrearEntradaAlmacenDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        if (dto.UsuarioPropietarioId <= 0)
        {
            dto.UsuarioPropietarioId = UsuarioPropietarioPorDefecto;
        }

        var resultado = await _almacenService.RegistrarCompraInsumoAsync(dto);

        if (resultado.Exito)
        {
            return StatusCode(StatusCodes.Status201Created, new
            {
                exito = true,
                mensaje = resultado.Mensaje,
                entradaId = resultado.EntradaId
            });
        }

        return BadRequest(new { exito = false, mensaje = resultado.Mensaje });
    }

    /// <summary>
    /// HU-09: Modifica una entrada de almacén existente recalculando existencias y costos.
    /// </summary>
    [HttpPut("entradas/{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ModificarEntrada(int id, [FromBody] EditarEntradaAlmacenDto dto)
    {
        if (id <= 0 || dto.Id != id)
        {
            return BadRequest(new { exito = false, mensaje = "El identificador de la ruta no coincide con el cuerpo de la solicitud." });
        }

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        if (dto.UsuarioPropietarioId <= 0)
        {
            dto.UsuarioPropietarioId = UsuarioPropietarioPorDefecto;
        }

        var resultado = await _almacenService.ModificarEntradaAlmacenAsync(dto);

        if (resultado.Exito)
        {
            return Ok(new { exito = true, mensaje = resultado.Mensaje });
        }

        return BadRequest(new { exito = false, mensaje = resultado.Mensaje });
    }

    /// <summary>
    /// HU-09: Elimina / anula una entrada de almacén y revierte el stock del insumo.
    /// </summary>
    [HttpDelete("entradas/{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> EliminarEntrada(int id, [FromQuery] int usuarioId = UsuarioPropietarioPorDefecto)
    {
        if (id <= 0)
        {
            return BadRequest(new { exito = false, mensaje = "El identificador de la entrada no es válido." });
        }

        var resultado = await _almacenService.EliminarEntradaAlmacenAsync(id, usuarioId);

        if (resultado.Exito)
        {
            return Ok(new { exito = true, mensaje = resultado.Mensaje });
        }

        return BadRequest(new { exito = false, mensaje = resultado.Mensaje });
    }
}

