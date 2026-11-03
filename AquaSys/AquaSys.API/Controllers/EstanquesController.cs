using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace AquaSys.API.Controllers;

public class EstanquesController : Controller
{
    private const int UsuarioActivoId = 2; // Encargado de Crianza (temporal hasta HU-14)

    private readonly IEstanqueAppService _estanqueService;

    public EstanquesController(IEstanqueAppService estanqueService)
    {
        _estanqueService = estanqueService;
    }

    // Panel de estanques (HU-01)
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var estanques = await _estanqueService.ObtenerEstanquesAsync();
        return View(estanques);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(CambiarEstadoEstanqueDto dto)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Los datos enviados no son válidos.";
            return RedirectToAction(nameof(Index));
        }

        dto.UsuarioId = UsuarioActivoId;
        var resultado = await _estanqueService.CambiarEstadoAsync(dto);

        if (resultado.Exito)
            TempData["Exito"] = resultado.Mensaje;
        else
            TempData["Error"] = resultado.Mensaje;

        return RedirectToAction(nameof(Index));
    }
}