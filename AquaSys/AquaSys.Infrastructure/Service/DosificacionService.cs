using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;
using AquaSys.Aplication.Contracts.Services;
using AquaSys.Domain.Entities;
using AquaSys.Domain.Exceptions;
using AquaSys.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AquaSys.Infrastructure.Services;

/// <summary>
/// Implementación del servicio de aplicación para la consulta de la guía de dosificación sugerida (HU-04, RN-04).
/// Automatiza las recomendaciones de dieta según la edad del lote y alerta sobre cambios de etapa nutricional.
/// </summary>
public class DosificacionService : IDosificacionService
{
    private const string EstadoEnCria = "En cría";
    private const string EstadoLoteCerrado = "Cosechado / Cerrado";
    private const string CategoriaAlimento = "Alimento Balanceado";

    private readonly AquaSysDbContext _context;
    private readonly ILogger<DosificacionService> _logger;

    public DosificacionService(AquaSysDbContext context, ILogger<DosificacionService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// HU-04: Consulta la guía de dosificación sugerida para el lote activo de un estanque.
    /// Valida los tres escenarios de aceptación:
    /// - Escenario 1: Días 1 a 21 (Semana 1: 0.75 lb, Semana 2: 1.50 lb, vasito dosificador ~15 lb/mes).
    /// - Escenario 2: Día 22 a 59 (Cambio a 5 lb de alimento Crecimiento por estanque).
    /// - Escenario 3: Día 60+ (Régimen intensivo de 20 a 25 lb de Engorde cada 2 horas).
    /// </summary>
    public async Task<Resultado<GuiaDosificacionEstanqueDto>> ObtenerGuiaDosificacionEstanqueAsync(int estanqueId)
    {
        try
        {
            if (estanqueId <= 0)
            {
                return Resultado<GuiaDosificacionEstanqueDto>.Falla(
                    "El identificador del estanque debe ser un número entero mayor a cero.",
                    codigoEstado: 400,
                    codigoError: "ERR-PARAM-INVALIDO");
            }

            var estanque = await _context.Estanques
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == estanqueId);

            if (estanque == null)
            {
                return Resultado<GuiaDosificacionEstanqueDto>.NoEncontrado(MensajesDominio.EstanqueNoEncontrado(estanqueId));
            }

            var lote = await _context.Lotes
                .AsNoTracking()
                .Where(l => l.EstanqueId == estanqueId && l.EstadoLote != EstadoLoteCerrado)
                .OrderByDescending(l => l.FechaSiembra)
                .FirstOrDefaultAsync();

            if (lote == null)
            {
                return Resultado<GuiaDosificacionEstanqueDto>.Falla(
                    MensajesDominio.LoteNoActivo(estanque.Codigo),
                    codigoEstado: 404,
                    codigoError: "ERR-LOTE-NO-ACTIVO");
            }

            // Días transcurridos desde la siembra
            DateTime hoy = DateTime.Today;
            int diasEdad = (hoy - lote.FechaSiembra.Date).Days;
            if (diasEdad < 1) diasEdad = 1;

            var guia = await ConstruirGuiaParaLoteAsync(estanque, lote, diasEdad);
            return Resultado<GuiaDosificacionEstanqueDto>.Ok(
                guia, 
                $"Guía de dosificación obtenida para {estanque.Codigo} ({lote.CodigoLote}, Día {diasEdad}): {guia.EtapaActual}.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener la guía de dosificación para el estanque #{EstanqueId}", estanqueId);
            return Resultado<GuiaDosificacionEstanqueDto>.Falla(
                "Ocurrió un error interno al consultar la guía de dosificación en la base de datos.",
                new() { ex.Message },
                codigoEstado: 500,
                codigoError: "ERR-INTERNAL-DB");
        }
    }

    /// <summary>
    /// HU-04: Consulta el catálogo oficial de pautas de alimentación escalonada parametrizadas en la base de datos.
    /// </summary>
    public async Task<Resultado<List<PautaDosificacionCatalogoDto>>> ObtenerCatalogoPautasAsync()
    {
        try
        {
            var pautas = await _context.PautasDosificacion
                .AsNoTracking()
                .Where(p => p.Activa)
                .OrderBy(p => p.DiaInicioCiclo)
                .Select(p => new PautaDosificacionCatalogoDto
                {
                    Id = p.Id,
                    CodigoPauta = p.CodigoPauta,
                    NombreEtapa = p.NombreEtapa,
                    TipoAlimentoRequerido = p.TipoAlimentoRequerido,
                    DiaInicioCiclo = p.DiaInicioCiclo,
                    DiaFinCiclo = p.DiaFinCiclo,
                    FrecuenciaHoras = p.FrecuenciaHoras,
                    RacionMinimaLibras = p.RacionMinimaLibras,
                    RacionMaximaLibras = p.RacionMaximaLibras,
                    ConsumoMensualAproximadoLibras = p.ConsumoMensualAproximadoLibras,
                    AplicaMedidaVasito = p.AplicaMedidaVasito,
                    IndicacionOperativa = p.IndicacionOperativa,
                    Activa = p.Activa
                })
                .ToListAsync();

            return Resultado<List<PautaDosificacionCatalogoDto>>.Ok(pautas, $"Se obtuvieron {pautas.Count} pautas de dosificación configuradas.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar el catálogo de pautas de dosificación.");
            return Resultado<List<PautaDosificacionCatalogoDto>>.Falla(
                "No se pudo consultar el catálogo de pautas.",
                new() { ex.Message },
                codigoEstado: 500);
        }
    }

    /// <summary>
    /// HU-04: Retorna el resumen consolidado de dosificación sugerida para el día de hoy en todos los estanques de la granja.
    /// </summary>
    public async Task<Resultado<List<GuiaDosificacionEstanqueDto>>> ObtenerResumenDosificacionTodosEstanquesAsync()
    {
        try
        {
            var estanques = await _context.Estanques
                .AsNoTracking()
                .OrderBy(e => e.Id)
                .ToListAsync();

            var lotesActivos = await _context.Lotes
                .AsNoTracking()
                .Where(l => l.EstadoLote != EstadoLoteCerrado)
                .ToListAsync();

            var resumen = new List<GuiaDosificacionEstanqueDto>();
            DateTime hoy = DateTime.Today;

            foreach (var estanque in estanques)
            {
                var lote = lotesActivos.FirstOrDefault(l => l.EstanqueId == estanque.Id);
                if (lote != null)
                {
                    int diasEdad = (hoy - lote.FechaSiembra.Date).Days;
                    if (diasEdad < 1) diasEdad = 1;
                    var guia = await ConstruirGuiaParaLoteAsync(estanque, lote, diasEdad);
                    resumen.Add(guia);
                }
                else
                {
                    resumen.Add(new GuiaDosificacionEstanqueDto
                    {
                        EstanqueId = estanque.Id,
                        CodigoEstanque = estanque.Codigo,
                        NombreEstanque = estanque.Nombre,
                        EstadoEstanque = estanque.Estado,
                        LoteId = null,
                        CodigoLote = null,
                        FechaSiembra = null,
                        DiasEdadLote = 0,
                        PoblacionActualEstimada = 0,
                        EtapaActual = "Sin lote activo",
                        TipoAlimentoRequerido = "N/A",
                        RacionSugeridaLibras = 0,
                        RacionMinimaLibras = 0,
                        RacionMaximaLibras = 0,
                        IndicacionOperativa = estanque.Estado == "Mantenimiento" 
                            ? "Estanque en mantenimiento técnico. No aplica alimentación."
                            : "Estanque disponible para siembra. No requiere alimentación actualmente.",
                        TieneStockSuficiente = true
                    });
                }
            }

            return Resultado<List<GuiaDosificacionEstanqueDto>>.Ok(resumen, $"Resumen de dosificación generado para {resumen.Count} estanques.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al generar el resumen de dosificación de los estanques.");
            return Resultado<List<GuiaDosificacionEstanqueDto>>.Falla(
                "No se pudo generar el resumen de dosificación.",
                new() { ex.Message },
                codigoEstado: 500);
        }
    }

    /// <summary>
    /// HU-04: Simula o proyecta la pauta de alimentación para cualquier día de cultivo o fecha de siembra.
    /// </summary>
    public async Task<Resultado<SimulacionDosificacionDto>> SimularPautaDosificacionAsync(SimularPautaDosificacionDto dto)
    {
        await Task.CompletedTask; // Operación pura en memoria

        int diasEdad = 1;
        if (dto.DiasEdad.HasValue && dto.DiasEdad.Value > 0)
        {
            diasEdad = dto.DiasEdad.Value;
        }
        else if (dto.FechaSiembra.HasValue)
        {
            diasEdad = (DateTime.Today - dto.FechaSiembra.Value.Date).Days;
            if (diasEdad < 1) diasEdad = 1;
        }

        var (etapa, tipoAlimento, racion, aplicaVasito, indicacion, notificacion) = CalcularPautaTecnica(diasEdad);
        decimal consumoDiario = racion * 7; // 7 tomas cada 2 horas

        var simulacion = new SimulacionDosificacionDto
        {
            DiasEdadCalculados = diasEdad,
            EtapaCalculada = etapa,
            TipoAlimentoRequerido = tipoAlimento,
            RacionSugeridaLibras = racion,
            FrecuenciaHoras = 2,
            AplicaMedidaVasito = aplicaVasito,
            IndicacionOperativa = indicacion,
            ConsumoDiarioEstimadoLibras = consumoDiario,
            NotificacionCambioEtapa = notificacion
        };

        return Resultado<SimulacionDosificacionDto>.Ok(simulacion, $"Simulación para el día {diasEdad}: {etapa} ({racion:N2} lb de {tipoAlimento}).");
    }

    // ==========================================
    // MÉTODOS PRIVADOS DE CÁLCULO DE PAUTAS (RN-04)
    // ==========================================

    private async Task<GuiaDosificacionEstanqueDto> ConstruirGuiaParaLoteAsync(Estanque estanque, Lote lote, int diasEdad)
    {
        var (etapa, tipoAlimento, racionSugerida, aplicaVasito, indicacion, notificacion) = CalcularPautaTecnica(diasEdad);

        // Equivalente del vasito configurado
        var configuracion = await _context.ConfiguracionesGranja.AsNoTracking().FirstOrDefaultAsync();
        decimal equivalenteVasito = configuracion?.EquivalenteLibrasVasito ?? 0.08m;
        decimal? numeroVasitos = aplicaVasito && equivalenteVasito > 0 
            ? Math.Round(racionSugerida / equivalenteVasito, 1) 
            : null;

        // Búsqueda del insumo en inventario
        var insumo = await _context.Insumos
            .AsNoTracking()
            .Where(i => i.Activo && i.Categoria == CategoriaAlimento &&
                        (i.EtapaAlimento == tipoAlimento || i.NombreProducto.Contains(tipoAlimento)))
            .OrderByDescending(i => i.StockActualLibras)
            .FirstOrDefaultAsync();

        decimal stockLibras = insumo?.StockActualLibras ?? 0.00m;
        decimal stockQuintales = insumo?.StockActualQuintales ?? 0.00m;
        bool tieneStock = stockLibras >= racionSugerida;
        string? alertaStock = !tieneStock 
            ? MensajesDominio.StockInsuficiente(insumo?.NombreProducto ?? $"Alimento {tipoAlimento}", racionSugerida, stockLibras)
            : null;

        decimal racionMin = racionSugerida;
        decimal racionMax = racionSugerida;

        if (diasEdad >= 60)
        {
            racionMin = 20.00m;
            racionMax = 25.00m;
        }
        else if (diasEdad >= 22)
        {
            racionMin = 3.00m;
            racionMax = 5.00m;
        }

        // Días restantes para el siguiente hito
        int diasSiguienteHito = diasEdad switch
        {
            <= 7 => 8 - diasEdad,
            <= 14 => 15 - diasEdad,
            <= 21 => 22 - diasEdad,
            <= 59 => 60 - diasEdad,
            _ => Math.Max(0, 210 - diasEdad)
        };

        bool esCambio = (diasEdad == 1 || diasEdad == 8 || diasEdad == 22 || diasEdad == 60);

        return new GuiaDosificacionEstanqueDto
        {
            EstanqueId = estanque.Id,
            CodigoEstanque = estanque.Codigo,
            NombreEstanque = estanque.Nombre,
            EstadoEstanque = estanque.Estado,
            LoteId = lote.Id,
            CodigoLote = lote.CodigoLote,
            FechaSiembra = lote.FechaSiembra,
            DiasEdadLote = diasEdad,
            PoblacionActualEstimada = lote.PoblacionActualEstimada > 0 ? lote.PoblacionActualEstimada : lote.CantidadAlevinesSembrados,
            EtapaActual = etapa,
            TipoAlimentoRequerido = tipoAlimento,
            InsumoAlimentoId = insumo?.Id,
            NombreInsumoAlimento = insumo?.NombreProducto ?? $"Alimento {tipoAlimento}",
            RacionSugeridaLibras = racionSugerida,
            RacionMinimaLibras = racionMin,
            RacionMaximaLibras = racionMax,
            FrecuenciaHoras = 2,
            TomasPorDia = 7,
            ConsumoDiarioProyectadoLibras = Math.Round(racionSugerida * 7, 2),
            AplicaMedidaVasito = aplicaVasito,
            EquivalenteVasitoLibras = equivalenteVasito,
            NumeroVasitosSugeridos = numeroVasitos,
            IndicacionOperativa = indicacion,
            EsDiaDeCambioPauta = esCambio,
            NotificacionCambioEtapa = notificacion,
            DiasParaSiguienteCambioEtapa = diasSiguienteHito,
            StockDisponibleLibras = stockLibras,
            StockDisponibleQuintales = stockQuintales,
            TieneStockSuficiente = tieneStock,
            AlertaStockInsuficiente = alertaStock
        };
    }

    /// <summary>
    /// Aplica fielmente las reglas de dosificación de la granja (RN-04):
    /// - Días 1 a 7 (Semana 1): 0.75 lb por toma (Iniciador con vasito, ~15 lb/mes).
    /// - Días 8 a 14 (Semana 2): 1.50 lb por toma (Iniciador con vasito).
    /// - Días 15 a 21: 1.50 lb por toma (Iniciador con vasito).
    /// - Días 22 a 59 (Cambio día 22): 5.00 lb de alimento Crecimiento por estanque.
    /// - Día 60+ (Mes 2+): Régimen intensivo de 20.00 a 25.00 lb de Engorde cada 2 horas.
    /// </summary>
    private static (string Etapa, string TipoAlimento, decimal Racion, bool AplicaVasito, string Indicacion, string? Notificacion) 
        CalcularPautaTecnica(int diasEdad)
    {
        if (diasEdad <= 7)
        {
            return (
                "Semana 1 (Etapa inicial)",
                "Iniciador",
                0.75m,
                true,
                "Alimento iniciador cada 2 horas con medida dosificada (vasito) (~15 lb al mes por estanque). Ración sugerida: 0.75 lb por toma (Semana 1).",
                diasEdad == 1 ? "Inicio de ciclo: suministrar alimento iniciador con vasito (0.75 lb/toma)." : null
            );
        }
        
        if (diasEdad <= 14)
        {
            return (
                "Semana 2 (Etapa inicial)",
                "Iniciador",
                1.50m,
                true,
                "Alimento iniciador cada 2 horas con medida dosificada (vasito) (~15 lb al mes por estanque). Ración sugerida: 1.50 lb por toma (Semana 2).",
                diasEdad == 8 ? "¡Inicio de Semana 2! Se incrementa la ración recomendada a 1.50 lb por toma de alimento iniciador." : null
            );
        }

        if (diasEdad <= 21)
        {
            return (
                "Etapa inicial (Días 15-21)",
                "Iniciador",
                1.50m,
                true,
                "Alimento iniciador cada 2 horas con medida dosificada (vasito) (~15 lb al mes por estanque). Ración sugerida: 1.50 lb por toma antes del cambio a Crecimiento.",
                null
            );
        }

        if (diasEdad <= 59)
        {
            return (
                "Transición Crecimiento (Días 22-59)",
                "Crecimiento",
                5.00m,
                false,
                "Pauta del día 22: cambio a 5.00 libras de alimento crecimiento por estanque, pauta que se mantiene hasta que el lote cumpla 2 meses (RN-04).",
                diasEdad == 22 ? MensajesDominio.AlertaCambioEtapaDia22 : null
            );
        }

        // Día 60 en adelante (2 meses a 7 meses)
        return (
            "Régimen Intensivo Engorde (Día 60+)",
            "Engorde",
            20.00m,
            false,
            "Régimen intensivo desde los 2 meses: raciones intensivas de 20 a 25 libras por estanque cada 2 horas (Alimento de Engorde).",
            diasEdad == 60 ? MensajesDominio.AlertaCambioEtapaDia60 : "Régimen intensivo de engorde activo (20-25 lb cada 2 horas)."
        );
    }
}
