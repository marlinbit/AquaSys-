using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AquaSys.API.Controllers;

public class AlmacenController : Controller
{
    private readonly IAlmacenAppService _almacenService;

    public AlmacenController(IAlmacenAppService almacenService)
    {
        _almacenService = almacenService;
    }

    // Pantalla principal de Almacén y Compras (HU-09)
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewBag.EstadoStock = await _almacenService.ObtenerEstadoAlmacenAsync();
        ViewBag.HistorialEntradas = await _almacenService.ObtenerHistorialEntradasAsync();

        var modelo = new CrearEntradaAlmacenDto
        {
            FechaEntrada = DateTime.Now,
            TipoEntrada = string.Empty,
            InsumoId = null,
            CantidadQuintales = null,
            CostoUnitario = null,
            UsuarioPropietarioId = 1 // Propietario / Administrador activo
        };

        return View(modelo);
    }

    // Procesa el formulario cuando presionas "Registrar Compra"
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarEntrada(CrearEntradaAlmacenDto dto)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Verifique que la cantidad y el costo unitario sean mayores a cero.";
            return RedirectToAction(nameof(Index));
        }

        var resultado = await _almacenService.RegistrarCompraInsumoAsync(dto);

        if (resultado.Exito)
            TempData["Exito"] = resultado.Mensaje;
        else
            TempData["Error"] = resultado.Mensaje;

        return RedirectToAction(nameof(Index));
    }

    // Edita una entrada existente recalculando stocks y registrando auditoría
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarEntrada(EditarEntradaAlmacenDto dto)
    {
        if (dto.Id <= 0 || dto.CantidadQuintales <= 0 || dto.CostoUnitario <= 0)
        {
            TempData["Error"] = "Los datos ingresados para la edición no son válidos.";
            return RedirectToAction(nameof(Index));
        }

        dto.UsuarioPropietarioId = 1; // Usuario activo
        var resultado = await _almacenService.ModificarEntradaAlmacenAsync(dto);

        if (resultado.Exito)
            TempData["Exito"] = resultado.Mensaje;
        else
            TempData["Error"] = resultado.Mensaje;

        return RedirectToAction(nameof(Index));
    }

    // Anula/Elimina una entrada de compra y revierte el stock del insumo
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarEntrada(int id)
    {
        if (id <= 0)
        {
            TempData["Error"] = "Identificador de entrada no válido.";
            return RedirectToAction(nameof(Index));
        }

        var resultado = await _almacenService.EliminarEntradaAlmacenAsync(id, 1);

        if (resultado.Exito)
            TempData["Exito"] = resultado.Mensaje;
        else
            TempData["Error"] = resultado.Mensaje;

        return RedirectToAction(nameof(Index));
    }
}
