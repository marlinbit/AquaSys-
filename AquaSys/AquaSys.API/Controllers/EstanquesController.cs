using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Contracts.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AquaSys.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class EstanquesController : ControllerBase
{
    private const int UsuarioActivoPorDefecto = 2; // Encargado de Crianza
    private readonly IEstanqueAppService _estanqueService;

    public EstanquesController(IEstanqueAppService estanqueService)
    {
        _estanqueService = estanqueService;
    }

    /// <summary>
    /// HU-01: Obtiene la lista y estado operativo de los 5 estanques de geomembrana.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<EstanqueResumenDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerEstanques()
    {
        var estanques = await _estanqueService.ObtenerEstanquesAsync();
        return Ok(estanques);
    }

    /// <summary>
    /// HU-01: Obtiene el detalle de un estanque específico por su identificador.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(EstanqueResumenDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPorId(int id)
    {
        var estanques = await _estanqueService.ObtenerEstanquesAsync();
        var estanque = estanques.Find(e => e.Id == id);
        if (estanque == null)
        {
            return NotFound(new { exito = false, mensaje = $"El estanque #{id} no existe en el sistema." });
        }

        return Ok(estanque);
    }

    /// <summary>
    /// HU-01: Cambia el estado operativo de un estanque (Disponible, En cría, Mantenimiento).
    /// </summary>
    [HttpPost("cambiar-estado")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CambiarEstado([FromBody] CambiarEstadoEstanqueDto dto)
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
                0 => "Los datos enviados para el cambio de estado del estanque no son válidos.",
                1 => errores[0],
                _ => $"Se encontraron {errores.Count} errores al cambiar el estado del estanque: {string.Join(" | ", errores)}"
            };

            return BadRequest(new { exito = false, mensaje, errores });
        }

        if (dto.UsuarioId <= 0)
        {
            dto.UsuarioId = UsuarioActivoPorDefecto;
        }

        var resultado = await _estanqueService.CambiarEstadoAsync(dto);

        if (resultado.Exito)
        {
            return Ok(new { exito = true, mensaje = resultado.Mensaje });
        }

        return BadRequest(new { exito = false, mensaje = resultado.Mensaje });
    }
}
