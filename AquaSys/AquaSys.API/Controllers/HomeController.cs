using AquaSys.API.Models;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace AquaSys.API.Controllers;

public class HomeController : Controller
{
    private readonly IEstanqueAppService _estanqueService;
    private readonly IOxigenacionAppService _oxigenacionService;
    private readonly IAlmacenAppService _almacenService;

    public HomeController(
        IEstanqueAppService estanqueService,
        IOxigenacionAppService oxigenacionService,
        IAlmacenAppService almacenService)
    {
        _estanqueService = estanqueService;
        _oxigenacionService = oxigenacionService;
        _almacenService = almacenService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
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
            ViewBag.EstadoStock = insumos;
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
            // Fallback elegante a valores seguros
        }

        ViewData["Title"] = "Panel Principal - Finca Santana";
        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
