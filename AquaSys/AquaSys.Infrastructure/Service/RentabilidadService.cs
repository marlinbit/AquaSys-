using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using AquaSys.Aplication.Contracts.Services;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;
using AquaSys.Domain.Entities;
using AquaSys.Domain.Exceptions;
using AquaSys.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AquaSys.Infrastructure.Services;

/// <summary>
/// HU-13: Servicio de infraestructura para el Reporte Gerencial Consolidado de Rentabilidad Neta
/// y Factor de Conversión Alimenticia (FCA) por ciclo (RN-09).
/// Acceso exclusivo para el rol Propietario / Administrador (RN-10).
/// </summary>
public class RentabilidadService : IRentabilidadService
{
    private const decimal LibrasPorQuintal = 100.00m;
    private const decimal UmbralFcaOptimo = 1.50m;
    private const decimal UmbralFcaAceptable = 1.80m;

    private readonly AquaSysDbContext _context;
    private readonly ILogger<RentabilidadService> _logger;

    public RentabilidadService(AquaSysDbContext context, ILogger<RentabilidadService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// HU-13: Genera o recalcula el reporte financiero y productivo consolidado para un ciclo/lote.
    /// </summary>
    public async Task<Resultado<ReporteRentabilidadDetalleDto>> GenerarReporteCicloAsync(GenerarReporteRentabilidadDto dto)
    {
        try
        {
            // 1. Validación estricta de rol Propietario / Administrador (HU-13, RN-10)
            var (esAutorizado, usuario, errorAuth) = await ValidarPropietarioAsync(dto.UsuarioPropietarioId);
            if (!esAutorizado || usuario == null)
            {
                return Resultado<ReporteRentabilidadDetalleDto>.NoAutorizado(errorAuth!);
            }

            // 2. Validar existencia del lote y cargar sus relaciones operativas
            var lote = await _context.Lotes
                .Include(l => l.Estanque)
                .Include(l => l.RegistrosAlimentacion)
                .Include(l => l.AplicacionesSanitarias)
                .Include(l => l.Cosechas)
                .Include(l => l.Ventas)
                .FirstOrDefaultAsync(l => l.Id == dto.LoteId);

            if (lote == null)
            {
                return Resultado<ReporteRentabilidadDetalleDto>.NoEncontrado(MensajesDominio.LoteNoEncontrado(dto.LoteId));
            }

            // 3. Consolidar costos acumulados del ciclo (Escenario 1)
            decimal costoAlevines = Math.Round(lote.CostoTotalInicialAlevines, 2);

            decimal costoAlimentoRegistros = lote.RegistrosAlimentacion.Sum(r => r.CostoRacionImputado);
            decimal costoAlimento = Math.Round(Math.Max(costoAlimentoRegistros, lote.CostoAcumuladoAlimento), 2);

            decimal costoSanitarioRegistros = lote.AplicacionesSanitarias.Sum(a => a.CostoTratamientoImputado);
            decimal costoSanitario = Math.Round(Math.Max(costoSanitarioRegistros, lote.CostoAcumuladoSanitario), 2);

            decimal costoTotalOperativo = Math.Round(costoAlevines + costoAlimento + costoSanitario, 2);

            // 4. Consolidar ingresos totales por ventas del lote (Escenario 1)
            decimal ingresosTotalesVentas = Math.Round(lote.Ventas.Sum(v => v.TotalPagado), 2);

            // Utilidad Neta (RD$) y Margen de Rentabilidad (%)
            decimal utilidadNetaRD = Math.Round(ingresosTotalesVentas - costoTotalOperativo, 2);
            decimal margenRentabilidadPorcentaje = ingresosTotalesVentas > 0
                ? Math.Round((utilidadNetaRD / ingresosTotalesVentas) * 100m, 2)
                : 0.00m;

            // 5. Consolidar Factor de Conversión Alimenticia (FCA) (Escenario 2 / RN-09)
            decimal librasAlimentoRegistros = lote.RegistrosAlimentacion.Sum(r => r.CantidadLibrasServidas);
            decimal totalLibrasAlimento = Math.Round(Math.Max(librasAlimentoRegistros, lote.ConsumoAcumuladoAlimentoLibras), 2);
            decimal totalQuintalesAlimento = Math.Round(totalLibrasAlimento / LibrasPorQuintal, 2);

            decimal totalLibrasBiomasaCosechada = Math.Round(lote.Cosechas.Sum(c =>
                c.TotalLibrasCosechadas > 0
                    ? c.TotalLibrasCosechadas
                    : c.LibrasBiomasaComercialApta + c.LibrasBiomasaRechazo), 2);

            if (totalLibrasBiomasaCosechada <= 0 && !dto.PermitirCortePreliminarSinCosecha)
            {
                string msgFca = MensajesDominio.LoteSinBiomasaCosechadaParaFCA(lote.CodigoLote);
                return Resultado<ReporteRentabilidadDetalleDto>.Falla(msgFca, new() { msgFca }, 400, "RN-09");
            }

            decimal fca = totalLibrasBiomasaCosechada > 0
                ? Math.Round(totalLibrasAlimento / totalLibrasBiomasaCosechada, 2)
                : 0.00m;

            // 6. Persistencia atómica (upsert 1-a-1 por LoteId) + Bitácora de Auditoría (RNF-06)
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var reporteExistente = await _context.ReportesRentabilidad
                    .FirstOrDefaultAsync(r => r.LoteId == lote.Id);

                bool esActualizacion = reporteExistente != null;
                ReporteRentabilidadCiclo reporte;

                if (esActualizacion)
                {
                    reporte = reporteExistente!;
                    reporte.FechaGeneracion = DateTime.Now;
                    reporte.CostoTotalAlevines = costoAlevines;
                    reporte.CostoTotalAlimentoConsumido = costoAlimento;
                    reporte.CostoTotalInsumosSanitarios = costoSanitario;
                    reporte.CostoTotalOperativoCiclo = costoTotalOperativo;
                    reporte.IngresosTotalesPorVentas = ingresosTotalesVentas;
                    reporte.UtilidadNetaRD = utilidadNetaRD;
                    reporte.MargenRentabilidadPorcentaje = margenRentabilidadPorcentaje;
                    reporte.TotalLibrasAlimentoConsumido = totalLibrasAlimento;
                    reporte.TotalQuintalesAlimentoConsumido = totalQuintalesAlimento;
                    reporte.TotalLibrasBiomasaCosechada = totalLibrasBiomasaCosechada;
                    reporte.FactorConversionAlimenticiaFCA = fca;
                    reporte.UsuarioPropietarioId = usuario.Id;
                    reporte.FechaUltimaModificacion = DateTime.Now;
                    reporte.Sincronizado = false;
                }
                else
                {
                    reporte = new ReporteRentabilidadCiclo
                    {
                        LoteId = lote.Id,
                        EstanqueId = lote.EstanqueId,
                        FechaGeneracion = DateTime.Now,
                        CostoTotalAlevines = costoAlevines,
                        CostoTotalAlimentoConsumido = costoAlimento,
                        CostoTotalInsumosSanitarios = costoSanitario,
                        CostoTotalOperativoCiclo = costoTotalOperativo,
                        IngresosTotalesPorVentas = ingresosTotalesVentas,
                        UtilidadNetaRD = utilidadNetaRD,
                        MargenRentabilidadPorcentaje = margenRentabilidadPorcentaje,
                        TotalLibrasAlimentoConsumido = totalLibrasAlimento,
                        TotalQuintalesAlimentoConsumido = totalQuintalesAlimento,
                        TotalLibrasBiomasaCosechada = totalLibrasBiomasaCosechada,
                        FactorConversionAlimenticiaFCA = fca,
                        UsuarioPropietarioId = usuario.Id,
                        FechaCreacion = DateTime.Now,
                        Sincronizado = false
                    };
                    _context.ReportesRentabilidad.Add(reporte);
                }

                await _context.SaveChangesAsync();

                var auditoria = new BitacoraAuditoria
                {
                    FechaHoraEvento = DateTime.Now,
                    UsuarioId = usuario.Id,
                    RolUsuarioEnEvento = usuario.Rol,
                    Modulo = "Rentabilidad y Gerencia",
                    TipoOperacion = esActualizacion ? "RecalculoReporteRentabilidad" : "GeneracionReporteRentabilidad",
                    EntidadAfectada = nameof(ReporteRentabilidadCiclo),
                    RegistroAfectadoId = reporte.Id,
                    DescripcionOperacion = $"Reporte de rentabilidad {(esActualizacion ? "recalculado" : "generado")} para lote '{lote.CodigoLote}' ({lote.Estanque.Codigo}): Ingresos RD${ingresosTotalesVentas:N2}, Costos RD${costoTotalOperativo:N2}, Utilidad Neta RD${utilidadNetaRD:N2} ({margenRentabilidadPorcentaje:N2}%), FCA = {fca:N2}.",
                    ValoresNuevosJson = JsonSerializer.Serialize(new
                    {
                        ReporteId = reporte.Id,
                        Lote = lote.CodigoLote,
                        IngresosRD = ingresosTotalesVentas,
                        CostosRD = costoTotalOperativo,
                        UtilidadNetaRD = utilidadNetaRD,
                        MargenPorcentaje = margenRentabilidadPorcentaje,
                        FCA = fca
                    }),
                    EsInalterable = true
                };

                _context.BitacorasAuditoria.Add(auditoria);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                var detalle = MapearDetalleDto(reporte, lote, lote.Estanque, usuario.NombreCompleto);
                string mensajeExito = esActualizacion
                    ? $"Reporte de rentabilidad del lote '{lote.CodigoLote}' recalculado exitosamente. Utilidad Neta: RD${utilidadNetaRD:N2} | FCA: {fca:N2}."
                    : $"Reporte de rentabilidad del lote '{lote.CodigoLote}' generado exitosamente. Utilidad Neta: RD${utilidadNetaRD:N2} | FCA: {fca:N2}.";

                return esActualizacion
                    ? Resultado<ReporteRentabilidadDetalleDto>.Ok(detalle, mensajeExito)
                    : Resultado<ReporteRentabilidadDetalleDto>.Creado(detalle, mensajeExito);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error al generar reporte de rentabilidad para el lote #{LoteId}", dto.LoteId);
                return Resultado<ReporteRentabilidadDetalleDto>.Falla(
                    "Error interno al consolidar el reporte de rentabilidad del ciclo.",
                    new() { ex.Message },
                    500);
            }
        }
        catch (DomainException ex)
        {
            return Resultado<ReporteRentabilidadDetalleDto>.DesdeExcepcion(ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado en GenerarReporteCicloAsync");
            return Resultado<ReporteRentabilidadDetalleDto>.Falla(
                "Error inesperado al procesar el reporte de rentabilidad.",
                new() { ex.Message },
                500);
        }
    }

    /// <summary>
    /// HU-13: Consulta el reporte consolidado de rentabilidad de un lote específico.
    /// </summary>
    public async Task<Resultado<ReporteRentabilidadDetalleDto>> ObtenerReportePorLoteAsync(int loteId, int usuarioSolicitanteId)
    {
        try
        {
            var (esAutorizado, _, errorAuth) = await ValidarPropietarioAsync(usuarioSolicitanteId);
            if (!esAutorizado)
            {
                return Resultado<ReporteRentabilidadDetalleDto>.NoAutorizado(errorAuth!);
            }

            var reporte = await _context.ReportesRentabilidad
                .AsNoTracking()
                .Include(r => r.Lote)
                .Include(r => r.Estanque)
                .Include(r => r.UsuarioPropietario)
                .FirstOrDefaultAsync(r => r.LoteId == loteId);

            if (reporte == null)
            {
                return Resultado<ReporteRentabilidadDetalleDto>.NoEncontrado(MensajesDominio.ReporteRentabilidadNoEncontrado(loteId));
            }

            var detalle = MapearDetalleDto(reporte, reporte.Lote, reporte.Estanque, reporte.UsuarioPropietario.NombreCompleto);
            return Resultado<ReporteRentabilidadDetalleDto>.Ok(detalle, "Reporte de rentabilidad obtenido exitosamente.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar reporte de rentabilidad del lote #{LoteId}", loteId);
            return Resultado<ReporteRentabilidadDetalleDto>.Falla(
                "Error al consultar el reporte de rentabilidad del lote.",
                new() { ex.Message },
                500);
        }
    }

    /// <summary>
    /// HU-13: Obtiene el listado comparativo de reportes de rentabilidad generados.
    /// </summary>
    public async Task<Resultado<List<ReporteRentabilidadDetalleDto>>> ObtenerHistorialReportesAsync(int usuarioSolicitanteId, int? estanqueId = null)
    {
        try
        {
            var (esAutorizado, _, errorAuth) = await ValidarPropietarioAsync(usuarioSolicitanteId);
            if (!esAutorizado)
            {
                return Resultado<List<ReporteRentabilidadDetalleDto>>.NoAutorizado(errorAuth!);
            }

            var query = _context.ReportesRentabilidad
                .AsNoTracking()
                .Include(r => r.Lote)
                .Include(r => r.Estanque)
                .Include(r => r.UsuarioPropietario)
                .AsQueryable();

            if (estanqueId.HasValue && estanqueId.Value > 0)
            {
                query = query.Where(r => r.EstanqueId == estanqueId.Value);
            }

            var reportes = await query
                .OrderByDescending(r => r.FechaGeneracion)
                .ToListAsync();

            var lista = reportes
                .Select(r => MapearDetalleDto(r, r.Lote, r.Estanque, r.UsuarioPropietario.NombreCompleto))
                .ToList();

            return Resultado<List<ReporteRentabilidadDetalleDto>>.Ok(
                lista,
                $"Se encontraron {lista.Count} reporte(s) de rentabilidad consolidados.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar el historial de reportes de rentabilidad.");
            return Resultado<List<ReporteRentabilidadDetalleDto>>.Falla(
                "Error al consultar el historial de reportes de rentabilidad.",
                new() { ex.Message },
                500);
        }
    }

    /// <summary>
    /// HU-13: Consolida los indicadores financieros y el FCA ponderado de toda la piscigranja.
    /// </summary>
    public async Task<Resultado<ResumenRentabilidadGranjaDto>> ObtenerResumenGlobalGranjaAsync(int usuarioSolicitanteId)
    {
        try
        {
            var (esAutorizado, _, errorAuth) = await ValidarPropietarioAsync(usuarioSolicitanteId);
            if (!esAutorizado)
            {
                return Resultado<ResumenRentabilidadGranjaDto>.NoAutorizado(errorAuth!);
            }

            var reportes = await _context.ReportesRentabilidad
                .AsNoTracking()
                .Include(r => r.Lote)
                .Include(r => r.Estanque)
                .Include(r => r.UsuarioPropietario)
                .OrderByDescending(r => r.FechaGeneracion)
                .ToListAsync();

            var ciclos = reportes
                .Select(r => MapearDetalleDto(r, r.Lote, r.Estanque, r.UsuarioPropietario.NombreCompleto))
                .ToList();

            decimal invAlevines = Math.Round(reportes.Sum(r => r.CostoTotalAlevines), 2);
            decimal invAlimento = Math.Round(reportes.Sum(r => r.CostoTotalAlimentoConsumido), 2);
            decimal invSanidad = Math.Round(reportes.Sum(r => r.CostoTotalInsumosSanitarios), 2);
            decimal costosTotales = Math.Round(reportes.Sum(r => r.CostoTotalOperativoCiclo), 2);
            decimal ingresosTotales = Math.Round(reportes.Sum(r => r.IngresosTotalesPorVentas), 2);
            decimal utilidadGlobal = Math.Round(ingresosTotales - costosTotales, 2);
            decimal margenGlobal = ingresosTotales > 0
                ? Math.Round((utilidadGlobal / ingresosTotales) * 100m, 2)
                : 0.00m;

            decimal totalLibrasAlimento = Math.Round(reportes.Sum(r => r.TotalLibrasAlimentoConsumido), 2);
            decimal totalLibrasCosechadas = Math.Round(reportes.Sum(r => r.TotalLibrasBiomasaCosechada), 2);
            decimal fcaGlobal = totalLibrasCosechadas > 0
                ? Math.Round(totalLibrasAlimento / totalLibrasCosechadas, 2)
                : 0.00m;

            var resumen = new ResumenRentabilidadGranjaDto
            {
                TotalCiclosReportados = ciclos.Count,
                InversionTotalAlevinesRD = invAlevines,
                InversionTotalAlimentoRD = invAlimento,
                InversionTotalSanidadRD = invSanidad,
                CostosOperativosTotalesRD = costosTotales,
                IngresosTotalesVentasRD = ingresosTotales,
                UtilidadNetaGlobalRD = utilidadGlobal,
                MargenRentabilidadGlobalPorcentaje = margenGlobal,
                TotalLibrasAlimentoGranja = totalLibrasAlimento,
                TotalLibrasCosechadasGranja = totalLibrasCosechadas,
                FcaPromedioPonderadoGranja = fcaGlobal,
                ClasificacionEficienciaGlobalFCA = ClasificarEficienciaFCA(fcaGlobal),
                Ciclos = ciclos
            };

            return Resultado<ResumenRentabilidadGranjaDto>.Ok(
                resumen,
                $"Resumen gerencial consolidado de {ciclos.Count} ciclo(s) de producción.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al generar resumen global de rentabilidad de la granja.");
            return Resultado<ResumenRentabilidadGranjaDto>.Falla(
                "Error al obtener el resumen global de rentabilidad.",
                new() { ex.Message },
                500);
        }
    }

    // -------------------------------------------------------------------------
    // Métodos auxiliares privados
    // -------------------------------------------------------------------------

    private async Task<(bool EsAutorizado, Usuario? Usuario, string? MensajeError)> ValidarPropietarioAsync(int usuarioId)
    {
        var usuario = await _context.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Id == usuarioId && u.Activo);
        if (usuario == null)
        {
            return (false, null, "El usuario solicitante no existe o se encuentra inactivo.");
        }

        bool esPropietarioOAdmin = usuario.Rol.Contains("Propietario", StringComparison.OrdinalIgnoreCase) ||
                                   usuario.Rol.Contains("Administrador", StringComparison.OrdinalIgnoreCase);

        if (!esPropietarioOAdmin)
        {
            return (false, usuario, MensajesDominio.AccesoExclusivoPropietarioRentabilidad(usuario.Rol));
        }

        return (true, usuario, null);
    }

    private static ReporteRentabilidadDetalleDto MapearDetalleDto(
        ReporteRentabilidadCiclo reporte,
        Lote lote,
        Estanque estanque,
        string nombrePropietario)
    {
        DateTime fechaReferenciaFin = lote.FechaCierreCiclo ?? reporte.FechaGeneracion;
        int diasCiclo = Math.Max(0, (fechaReferenciaFin.Date - lote.FechaSiembra.Date).Days);

        decimal roi = reporte.CostoTotalOperativoCiclo > 0
            ? Math.Round((reporte.UtilidadNetaRD / reporte.CostoTotalOperativoCiclo) * 100m, 2)
            : 0.00m;

        decimal costoPorLibraProducida = reporte.TotalLibrasBiomasaCosechada > 0
            ? Math.Round(reporte.CostoTotalOperativoCiclo / reporte.TotalLibrasBiomasaCosechada, 2)
            : 0.00m;

        string resultadoFinanciero = reporte.UtilidadNetaRD > 0
            ? "Rentable (Utilidad Positiva)"
            : (reporte.UtilidadNetaRD == 0 ? "Punto de Equilibrio" : "Déficit Operativo (Pérdida)");

        return new ReporteRentabilidadDetalleDto
        {
            Id = reporte.Id,
            LoteId = reporte.LoteId,
            CodigoLote = lote.CodigoLote,
            EstadoLote = lote.EstadoLote,
            EstanqueId = reporte.EstanqueId,
            CodigoEstanque = estanque.Codigo,
            NombreEstanque = estanque.Nombre,
            FechaSiembra = lote.FechaSiembra,
            FechaCierreCiclo = lote.FechaCierreCiclo,
            DiasDuracionCiclo = diasCiclo,
            FechaGeneracion = reporte.FechaGeneracion,
            CostoTotalAlevines = reporte.CostoTotalAlevines,
            CostoTotalAlimentoConsumido = reporte.CostoTotalAlimentoConsumido,
            CostoTotalInsumosSanitarios = reporte.CostoTotalInsumosSanitarios,
            CostoTotalOperativoCiclo = reporte.CostoTotalOperativoCiclo,
            IngresosTotalesPorVentas = reporte.IngresosTotalesPorVentas,
            UtilidadNetaRD = reporte.UtilidadNetaRD,
            MargenRentabilidadPorcentaje = reporte.MargenRentabilidadPorcentaje,
            RetornoInversionROIPorcentaje = roi,
            ResultadoFinanciero = resultadoFinanciero,
            TotalLibrasAlimentoConsumido = reporte.TotalLibrasAlimentoConsumido,
            TotalQuintalesAlimentoConsumido = reporte.TotalQuintalesAlimentoConsumido,
            TotalLibrasBiomasaCosechada = reporte.TotalLibrasBiomasaCosechada,
            FactorConversionAlimenticiaFCA = reporte.FactorConversionAlimenticiaFCA,
            ClasificacionEficienciaFCA = ClasificarEficienciaFCA(reporte.FactorConversionAlimenticiaFCA),
            CostoPorLibraProducidaRD = costoPorLibraProducida,
            UsuarioPropietarioId = reporte.UsuarioPropietarioId,
            NombrePropietario = nombrePropietario
        };
    }

    private static string ClasificarEficienciaFCA(decimal fca)
    {
        if (fca <= 0) return "Sin biomasa cosechada para calcular FCA";
        if (fca <= UmbralFcaOptimo) return "Excelente eficiencia alimenticia (Óptimo <= 1.50)";
        if (fca <= UmbralFcaAceptable) return "Eficiencia alimenticia aceptable (Estándar 1.51 - 1.80)";
        return "Alerta: Baja eficiencia alimenticia / posible desperdicio (> 1.80)";
    }
}
