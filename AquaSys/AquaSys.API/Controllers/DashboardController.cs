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
public class DashboardController : ControllerBase
{
    private readonly IEstanqueAppService _estanqueService;
    private readonly IOxigenacionAppService _oxigenacionService;
    private readonly IAlmacenAppService _almacenService;

    public DashboardController(
        IEstanqueAppService estanqueService,
        IOxigenacionAppService oxigenacionService,
        IAlmacenAppService almacenService)
    {
        _estanqueService = estanqueService;
        _oxigenacionService = oxigenacionService;
        _almacenService = almacenService;
    }

    /// <summary>
    /// HU-26: Obtiene el resumen de KPIs operativos de Finca Santana (estanques, stock en quintales/libras y oxigenación).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(DashboardResumenDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerResumen()
    {
        var model = new DashboardResumenDto();

        try
        {
            var estanques = await _estanqueService.ObtenerEstanquesAsync();
            if (estanques != null && estanques.Any())
            {
                model.EstanquesTotales = estanques.Count;
                model.EstanquesDisponibles = estanques.Count(e => e.Estado == "Disponible");
                model.EstanquesEnCria = estanques.Count(e => e.Estado == "En cría");
                model.EstanquesEnMantenimiento = estanques.Count(e => e.Estado == "Mantenimiento");
            }

            var insumos = await _almacenService.ObtenerEstadoAlmacenAsync();
            if (insumos != null && insumos.Any())
            {
                var alimentos = insumos.Where(i => i.Categoria == "Alimento Balanceado").ToList();
                model.AlimentoTotalQuintales = alimentos.Sum(a => a.StockActualQuintales);
                model.AlimentoTotalLibras = alimentos.Sum(a => a.StockActualLibras);
                model.AlertaAlimentoCritico = alimentos.Any(a => a.AlertaStockCriticoActiva);

                var sanitario = insumos.FirstOrDefault(i => i.Categoria.Contains("Sanitario") || i.NombreProducto.Contains("Desparasitante"));
                if (sanitario != null)
                {
                    model.InsumoSanitarioLibras = sanitario.StockActualLibras;
                }
            }

            var oxigenacion = await _oxigenacionService.ObtenerResumenEstanquesAsync();
            if (oxigenacion != null && oxigenacion.Any())
            {
                bool hayAlerta = oxigenacion.Any(o => o.AlertaActiva);
                model.AlertaOxigenacion = hayAlerta;
                model.EstadoOxigenacion = hayAlerta ? "Alerta" : "Óptimo";
                model.DetalleOxigenacion = hayAlerta ? "Requiere revisión de blower" : "Flujo continuo";
            }
        }
        catch
        {
            // Valores por defecto seguros si la base de datos está vacía
        }

        return Ok(model);
    }
}

