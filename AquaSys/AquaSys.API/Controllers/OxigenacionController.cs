using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace AquaSys.API.Controllers;

public class OxigenacionController : Controller
{
    private const int UsuarioActivoId = 2; // Encargado de Crianza (temporal hasta HU-14)

    private readonly IOxigenacionAppService _oxigenacionService;

    public OxigenacionController(IOxigenacionAppService oxigenacionService)
    {
        _oxigenacionService = oxigenacionService;
    }

    // Bitácora de oxigenación e historial (HU-05)
    [HttpGet]
    public async Task<IActionResult> Index(FiltroHistorialOxigenacionDto filtro)
    {
        ViewBag.Estanques = await _oxigenacionService.ObtenerResumenEstanquesAsync();
        ViewBag.Filtro = filtro;

        var historial = await _oxigenacionService.ObtenerHistorialAsync(filtro);
        return View(historial);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Registrar(RegistrarChequeoOxigenacionDto dto)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Seleccione el estanque, el equipo y el estado del chequeo.";
            return RedirectToAction(nameof(Index));
        }

        dto.UsuarioId = UsuarioActivoId;
        var resultado = await _oxigenacionService.RegistrarChequeoAsync(dto);

        if (resultado.Exito)
            TempData["Exito"] = resultado.Mensaje;
        else
            TempData["Error"] = resultado.Mensaje;

        return RedirectToAction(nameof(Index));
    }
}