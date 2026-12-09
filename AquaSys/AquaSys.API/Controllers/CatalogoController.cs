using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AquaSys.API.Controllers;

/// <summary>
/// Ficha guía maestra de valores únicos, catálogos cerrados y rangos oficiales aceptados por los formularios de AquaSys API.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class CatalogoController : ControllerBase
{
    /// <summary>
    /// Devuelve la ficha guía consolidada con todos los valores permitidos, IDs precargados, bandas de precios y reglas de entrada de AquaSys.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult ObtenerFichaGuiaOperativa()
    {
        return Ok(new
        {
            sistema = "AquaSys API — Finca Santana",
            formatoFechas = new
            {
                estandar = "ISO 8601",
                paraPostYPut = "AAAA-MM-DDTHH:mm:ss (ej. 2026-12-09T08:00:00)",
                paraFiltrosGet = "AAAA-MM-DD (ej. 2026-12-09)"
            },
            usuariosPrecargados = new[]
            {
                new { id = 1, nombreUsuario = "admin", rol = "Propietario / Administrador", claveDemo = "admin123" },
                new { id = 2, nombreUsuario = "crianza", rol = "Encargado de Crianza", claveDemo = "crianza123" },
                new { id = 3, nombreUsuario = "ventas", rol = "Encargado de Ventas", claveDemo = "ventas123" }
            },
            usuarios = new
            {
                rolesPermitidos = new[] { "Administrador", "Encargado de Crianza", "Encargado de Ventas" },
                departamentosPermitidos = new[] { "Gestion Administrativa", "Produccion y Crianza", "Ventas y Despacho" },
                regla = "Escribir sin tildes. Nombre de usuario único (3 a 50 chars) y contraseña mínimo 4 caracteres."
            },
            estanques = new
            {
                idsPrecargados = new[] { 1, 2, 3, 4, 5 },
                codigos = new[] { "EST-01", "EST-02", "EST-03", "EST-04", "EST-05" },
                estadosManualesPermitidos = new[] { "Disponible", "Mantenimiento" },
                nota = "El estado 'En cría' se asigna automáticamente al registrar una siembra. Al pasar a 'Mantenimiento' el motivo es obligatorio."
            },
            oxigenacion = new
            {
                estadosOperativosExactos = new[] { "Óptimo / Flujo continuo", "Alerta / Anomalía" },
                equiposSupervisadosExactos = new[] { "Soplador (Blower)", "Aireador / Paleta de difusión", "Flujo general" },
                nota = "Respetar tildes y mayúsculas exactas. Si el estado es 'Alerta / Anomalía', el campo 'observacion' es obligatorio."
            },
            siembras = new
            {
                cantidadSembrada = "1 a 10,000 alevines (estándar: 3,000; > 3,000 requiere confirmarAlertaDensidad = true)",
                costoUnitarioAlevinRD = "Estricto entre 5.00 y 8.00 RD$",
                verificacionesObligatorias = new[] { "verificacionLlenadoAgua = true", "verificacionOxigenacion = true" }
            },
            almacen = new
            {
                insumosPrecargados = new[]
                {
                    new { insumoId = 1, codigo = "INS-ALM-01", producto = "Alimento Balanceado Iniciador", etapa = "Iniciador" },
                    new { insumoId = 2, codigo = "INS-ALM-02", producto = "Alimento Balanceado Crecimiento", etapa = "Crecimiento" },
                    new { insumoId = 3, codigo = "INS-ALM-03", producto = "Alimento Balanceado Engorde", etapa = "Engorde" },
                    new { insumoId = 4, codigo = "INS-SAN-01", producto = "Desparasitante / Sal en Grano Acuícola", etapa = "Sanitario" }
                },
                tiposEntradaExactos = new[] { "Alimento por Quintales", "Insumo Sanitario / Desparasitante" },
                etapasAlimentoValidas = new[] { "Iniciador", "Crecimiento", "Engorde" },
                equivalencia = "1 quintal (qq) = 100 libras (lb)"
            },
            alimentacion = new
            {
                insumoAlimentoIdsValidos = new[] { 1, 2, 3 },
                horarioToma = "Formato HH:mm o HH:mm:ss (ej. 08:00:00), espaciado cada 2 horas",
                equivalenteVasitoLibras = 0.08m,
                reglaCantidad = "Si usaMedidaVasito = true llenar numeroMedidasVasito y dejar cantidadLibras = null; si es false, llenar cantidadLibras y dejar numeroMedidasVasito = null."
            },
            sanidad = new
            {
                insumoSanitarioIdValido = 4,
                tiposAnomalia = new[] { "Signos de estrés", "Anomalía viral", "Anomalía bacteriana", "Parasitaria / Hongos" },
                unidadMedida = "Libras",
                metodoAplicacion = "Disuelto directamente en el agua del estanque"
            },
            muestreos = new
            {
                rangoComercialOptimoLb = "0.50 a 1.25 lb por pez",
                alertaPesoInsuficienteLb = "Menor a 0.50 lb por pez",
                nota = "Los peces se devuelven vivos al agua; no descuenta población del lote."
            },
            cosechas = new
            {
                tiposCosecha = new[] { "Parcial", "Total" },
                nuevoEstadoEstanqueAlCerrar = new[] { "Mantenimiento", "Disponible" }
            },
            ventas = new
            {
                modalidadesComerciales = new[] { "Viva", "Procesada / Fresca" },
                tiposVenta = new[] { "Al detalle", "Al por mayor" },
                bandaPrecioVivaRD = "110.00 a 130.00 RD$ por libra",
                precioFijoProcesadaRD = "170.00 RD$ por libra",
                fueraDeBanda = "Requiere precioFueraDeBandaAutorizado = true y usuarioAutorizadorPrecioId de un Administrador/Propietario."
            },
            respaldos = new
            {
                tiposDestinoPermitidos = new[] { "DiscoLocal", "MemoriaUSB" },
                nota = "Exclusivo Propietario / Administrador (usuarioId = 1). Si elige MemoriaUSB debe indicar letraUnidadUSB (ej. 'E')."
            }
        });
    }
}
