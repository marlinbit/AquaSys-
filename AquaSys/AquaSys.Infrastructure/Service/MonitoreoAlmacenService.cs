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
/// HU-10: Servicio para el monitoreo en tiempo real de existencias en almacén (quintales y libras),
/// generación de alertas preventivas de stock mínimo y configuración de umbrales (RN-05).
/// </summary>
public class MonitoreoAlmacenService : IMonitoreoAlmacenService
{
    private const decimal LibrasPorQuintal = 100.00m;

    private readonly AquaSysDbContext _context;
    private readonly ILogger<MonitoreoAlmacenService> _logger;

    public MonitoreoAlmacenService(AquaSysDbContext context, ILogger<MonitoreoAlmacenService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// HU-10 Escenario 1 y 2: Obtiene el panel consolidado de existencias y alertas preventivas del almacén.
    /// </summary>
    public async Task<Resultado<PanelMonitoreoAlmacenDto>> ObtenerPanelMonitoreoAsync(string? categoria = null, bool soloConAlerta = false)
    {
        try
        {
            var query = _context.Insumos
                .AsNoTracking()
                .Where(i => i.Activo)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(categoria))
            {
                string filtro = categoria.Trim();
                query = query.Where(i => i.Categoria.Contains(filtro));
            }

            var insumos = await query
                .OrderBy(i => i.Codigo)
                .ToListAsync();

            var existencias = insumos.Select(MapearExistenciaDto).ToList();

            if (soloConAlerta)
            {
                existencias = existencias
                    .Where(e => e.NivelAlerta != "Óptimo")
                    .ToList();
            }

            var alertasActivas = existencias
                .Where(e => e.NivelAlerta != "Óptimo")
                .OrderBy(e => e.PorcentajeRespectoUmbral)
                .ToList();

            var panel = new PanelMonitoreoAlmacenDto
            {
                FechaConsulta = DateTime.Now,
                TotalInsumosMonitoreados = existencias.Count,
                InsumosAgotados = existencias.Count(e => e.NivelAlerta == "Agotado"),
                InsumosEnStockCritico = existencias.Count(e => e.NivelAlerta == "Stock Crítico"),
                InsumosEnAlertaPreventiva = existencias.Count(e => e.NivelAlerta == "Alerta Preventiva"),
                InsumosEnEstadoOptimo = existencias.Count(e => e.NivelAlerta == "Óptimo"),
                ValorizacionTotalAlmacenRD = Math.Round(existencias.Sum(e => e.ValorizacionInventarioActualRD), 2),
                InversionEstimadaReposicionRD = Math.Round(alertasActivas.Sum(e => e.CostoEstimadoReposicionMinimaRD), 2),
                AlertasActivas = alertasActivas,
                Existencias = existencias
            };

            string mensaje = alertasActivas.Count > 0
                ? $"Monitoreo completado: {alertasActivas.Count} insumo(s) con alerta de stock preventiva o crítica."
                : "Monitoreo completado: Todos los insumos del almacén se encuentran en nivel óptimo.";

            return Resultado<PanelMonitoreoAlmacenDto>.Ok(panel, mensaje);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar el panel de monitoreo de almacén.");
            return Resultado<PanelMonitoreoAlmacenDto>.Falla(
                "Error al consultar el estado de existencias del almacén.",
                new() { ex.Message },
                500);
        }
    }

    /// <summary>
    /// HU-10 Escenario 2: Obtiene únicamente los insumos con alerta activa de reabastecimiento.
    /// </summary>
    public async Task<Resultado<List<EstadoExistenciaInsumoDto>>> ObtenerAlertasStockCriticoAsync()
    {
        try
        {
            var insumos = await _context.Insumos
                .AsNoTracking()
                .Where(i => i.Activo)
                .OrderBy(i => i.StockActualLibras)
                .ToListAsync();

            var alertas = insumos
                .Select(MapearExistenciaDto)
                .Where(e => e.NivelAlerta != "Óptimo")
                .OrderBy(e => e.PorcentajeRespectoUmbral)
                .ToList();

            string mensaje = alertas.Count > 0
                ? $"Se detectaron {alertas.Count} alerta(s) activa(s) de stock en almacén."
                : "No existen alertas de stock crítico ni preventivo actualmente.";

            return Resultado<List<EstadoExistenciaInsumoDto>>.Ok(alertas, mensaje);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar las alertas de stock crítico.");
            return Resultado<List<EstadoExistenciaInsumoDto>>.Falla(
                "Error al consultar las alertas preventivas del almacén.",
                new() { ex.Message },
                500);
        }
    }

    /// <summary>
    /// HU-10: Obtiene el detalle de existencias y alerta de un insumo específico.
    /// </summary>
    public async Task<Resultado<EstadoExistenciaInsumoDto>> ObtenerDetalleExistenciaInsumoAsync(int insumoId)
    {
        try
        {
            var insumo = await _context.Insumos
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.Id == insumoId && i.Activo);

            if (insumo == null)
            {
                return Resultado<EstadoExistenciaInsumoDto>.NoEncontrado(MensajesDominio.InsumoNoEncontrado(insumoId));
            }

            return Resultado<EstadoExistenciaInsumoDto>.Ok(
                MapearExistenciaDto(insumo),
                $"Existencia actual de '{insumo.NombreProducto}' consultada exitosamente.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar detalle de existencia del insumo #{InsumoId}", insumoId);
            return Resultado<EstadoExistenciaInsumoDto>.Falla(
                "Error al consultar la existencia del insumo.",
                new() { ex.Message },
                500);
        }
    }

    /// <summary>
    /// HU-10 Escenario 3: Reconfigura el umbral mínimo preventivo en quintales/libras de un insumo.
    /// Operación exclusiva del Propietario / Administrador (RN-10) con auditoría inmutable (RNF-06).
    /// </summary>
    public async Task<Resultado<EstadoExistenciaInsumoDto>> ConfigurarUmbralMinimoAsync(ConfigurarUmbralMinimoDto dto)
    {
        try
        {
            // 1. Validación estricta de rol Propietario / Administrador
            var usuario = await _context.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == dto.UsuarioPropietarioId && u.Activo);

            if (usuario == null)
            {
                return Resultado<EstadoExistenciaInsumoDto>.NoAutorizado("El usuario solicitante no existe o está inactivo.");
            }

            bool esPropietarioOAdmin = usuario.Rol.Contains("Propietario", StringComparison.OrdinalIgnoreCase) ||
                                       usuario.Rol.Contains("Administrador", StringComparison.OrdinalIgnoreCase);

            if (!esPropietarioOAdmin)
            {
                return Resultado<EstadoExistenciaInsumoDto>.NoAutorizado(
                    MensajesDominio.AccesoExclusivoPropietarioUmbral(usuario.Rol));
            }

            // 2. Validar existencia del insumo
            var insumo = await _context.Insumos.FirstOrDefaultAsync(i => i.Id == dto.InsumoId && i.Activo);
            if (insumo == null)
            {
                return Resultado<EstadoExistenciaInsumoDto>.NoEncontrado(MensajesDominio.InsumoNoEncontrado(dto.InsumoId));
            }

            if (dto.UmbralMinimoQuintales <= 0)
            {
                return Resultado<EstadoExistenciaInsumoDto>.Falla(
                    MensajesDominio.UmbralMinimoInvalido,
                    new() { MensajesDominio.UmbralMinimoInvalido },
                    400,
                    "RN-05");
            }

            decimal umbralAnteriorQq = insumo.UmbralMinimoQuintales;
            decimal umbralAnteriorLb = insumo.UmbralMinimoLibras;

            // 3. Transacción atómica de actualización de umbral + Bitácora de Auditoría
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                insumo.ActualizarUmbralMinimo(dto.UmbralMinimoQuintales, LibrasPorQuintal);

                var auditoria = new BitacoraAuditoria
                {
                    FechaHoraEvento = DateTime.Now,
                    UsuarioId = usuario.Id,
                    RolUsuarioEnEvento = usuario.Rol,
                    Modulo = "Almacén y Stock",
                    TipoOperacion = "ConfiguracionUmbralMinimo",
                    EntidadAfectada = nameof(Insumo),
                    RegistroAfectadoId = insumo.Id,
                    DescripcionOperacion = $"Umbral mínimo de '{insumo.NombreProducto}' ({insumo.Codigo}) actualizado de {umbralAnteriorQq:N2} qq ({umbralAnteriorLb:N2} lb) a {insumo.UmbralMinimoQuintales:N2} qq ({insumo.UmbralMinimoLibras:N2} lb). Alerta crítica activa: {(insumo.AlertaStockCriticoActiva ? "SÍ" : "NO")}.",
                    ValoresAnterioresJson = JsonSerializer.Serialize(new
                    {
                        UmbralMinimoQuintales = umbralAnteriorQq,
                        UmbralMinimoLibras = umbralAnteriorLb
                    }),
                    ValoresNuevosJson = JsonSerializer.Serialize(new
                    {
                        insumo.UmbralMinimoQuintales,
                        insumo.UmbralMinimoLibras,
                        insumo.AlertaStockCriticoActiva
                    }),
                    EsInalterable = true
                };

                _context.BitacorasAuditoria.Add(auditoria);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                var detalle = MapearExistenciaDto(insumo);
                return Resultado<EstadoExistenciaInsumoDto>.Ok(
                    detalle,
                    $"Umbral mínimo de '{insumo.NombreProducto}' actualizado a {insumo.UmbralMinimoQuintales:N2} qq ({insumo.UmbralMinimoLibras:N2} lb). Estado actual: {detalle.NivelAlerta}.");
            }
            catch (DomainException ex)
            {
                await transaction.RollbackAsync();
                return Resultado<EstadoExistenciaInsumoDto>.DesdeExcepcion(ex);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error al actualizar umbral mínimo del insumo #{InsumoId}", dto.InsumoId);
                return Resultado<EstadoExistenciaInsumoDto>.Falla(
                    "Error interno al actualizar el umbral mínimo del insumo.",
                    new() { ex.Message },
                    500);
            }
        }
        catch (DomainException ex)
        {
            return Resultado<EstadoExistenciaInsumoDto>.DesdeExcepcion(ex);
        }
    }

    // -------------------------------------------------------------------------
    // Método auxiliar de mapeo y cálculo de indicadores (HU-10)
    // -------------------------------------------------------------------------

    private static EstadoExistenciaInsumoDto MapearExistenciaDto(Insumo insumo)
    {
        decimal stockLibras = Math.Round(insumo.StockActualLibras, 2);
        decimal stockQuintales = Math.Round(stockLibras / LibrasPorQuintal, 2);
        decimal umbralLibras = Math.Round(insumo.UmbralMinimoLibras, 2);
        decimal umbralQuintales = Math.Round(insumo.UmbralMinimoQuintales, 2);

        string nivelAlerta = insumo.ObtenerNivelAlertaStock();
        bool alertaCritica = stockLibras < umbralLibras;

        decimal porcentajeUmbral = umbralLibras > 0
            ? Math.Round((stockLibras / umbralLibras) * 100m, 2)
            : 100.00m;

        decimal librasFaltantes = Math.Max(0m, umbralLibras - stockLibras);
        decimal quintalesFaltantes = Math.Round(librasFaltantes / LibrasPorQuintal, 2);

        decimal costoLibra = insumo.CostoPromedioPorLibra > 0
            ? insumo.CostoPromedioPorLibra
            : Math.Round(insumo.CostoReferenciaQuintal / LibrasPorQuintal, 2);

        decimal valorizacionActual = Math.Round(stockLibras * costoLibra, 2);
        decimal costoReposicion = Math.Round(quintalesFaltantes * insumo.CostoReferenciaQuintal, 2);

        string recomendacion = nivelAlerta switch
        {
            "Agotado" => $"URGENTE: Existencia agotada (0 lb). Comprar al menos {umbralQuintales:N2} qq (~RD${Math.Round(umbralQuintales * insumo.CostoReferenciaQuintal, 2):N2}).",
            "Stock Crítico" => $"ALERTA CRÍTICA: Stock ({stockQuintales:N2} qq / {stockLibras:N2} lb) por debajo del mínimo ({umbralQuintales:N2} qq). Reponer al menos {quintalesFaltantes:N2} qq (~RD${costoReposicion:N2}).",
            "Alerta Preventiva" => $"PREVENTIVO: Stock próximo al umbral mínimo ({porcentajeUmbral:N0}% del mínimo). Planificar compra de reposición.",
            _ => $"Existencia saludable ({stockQuintales:N2} qq / {stockLibras:N2} lb). Sin requerimiento de compra inmediato."
        };

        return new EstadoExistenciaInsumoDto
        {
            InsumoId = insumo.Id,
            Codigo = insumo.Codigo,
            NombreProducto = insumo.NombreProducto,
            Categoria = insumo.Categoria,
            EtapaAlimento = insumo.EtapaAlimento,
            StockActualLibras = stockLibras,
            StockActualQuintales = stockQuintales,
            UmbralMinimoLibras = umbralLibras,
            UmbralMinimoQuintales = umbralQuintales,
            AlertaStockCriticoActiva = alertaCritica,
            NivelAlerta = nivelAlerta,
            PorcentajeRespectoUmbral = porcentajeUmbral,
            QuintalesFaltantesParaUmbral = quintalesFaltantes,
            CostoReferenciaQuintalRD = insumo.CostoReferenciaQuintal,
            ValorizacionInventarioActualRD = valorizacionActual,
            CostoEstimadoReposicionMinimaRD = costoReposicion,
            MensajeRecomendacion = recomendacion,
            FechaUltimaActualizacion = insumo.FechaUltimaModificacion ?? insumo.FechaCreacion
        };
    }
}
