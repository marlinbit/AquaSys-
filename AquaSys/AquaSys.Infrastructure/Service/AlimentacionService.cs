using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;
using AquaSys.Aplication.Contracts.Services;
using AquaSys.Domain.Entities;
using AquaSys.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AquaSys.Infrastructure.Services;

/// <summary>
/// Implementación del servicio de aplicación para el registro diario de raciones de alimentación
/// y descuento automático de inventario en almacén (HU-03).
/// </summary>
public class AlimentacionService : IAlimentacionService
{
    private const string ModuloAlimentacion = "Alimentación y Crianza";
    private const string EstadoEnCria = "En cría";
    private const string EstadoLoteCerrado = "Cosechado / Cerrado";
    private const string CategoriaAlimento = "Alimento Balanceado";

    private readonly AquaSysDbContext _context;
    private readonly ILogger<AlimentacionService> _logger;

    public AlimentacionService(AquaSysDbContext context, ILogger<AlimentacionService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Resultado<RacionDetalleDto>> RegistrarRacionAsync(RegistrarRacionDto dto)
    {
        var errores = new List<string>();

        // 1. Validación de usuario y autorización por roles (RN-10 / RNF-03)
        var usuario = await _context.Usuarios.FindAsync(dto.UsuarioId);
        if (usuario == null || !usuario.Activo)
        {
            errores.Add("El usuario especificado no existe o está inactivo en el sistema.");
            return Resultado<RacionDetalleDto>.Falla("Usuario no autorizado.", errores);
        }

        bool esRolAutorizado = usuario.Rol.Contains("Crianza", StringComparison.OrdinalIgnoreCase) ||
                               usuario.Rol.Contains("Producción", StringComparison.OrdinalIgnoreCase) ||
                               usuario.Rol.Contains("Propietario", StringComparison.OrdinalIgnoreCase) ||
                               usuario.Rol.Contains("Administrador", StringComparison.OrdinalIgnoreCase);

        if (!esRolAutorizado)
        {
            errores.Add($"El rol '{usuario.Rol}' no tiene permisos para registrar raciones de alimento. Solo 'Encargado de Crianza' y 'Propietario / Administrador' están autorizados.");
            return Resultado<RacionDetalleDto>.Falla("Acceso denegado: Rol no autorizado para registrar alimentación.", errores);
        }

        // 2. Validación de Estanque (Escenario 1 / HU-03)
        if (dto.EstanqueId <= 0)
        {
            errores.Add("Debe seleccionar un identificador de estanque válido.");
            return Resultado<RacionDetalleDto>.Falla("Identificador de estanque no válido.", errores);
        }

        var estanque = await _context.Estanques.FirstOrDefaultAsync(e => e.Id == dto.EstanqueId);
        if (estanque == null)
        {
            errores.Add($"El estanque #{dto.EstanqueId} no existe en la base de datos.");
            return Resultado<RacionDetalleDto>.Falla("Estanque no encontrado.", errores);
        }

        if (!estanque.Estado.Equals(EstadoEnCria, StringComparison.OrdinalIgnoreCase))
        {
            errores.Add($"El estanque {estanque.Nombre} ({estanque.Codigo}) está en estado '{estanque.Estado}'. Solo se pueden registrar raciones en estanques que estén '{EstadoEnCria}'.");
            return Resultado<RacionDetalleDto>.Falla($"El estanque {estanque.Codigo} no está en estado 'En cría'.", errores);
        }

        // 3. Validación de Lote activo
        Lote? lote;
        if (dto.LoteId.HasValue && dto.LoteId.Value > 0)
        {
            lote = await _context.Lotes.FirstOrDefaultAsync(l => l.Id == dto.LoteId.Value && l.EstanqueId == estanque.Id);
            if (lote == null)
            {
                errores.Add($"El lote #{dto.LoteId.Value} no pertenece al estanque {estanque.Codigo}.");
                return Resultado<RacionDetalleDto>.Falla("Lote no válido para el estanque seleccionado.", errores);
            }

            if (lote.EstadoLote.Equals(EstadoLoteCerrado, StringComparison.OrdinalIgnoreCase))
            {
                errores.Add($"El lote {lote.CodigoLote} ya se encuentra cerrado / cosechado.");
                return Resultado<RacionDetalleDto>.Falla("El lote seleccionado ya fue cosechado.", errores);
            }
        }
        else
        {
            lote = await _context.Lotes
                .Where(l => l.EstanqueId == estanque.Id && l.EstadoLote != EstadoLoteCerrado)
                .OrderByDescending(l => l.FechaSiembra)
                .FirstOrDefaultAsync();

            if (lote == null)
            {
                errores.Add($"No se encontró un lote activo en cría asignado al estanque {estanque.Codigo}. Debe registrar primero la siembra (HU-02).");
                return Resultado<RacionDetalleDto>.Falla($"El estanque {estanque.Codigo} no tiene un lote activo en cría.", errores);
            }
        }

        // 4. Validación de Insumo de Alimento en almacén
        if (dto.InsumoAlimentoId <= 0)
        {
            errores.Add("Debe seleccionar un insumo de alimento balanceado válido.");
            return Resultado<RacionDetalleDto>.Falla("Identificador de alimento no válido.", errores);
        }

        var insumo = await _context.Insumos.FirstOrDefaultAsync(i => i.Id == dto.InsumoAlimentoId);
        if (insumo == null || !insumo.Activo)
        {
            errores.Add($"El insumo de alimento #{dto.InsumoAlimentoId} no existe o está inactivo en el almacén.");
            return Resultado<RacionDetalleDto>.Falla("Insumo de alimento no disponible.", errores);
        }

        if (!insumo.Categoria.Contains(CategoriaAlimento, StringComparison.OrdinalIgnoreCase) &&
            !insumo.NombreProducto.Contains("Alimento", StringComparison.OrdinalIgnoreCase))
        {
            errores.Add($"El insumo '{insumo.NombreProducto}' no es de categoría 'Alimento Balanceado'. No se permite alimentar peces con insumos sanitarios o químicos.");
            return Resultado<RacionDetalleDto>.Falla("El insumo seleccionado no corresponde a alimento balanceado.", errores);
        }

        // 5. Parámetros de granja (conversión de vasito y quintales)
        var configuracion = await _context.ConfiguracionesGranja.FirstOrDefaultAsync();
        decimal equivalenteVasito = configuracion?.EquivalenteLibrasVasito ?? 0.08m;
        decimal librasPorQuintal = configuracion?.LibrasPorQuintal ?? 100.00m;

        // 6. Cálculo y validación de cantidad de libras servidas (Escenario 1 y Escenario 3)
        decimal cantidadLibrasServidas;
        decimal? medidasVasitoAplicadas = null;
        decimal? equivalenteVasitoAplicado = null;

        if (dto.UsaMedidaVasito)
        {
            if (!dto.NumeroMedidasVasito.HasValue || dto.NumeroMedidasVasito.Value <= 0)
            {
                errores.Add("Cuando se selecciona la medida dosificadora (vasito), el número de medidas debe ser mayor a cero.");
                return Resultado<RacionDetalleDto>.Falla("Número de medidas de vasito inválido.", errores);
            }

            medidasVasitoAplicadas = Math.Round(dto.NumeroMedidasVasito.Value, 2);
            equivalenteVasitoAplicado = equivalenteVasito;
            cantidadLibrasServidas = Math.Round(medidasVasitoAplicadas.Value * equivalenteVasito, 2);
        }
        else
        {
            if (!dto.CantidadLibras.HasValue || dto.CantidadLibras.Value <= 0)
            {
                errores.Add("Debe ingresar una cantidad válida de libras servidas mayor a cero (o activar la opción de medida en vasito).");
                return Resultado<RacionDetalleDto>.Falla("Cantidad de alimento inválida.", errores);
            }

            cantidadLibrasServidas = Math.Round(dto.CantidadLibras.Value, 2);
        }

        if (cantidadLibrasServidas <= 0)
        {
            errores.Add("La cantidad final de libras de alimento a servir debe ser estrictamente mayor a 0.00 lb.");
            return Resultado<RacionDetalleDto>.Falla("Dosis de alimento inválida.", errores);
        }

        // 7. Validación de existencias suficientes en almacén (Escenario 2 / RN-05)
        if (!insumo.TieneStockSuficiente(cantidadLibrasServidas))
        {
            errores.Add($"Existencias insuficientes en bodega: El insumo '{insumo.NombreProducto}' solo cuenta con {insumo.StockActualLibras:N2} lb disponibles ({insumo.StockActualQuintales:N2} qq), pero se intentó suministrar {cantidadLibrasServidas:N2} lb. Por favor registre primero una entrada de quintales en almacén (HU-09).");
            return Resultado<RacionDetalleDto>.Falla(
                $"Existencias insuficientes en bodega: Solo hay {insumo.StockActualLibras:N2} lb disponibles de '{insumo.NombreProducto}'. Registre primero una entrada de quintales en almacén.",
                errores);
        }

        // 8. Cálculo de días de edad y determinación de pauta sugerida (RN-04)
        DateTime fechaToma = dto.FechaAlimentacion != DateTime.MinValue ? dto.FechaAlimentacion : DateTime.Now;
        int diasEdad = lote.CalcularDiasEdad(fechaToma);

        var (etapaCalculada, tipoAlimentoReq, racionSugerida, aplicaVasitoPauta) = DeterminarPautaSegunEdad(diasEdad);

        // Buscar pauta coincidente en el catálogo parametrizado si existe
        var pautaDb = await _context.PautasDosificacion
            .FirstOrDefaultAsync(p => p.Activa && diasEdad >= p.DiaInicioCiclo && diasEdad <= p.DiaFinCiclo);

        int? pautaId = pautaDb?.Id;
        string etapaFinal = pautaDb?.NombreEtapa ?? etapaCalculada;

        // Horario de toma seguro
        TimeSpan horarioTimeSpan = ParsearHorario(dto.HorarioToma);

        // 8.1 Control de Idempotencia y Prevención de Tomas Duplicadas (Protección de Almacén y RN-04)
        DateTime fechaSoloDia = fechaToma.Date;
        var tomasMismoDia = await _context.RegistrosAlimentacion
            .Where(r => r.EstanqueId == estanque.Id && r.FechaAlimentacion.Date == fechaSoloDia)
            .Select(r => new { r.Id, r.HorarioToma, r.CantidadLibrasServidas })
            .ToListAsync();

        var tomaExacta = tomasMismoDia
            .FirstOrDefault(t => t.HorarioToma.Hours == horarioTimeSpan.Hours && t.HorarioToma.Minutes == horarioTimeSpan.Minutes);

        if (tomaExacta != null && !dto.ConfirmarTomaAdicional)
        {
            errores.Add($"Ya existe una ración registrada para el estanque {estanque.Codigo} a las {tomaExacta.HorarioToma:hh\\:mm} ({tomaExacta.CantidadLibrasServidas:N2} lb). Para evitar duplicar el consumo y descontar alimento de más en almacén, verifique el horario o active 'confirmarTomaAdicional = true' si se trata de un refuerzo extraordinario.");
            return Resultado<RacionDetalleDto>.Falla(
                $"Toma duplicada: Ya se registró la ración de las {tomaExacta.HorarioToma:hh\\:mm} para el estanque {estanque.Codigo} en esta fecha.",
                errores);
        }

        var tomaCercana = tomasMismoDia
            .FirstOrDefault(t => Math.Abs((t.HorarioToma - horarioTimeSpan).TotalMinutes) < 60);

        if (tomaCercana != null && !dto.ConfirmarTomaAdicional)
        {
            errores.Add($"Pauta cada 2 horas (RN-04): Se registró una toma previa en {estanque.Codigo} a las {tomaCercana.HorarioToma:hh\\:mm} ({tomaCercana.CantidadLibrasServidas:N2} lb). Las tomas deben espaciarse al menos cada 2 horas para evitar sobrealimentar a los peces. Si es un refuerzo extraordinario justificado, active 'confirmarTomaAdicional = true'.");
            return Resultado<RacionDetalleDto>.Falla(
                $"Intervalo mínimo no cumplido: Ya existe una toma reciente a las {tomaCercana.HorarioToma:hh\\:mm} en {estanque.Codigo}. Se requiere confirmación adicional.",
                errores);
        }

        // Costo imputado de la ración según el costo promedio por libra del insumo
        decimal costoRacionImputado = Math.Round(cantidadLibrasServidas * insumo.CostoPromedioPorLibra, 2);

        // 9. Ejecución de transacción atómica (RNF-04 / RNF-05)
        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // A. Descontar inventario en Insumo (RN-05: no negatividad y relación 1 qq = 100 lb)
            insumo.DescontarStockLibras(cantidadLibrasServidas, librasPorQuintal);

            // B. Acumular consumo en Lote
            lote.AcumularConsumoAlimento(cantidadLibrasServidas, costoRacionImputado);

            // C. Crear el registro en bitácora de alimentación
            var registroAlimentacion = new RegistroAlimentacion
            {
                LoteId = lote.Id,
                EstanqueId = estanque.Id,
                InsumoAlimentoId = insumo.Id,
                PautaDosificacionId = pautaId,
                FechaAlimentacion = fechaToma,
                HorarioToma = horarioTimeSpan,
                DiasEdadLote = diasEdad,
                EtapaAlimentacion = etapaFinal,
                UsaMedidaVasito = dto.UsaMedidaVasito,
                NumeroMedidasVasito = medidasVasitoAplicadas,
                EquivalenteVasitoLibrasAplicado = equivalenteVasitoAplicado,
                RacionSugeridaLibras = racionSugerida,
                CantidadLibrasServidas = cantidadLibrasServidas,
                CostoRacionImputado = costoRacionImputado,
                Observaciones = dto.Observaciones?.Trim(),
                UsuarioOperarioId = usuario.Id,
                FechaCreacion = DateTime.Now,
                Sincronizado = false
            };

            _context.RegistrosAlimentacion.Add(registroAlimentacion);
            await _context.SaveChangesAsync();

            // D. Registro en Bitácora de Auditoría Inalterable (RNF-06)
            var auditoria = new BitacoraAuditoria
            {
                FechaHoraEvento = DateTime.Now,
                UsuarioId = usuario.Id,
                RolUsuarioEnEvento = usuario.Rol,
                Modulo = ModuloAlimentacion,
                TipoOperacion = "RegistroRacionAlimento",
                EntidadAfectada = nameof(RegistroAlimentacion),
                RegistroAfectadoId = registroAlimentacion.Id,
                DescripcionOperacion = $"Ración registrada en estanque {estanque.Codigo} (Lote: {lote.CodigoLote}): {cantidadLibrasServidas:N2} lb de '{insumo.NombreProducto}' descontadas de almacén (Stock restante: {insumo.StockActualLibras:N2} lb / {insumo.StockActualQuintales:N2} qq). Horario: {horarioTimeSpan:hh\\:mm}. Costo imputado: RD${costoRacionImputado:N2}.",
                ValoresNuevosJson = JsonSerializer.Serialize(new
                {
                    RegistroId = registroAlimentacion.Id,
                    Estanque = estanque.Codigo,
                    Lote = lote.CodigoLote,
                    Insumo = insumo.NombreProducto,
                    LibrasServidas = cantidadLibrasServidas,
                    UsaVasito = dto.UsaMedidaVasito,
                    MedidasVasito = medidasVasitoAplicadas,
                    StockRestanteLibras = insumo.StockActualLibras,
                    StockRestanteQuintales = insumo.StockActualQuintales,
                    ConsumoAcumuladoLoteLibras = lote.ConsumoAcumuladoAlimentoLibras,
                    CostoTotalLoteRD = lote.CostoAcumuladoAlimento
                }),
                EsInalterable = true
            };

            _context.BitacorasAuditoria.Add(auditoria);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            var detalleDto = new RacionDetalleDto
            {
                Id = registroAlimentacion.Id,
                FechaAlimentacion = registroAlimentacion.FechaAlimentacion,
                HorarioToma = registroAlimentacion.HorarioToma.ToString(@"hh\:mm"),
                EstanqueId = estanque.Id,
                CodigoEstanque = estanque.Codigo,
                NombreEstanque = estanque.Nombre,
                LoteId = lote.Id,
                CodigoLote = lote.CodigoLote,
                DiasEdadLote = diasEdad,
                EtapaAlimentacion = etapaFinal,
                InsumoAlimentoId = insumo.Id,
                CodigoInsumo = insumo.Codigo,
                NombreAlimento = insumo.NombreProducto,
                UsaMedidaVasito = registroAlimentacion.UsaMedidaVasito,
                NumeroMedidasVasito = registroAlimentacion.NumeroMedidasVasito,
                EquivalenteVasitoLibrasAplicado = registroAlimentacion.EquivalenteVasitoLibrasAplicado,
                RacionSugeridaLibras = registroAlimentacion.RacionSugeridaLibras,
                CantidadLibrasServidas = registroAlimentacion.CantidadLibrasServidas,
                CostoRacionImputado = registroAlimentacion.CostoRacionImputado,
                StockRestanteAlmacenLibras = insumo.StockActualLibras,
                StockRestanteAlmacenQuintales = insumo.StockActualQuintales,
                AlertaStockCriticoActiva = insumo.AlertaStockCriticoActiva,
                ConsumoAcumuladoLoteLibras = lote.ConsumoAcumuladoAlimentoLibras,
                Observaciones = registroAlimentacion.Observaciones,
                NombreOperario = usuario.NombreCompleto
            };

            string mensajeRespuesta = dto.UsaMedidaVasito
                ? $"Ración de {medidasVasitoAplicadas:N2} vasitos ({cantidadLibrasServidas:N2} lb) registrada exitosamente en {estanque.Codigo}. Stock restante en almacén: {insumo.StockActualLibras:N2} lb ({insumo.StockActualQuintales:N2} qq)."
                : $"Ración de {cantidadLibrasServidas:N2} lb registrada exitosamente en {estanque.Codigo}. Stock restante en almacén: {insumo.StockActualLibras:N2} lb ({insumo.StockActualQuintales:N2} qq).";

            return Resultado<RacionDetalleDto>.Ok(detalleDto, mensajeRespuesta);
        }
        catch (DbUpdateException dbEx)
        {
            await transaction.RollbackAsync();
            _logger.LogError(dbEx, "Error de actualización de base de datos al registrar ración de alimento en estanque #{EstanqueId}", dto.EstanqueId);
            return Resultado<RacionDetalleDto>.Falla(
                "No se pudo guardar la ración de alimento debido a un conflicto en la base de datos.",
                new() { "Error interno al actualizar el inventario o la bitácora de alimentación." });
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error inesperado al registrar ración de alimento en estanque #{EstanqueId}", dto.EstanqueId);
            return Resultado<RacionDetalleDto>.Falla(
                "Ocurrió un error interno al registrar la ración de alimentación. Intente nuevamente.",
                new() { "Fallo en la transacción de registro y descuento de alimento." });
        }
    }

    public async Task<Resultado<List<RacionDetalleDto>>> ObtenerRacionesPorEstanqueAsync(int estanqueId, DateTime? fecha = null)
    {
        try
        {
            var query = _context.RegistrosAlimentacion
                .Include(r => r.Estanque)
                .Include(r => r.Lote)
                .Include(r => r.InsumoAlimento)
                .Include(r => r.UsuarioOperario)
                .Where(r => r.EstanqueId == estanqueId);

            if (fecha.HasValue)
            {
                DateTime f = fecha.Value.Date;
                query = query.Where(r => r.FechaAlimentacion.Date == f);
            }

            var raciones = await query
                .OrderByDescending(r => r.FechaAlimentacion)
                .ThenByDescending(r => r.HorarioToma)
                .Select(r => MapearARacionDetalle(r))
                .ToListAsync();

            return Resultado<List<RacionDetalleDto>>.Ok(raciones, $"Se encontraron {raciones.Count} tomas de alimentación para el estanque #{estanqueId}.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar raciones del estanque #{EstanqueId}", estanqueId);
            return Resultado<List<RacionDetalleDto>>.Falla("No se pudieron consultar las raciones del estanque.", new() { "Error interno en base de datos." });
        }
    }

    public async Task<Resultado<List<RacionDetalleDto>>> ObtenerRacionesPorLoteAsync(int loteId)
    {
        try
        {
            var raciones = await _context.RegistrosAlimentacion
                .Include(r => r.Estanque)
                .Include(r => r.Lote)
                .Include(r => r.InsumoAlimento)
                .Include(r => r.UsuarioOperario)
                .Where(r => r.LoteId == loteId)
                .OrderByDescending(r => r.FechaAlimentacion)
                .ThenByDescending(r => r.HorarioToma)
                .Select(r => MapearARacionDetalle(r))
                .ToListAsync();

            return Resultado<List<RacionDetalleDto>>.Ok(raciones, $"Se encontraron {raciones.Count} tomas de alimentación para el lote #{loteId}.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar raciones del lote #{LoteId}", loteId);
            return Resultado<List<RacionDetalleDto>>.Falla("No se pudieron consultar las raciones del lote.", new() { "Error interno en base de datos." });
        }
    }

    public async Task<Resultado<ConsumoAcumuladoEstanqueDto>> ObtenerConsumoAcumuladoAsync(int estanqueId)
    {
        try
        {
            var estanque = await _context.Estanques.FirstOrDefaultAsync(e => e.Id == estanqueId);
            if (estanque == null)
            {
                return Resultado<ConsumoAcumuladoEstanqueDto>.Falla($"No se encontró el estanque #{estanqueId}.");
            }

            var lote = await _context.Lotes
                .Where(l => l.EstanqueId == estanqueId && l.EstadoLote != EstadoLoteCerrado)
                .OrderByDescending(l => l.FechaSiembra)
                .FirstOrDefaultAsync();

            if (lote == null)
            {
                return Resultado<ConsumoAcumuladoEstanqueDto>.Falla($"El estanque {estanque.Codigo} no tiene un lote activo en cría actualmente.");
            }

            DateTime hoy = DateTime.Today;
            DateTime inicioMes = new DateTime(hoy.Year, hoy.Month, 1);

            var tomasLote = await _context.RegistrosAlimentacion
                .Where(r => r.LoteId == lote.Id)
                .Select(r => new { r.FechaAlimentacion, r.CantidadLibrasServidas })
                .ToListAsync();

            decimal consumoHoy = tomasLote
                .Where(t => t.FechaAlimentacion.Date == hoy)
                .Sum(t => t.CantidadLibrasServidas);

            decimal consumoMes = tomasLote
                .Where(t => t.FechaAlimentacion >= inicioMes)
                .Sum(t => t.CantidadLibrasServidas);

            int diasEdad = lote.CalcularDiasEdad(hoy);
            var (etapaCalculada, _, racionSugerida, _) = DeterminarPautaSegunEdad(diasEdad);

            var dto = new ConsumoAcumuladoEstanqueDto
            {
                EstanqueId = estanque.Id,
                CodigoEstanque = estanque.Codigo,
                NombreEstanque = estanque.Nombre,
                LoteId = lote.Id,
                CodigoLote = lote.CodigoLote,
                FechaSiembra = lote.FechaSiembra,
                DiasEdadLote = diasEdad,
                EtapaActual = etapaCalculada,
                PautaRecomendada = etapaCalculada,
                RacionSugeridaLibras = racionSugerida,
                ConsumoHoyLibras = Math.Round(consumoHoy, 2),
                ConsumoMesActualLibras = Math.Round(consumoMes, 2),
                ConsumoTotalLoteLibras = lote.ConsumoAcumuladoAlimentoLibras,
                CostoTotalAlimentoLoteRD = lote.CostoAcumuladoAlimento,
                TotalTomasRegistradas = tomasLote.Count
            };

            return Resultado<ConsumoAcumuladoEstanqueDto>.Ok(dto, $"Consumo acumulado del estanque {estanque.Codigo} obtenido exitosamente.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al calcular consumo acumulado del estanque #{EstanqueId}", estanqueId);
            return Resultado<ConsumoAcumuladoEstanqueDto>.Falla("No se pudo calcular el consumo acumulado de alimento.", new() { "Error interno en base de datos." });
        }
    }

    public async Task<Resultado<PautaSugeridaDto>> ObtenerPautaSugeridaAsync(int estanqueId)
    {
        try
        {
            var estanque = await _context.Estanques.FirstOrDefaultAsync(e => e.Id == estanqueId);
            if (estanque == null)
            {
                return Resultado<PautaSugeridaDto>.Falla($"No se encontró el estanque #{estanqueId}.");
            }

            var lote = await _context.Lotes
                .Where(l => l.EstanqueId == estanqueId && l.EstadoLote != EstadoLoteCerrado)
                .OrderByDescending(l => l.FechaSiembra)
                .FirstOrDefaultAsync();

            if (lote == null)
            {
                return Resultado<PautaSugeridaDto>.Falla($"El estanque {estanque.Codigo} no tiene un lote activo en cría. La pauta de alimentación aplica a lotes sembrados.");
            }

            int diasEdad = lote.CalcularDiasEdad(DateTime.Today);
            var (etapaCalculada, tipoAlimentoReq, racionSugerida, aplicaVasito) = DeterminarPautaSegunEdad(diasEdad);

            var pautaDb = await _context.PautasDosificacion
                .FirstOrDefaultAsync(p => p.Activa && diasEdad >= p.DiaInicioCiclo && diasEdad <= p.DiaFinCiclo);

            var configuracion = await _context.ConfiguracionesGranja.FirstOrDefaultAsync();
            decimal equivalenteVasito = configuracion?.EquivalenteLibrasVasito ?? 0.08m;

            var insumoAlimento = await _context.Insumos
                .Where(i => i.Activo && i.Categoria == CategoriaAlimento &&
                            (i.EtapaAlimento == tipoAlimentoReq || i.NombreProducto.Contains(tipoAlimentoReq)))
                .OrderByDescending(i => i.StockActualLibras)
                .FirstOrDefaultAsync();

            decimal racionMin = pautaDb?.RacionMinimaLibras ?? (diasEdad <= 7 ? 0.75m : (diasEdad <= 21 ? 1.50m : (diasEdad <= 59 ? 3.00m : 20.00m)));
            decimal racionMax = pautaDb?.RacionMaximaLibras ?? (diasEdad <= 7 ? 0.75m : (diasEdad <= 21 ? 1.50m : (diasEdad <= 59 ? 5.00m : 25.00m)));
            string indicacion = pautaDb?.IndicacionOperativa ??
                (diasEdad <= 21
                    ? $"Alimento iniciador cada 2 horas con vasito (~15 lb/mes por estanque). Ración sugerida: {racionSugerida:N2} lb."
                    : (diasEdad <= 59
                        ? $"Alimento crecimiento cada 2 horas: 5.00 lb por toma."
                        : $"Régimen intensivo de engorde cada 2 horas: 20.00 a 25.00 lb por toma."));

            decimal stockLibras = insumoAlimento?.StockActualLibras ?? 0.00m;
            decimal stockQuintales = insumoAlimento?.StockActualQuintales ?? 0.00m;
            bool tieneStock = stockLibras >= racionSugerida;

            var dto = new PautaSugeridaDto
            {
                EstanqueId = estanque.Id,
                CodigoEstanque = estanque.Codigo,
                LoteId = lote.Id,
                CodigoLote = lote.CodigoLote,
                DiasEdadLote = diasEdad,
                EtapaAlimentacion = pautaDb?.NombreEtapa ?? etapaCalculada,
                TipoAlimentoRequerido = tipoAlimentoReq,
                InsumoSugeridoId = insumoAlimento?.Id,
                NombreInsumoSugerido = insumoAlimento?.NombreProducto ?? $"Alimento {tipoAlimentoReq}",
                RacionMinimaLibras = racionMin,
                RacionMaximaLibras = racionMax,
                RacionRecomendadaLibras = racionSugerida,
                AplicaMedidaVasito = pautaDb?.AplicaMedidaVasito ?? aplicaVasito,
                EquivalenteVasitoLibras = equivalenteVasito,
                FrecuenciaHoras = pautaDb?.FrecuenciaHoras ?? 2,
                IndicacionOperativa = indicacion,
                StockDisponibleAlimentoLibras = stockLibras,
                StockDisponibleAlimentoQuintales = stockQuintales,
                TieneStockSuficiente = tieneStock
            };

            return Resultado<PautaSugeridaDto>.Ok(dto, $"Pauta sugerida para el estanque {estanque.Codigo} (Día {diasEdad}): {dto.EtapaAlimentacion}.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar la pauta sugerida para el estanque #{EstanqueId}", estanqueId);
            return Resultado<PautaSugeridaDto>.Falla("No se pudo obtener la pauta sugerida de alimentación.", new() { "Error interno en base de datos." });
        }
    }

    public async Task<Resultado<List<RacionDetalleDto>>> ObtenerHistorialRacionesAsync(int? estanqueId = null, int? loteId = null, DateTime? fecha = null)
    {
        try
        {
            var query = _context.RegistrosAlimentacion
                .Include(r => r.Estanque)
                .Include(r => r.Lote)
                .Include(r => r.InsumoAlimento)
                .Include(r => r.UsuarioOperario)
                .AsQueryable();

            if (estanqueId.HasValue && estanqueId.Value > 0)
            {
                query = query.Where(r => r.EstanqueId == estanqueId.Value);
            }

            if (loteId.HasValue && loteId.Value > 0)
            {
                query = query.Where(r => r.LoteId == loteId.Value);
            }

            if (fecha.HasValue)
            {
                DateTime f = fecha.Value.Date;
                query = query.Where(r => r.FechaAlimentacion.Date == f);
            }

            var raciones = await query
                .OrderByDescending(r => r.FechaAlimentacion)
                .ThenByDescending(r => r.HorarioToma)
                .Take(100)
                .Select(r => MapearARacionDetalle(r))
                .ToListAsync();

            return Resultado<List<RacionDetalleDto>>.Ok(raciones, $"Historial consultado: {raciones.Count} tomas encontradas.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar historial general de raciones de alimentación.");
            return Resultado<List<RacionDetalleDto>>.Falla("No se pudo obtener el historial de raciones.", new() { "Error interno en base de datos." });
        }
    }

    public async Task<Resultado<RacionDetalleDto>> ActualizarRacionAsync(ActualizarRacionDto dto)
    {
        if (dto.Id <= 0)
        {
            return Resultado<RacionDetalleDto>.Falla("El identificador de la ración debe ser mayor a 0.");
        }

        var usuario = await _context.Usuarios.FindAsync(dto.UsuarioId);
        if (usuario == null || !usuario.Activo)
        {
            return Resultado<RacionDetalleDto>.Falla("Usuario no autorizado.");
        }

        bool esRolAutorizado = usuario.Rol.Contains("Crianza", StringComparison.OrdinalIgnoreCase) ||
                               usuario.Rol.Contains("Producción", StringComparison.OrdinalIgnoreCase) ||
                               usuario.Rol.Contains("Propietario", StringComparison.OrdinalIgnoreCase) ||
                               usuario.Rol.Contains("Administrador", StringComparison.OrdinalIgnoreCase);

        if (!esRolAutorizado)
        {
            return Resultado<RacionDetalleDto>.Falla("Acceso denegado: Solo el Encargado de Crianza o Administrador puede modificar raciones.");
        }

        var registro = await _context.RegistrosAlimentacion
            .Include(r => r.Lote)
            .Include(r => r.InsumoAlimento)
            .Include(r => r.Estanque)
            .FirstOrDefaultAsync(r => r.Id == dto.Id);

        if (registro == null)
        {
            return Resultado<RacionDetalleDto>.Falla($"No se encontró la ración de alimentación #{dto.Id}.");
        }

        var nuevoInsumo = await _context.Insumos.FirstOrDefaultAsync(i => i.Id == dto.InsumoAlimentoId);
        if (nuevoInsumo == null || !nuevoInsumo.Activo)
        {
            return Resultado<RacionDetalleDto>.Falla("El insumo de alimento seleccionado no existe o está inactivo.");
        }

        var configuracion = await _context.ConfiguracionesGranja.FirstOrDefaultAsync();
        decimal equivalenteVasito = configuracion?.EquivalenteLibrasVasito ?? 0.08m;
        decimal librasPorQuintal = configuracion?.LibrasPorQuintal ?? 100.00m;

        decimal nuevasLibras;
        decimal? medidasVasitoAplicadas = null;
        decimal? equivalenteVasitoAplicado = null;

        if (dto.UsaMedidaVasito)
        {
            if (!dto.NumeroMedidasVasito.HasValue || dto.NumeroMedidasVasito.Value <= 0)
            {
                return Resultado<RacionDetalleDto>.Falla("El número de medidas (vasitos) debe ser mayor a cero.");
            }
            medidasVasitoAplicadas = Math.Round(dto.NumeroMedidasVasito.Value, 2);
            equivalenteVasitoAplicado = equivalenteVasito;
            nuevasLibras = Math.Round(medidasVasitoAplicadas.Value * equivalenteVasito, 2);
        }
        else
        {
            if (!dto.CantidadLibras.HasValue || dto.CantidadLibras.Value <= 0)
            {
                return Resultado<RacionDetalleDto>.Falla("Debe ingresar una cantidad válida en libras mayor a cero.");
            }
            nuevasLibras = Math.Round(dto.CantidadLibras.Value, 2);
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var insumoAnterior = registro.InsumoAlimento;
            decimal viejasLibras = registro.CantidadLibrasServidas;
            decimal viejoCosto = registro.CostoRacionImputado;

            if (insumoAnterior.Id == nuevoInsumo.Id)
            {
                decimal diferenciaLibras = nuevasLibras - viejasLibras;
                if (diferenciaLibras > 0)
                {
                    // Necesita más alimento: verificar stock disponible
                    if (nuevoInsumo.StockActualLibras < diferenciaLibras)
                    {
                        return Resultado<RacionDetalleDto>.Falla(
                            $"Existencias insuficientes: Se necesitan {diferenciaLibras:N2} lb adicionales pero solo quedan {nuevoInsumo.StockActualLibras:N2} lb disponibles en bodega.");
                    }
                    nuevoInsumo.StockActualLibras = Math.Round(nuevoInsumo.StockActualLibras - diferenciaLibras, 2);
                }
                else if (diferenciaLibras < 0)
                {
                    // Necesita menos alimento: devolver excedente a bodega
                    nuevoInsumo.StockActualLibras = Math.Round(nuevoInsumo.StockActualLibras + Math.Abs(diferenciaLibras), 2);
                }

                nuevoInsumo.StockActualQuintales = Math.Round(nuevoInsumo.StockActualLibras / librasPorQuintal, 2);
                nuevoInsumo.AlertaStockCriticoActiva = nuevoInsumo.StockActualLibras < nuevoInsumo.UmbralMinimoLibras;
                nuevoInsumo.FechaUltimaModificacion = DateTime.Now;

                decimal nuevoCosto = Math.Round(nuevasLibras * nuevoInsumo.CostoPromedioPorLibra, 2);
                decimal diferenciaCosto = nuevoCosto - viejoCosto;

                if (registro.Lote != null)
                {
                    registro.Lote.ConsumoAcumuladoAlimentoLibras = Math.Max(0.00m, Math.Round(registro.Lote.ConsumoAcumuladoAlimentoLibras + diferenciaLibras, 2));
                    registro.Lote.CostoAcumuladoAlimento = Math.Max(0.00m, Math.Round(registro.Lote.CostoAcumuladoAlimento + diferenciaCosto, 2));
                    registro.Lote.FechaUltimaModificacion = DateTime.Now;
                }

                registro.CostoRacionImputado = nuevoCosto;
            }
            else
            {
                // Insumo cambió: revertir completamente en el insumo anterior
                insumoAnterior.StockActualLibras = Math.Round(insumoAnterior.StockActualLibras + viejasLibras, 2);
                insumoAnterior.StockActualQuintales = Math.Round(insumoAnterior.StockActualLibras / librasPorQuintal, 2);
                insumoAnterior.AlertaStockCriticoActiva = insumoAnterior.StockActualLibras < insumoAnterior.UmbralMinimoLibras;
                insumoAnterior.FechaUltimaModificacion = DateTime.Now;

                // Descontar en el nuevo insumo
                if (nuevoInsumo.StockActualLibras < nuevasLibras)
                {
                    return Resultado<RacionDetalleDto>.Falla(
                        $"Existencias insuficientes en el nuevo insumo '{nuevoInsumo.NombreProducto}': Solo hay {nuevoInsumo.StockActualLibras:N2} lb disponibles.");
                }

                nuevoInsumo.StockActualLibras = Math.Round(nuevoInsumo.StockActualLibras - nuevasLibras, 2);
                nuevoInsumo.StockActualQuintales = Math.Round(nuevoInsumo.StockActualLibras / librasPorQuintal, 2);
                nuevoInsumo.AlertaStockCriticoActiva = nuevoInsumo.StockActualLibras < nuevoInsumo.UmbralMinimoLibras;
                nuevoInsumo.FechaUltimaModificacion = DateTime.Now;

                decimal nuevoCosto = Math.Round(nuevasLibras * nuevoInsumo.CostoPromedioPorLibra, 2);
                if (registro.Lote != null)
                {
                    registro.Lote.ConsumoAcumuladoAlimentoLibras = Math.Max(0.00m, Math.Round(registro.Lote.ConsumoAcumuladoAlimentoLibras - viejasLibras + nuevasLibras, 2));
                    registro.Lote.CostoAcumuladoAlimento = Math.Max(0.00m, Math.Round(registro.Lote.CostoAcumuladoAlimento - viejoCosto + nuevoCosto, 2));
                    registro.Lote.FechaUltimaModificacion = DateTime.Now;
                }

                registro.InsumoAlimentoId = nuevoInsumo.Id;
                registro.CostoRacionImputado = nuevoCosto;
            }

            // Actualizar campos de la ración
            TimeSpan nuevoHorario = ParsearHorario(dto.HorarioToma);
            DateTime nuevaFecha = dto.FechaAlimentacion != DateTime.MinValue ? dto.FechaAlimentacion : registro.FechaAlimentacion;

            registro.FechaAlimentacion = nuevaFecha;
            registro.HorarioToma = nuevoHorario;
            registro.CantidadLibrasServidas = nuevasLibras;
            registro.UsaMedidaVasito = dto.UsaMedidaVasito;
            registro.NumeroMedidasVasito = medidasVasitoAplicadas;
            registro.EquivalenteVasitoLibrasAplicado = equivalenteVasitoAplicado;
            registro.Observaciones = dto.Observaciones?.Trim();
            registro.FechaUltimaModificacion = DateTime.Now;

            await _context.SaveChangesAsync();

            // Auditoría
            var auditoria = new BitacoraAuditoria
            {
                FechaHoraEvento = DateTime.Now,
                UsuarioId = usuario.Id,
                RolUsuarioEnEvento = usuario.Rol,
                Modulo = ModuloAlimentacion,
                TipoOperacion = "ModificacionRacionAlimento",
                EntidadAfectada = nameof(RegistroAlimentacion),
                RegistroAfectadoId = registro.Id,
                DescripcionOperacion = $"Modificación de ración #{registro.Id} en {registro.Estanque?.Codigo ?? $"EST-{registro.EstanqueId}"}: Ajuste de {viejasLibras:N2} lb a {nuevasLibras:N2} lb. Horario: {nuevoHorario:hh\\:mm}.",
                ValoresNuevosJson = JsonSerializer.Serialize(new
                {
                    RegistroId = registro.Id,
                    LibrasAnteriores = viejasLibras,
                    LibrasNuevas = nuevasLibras,
                    StockRestanteLibras = nuevoInsumo.StockActualLibras,
                    ConsumoAcumuladoLoteLibras = registro.Lote?.ConsumoAcumuladoAlimentoLibras
                }),
                EsInalterable = true
            };

            _context.BitacorasAuditoria.Add(auditoria);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            var detalleDto = MapearARacionDetalle(registro);
            return Resultado<RacionDetalleDto>.Ok(detalleDto, $"Ración #{registro.Id} actualizada con éxito ({nuevasLibras:N2} lb). Inventario y consumo ajustados automáticamente.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error al actualizar la ración #{Id}", dto.Id);
            return Resultado<RacionDetalleDto>.Falla("No se pudo actualizar la ración de alimento. Ocurrió un error interno en la base de datos.");
        }
    }

    public async Task<Resultado> EliminarRacionAsync(int id, int usuarioId)
    {
        if (id <= 0)
        {
            return Resultado.Falla("El identificador de la ración debe ser mayor a 0.");
        }

        var usuario = await _context.Usuarios.FindAsync(usuarioId);
        if (usuario == null || !usuario.Activo)
        {
            return Resultado.Falla("Usuario no autorizado.");
        }

        bool esRolAutorizado = usuario.Rol.Contains("Crianza", StringComparison.OrdinalIgnoreCase) ||
                               usuario.Rol.Contains("Producción", StringComparison.OrdinalIgnoreCase) ||
                               usuario.Rol.Contains("Propietario", StringComparison.OrdinalIgnoreCase) ||
                               usuario.Rol.Contains("Administrador", StringComparison.OrdinalIgnoreCase);

        if (!esRolAutorizado)
        {
            return Resultado.Falla("Acceso denegado: Solo el Encargado de Crianza o Administrador puede anular raciones de alimento.");
        }

        var registro = await _context.RegistrosAlimentacion
            .Include(r => r.Lote)
            .Include(r => r.InsumoAlimento)
            .Include(r => r.Estanque)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (registro == null)
        {
            return Resultado.Falla($"No se encontró la ración de alimentación #{id} o ya fue eliminada previamente.");
        }

        var configuracion = await _context.ConfiguracionesGranja.FirstOrDefaultAsync();
        decimal librasPorQuintal = configuracion?.LibrasPorQuintal ?? 100.00m;

        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            decimal librasDevueltas = registro.CantidadLibrasServidas;
            decimal costoRevertido = registro.CostoRacionImputado;

            // 1. Reintegrar stock al Insumo en almacén
            if (registro.InsumoAlimento != null)
            {
                registro.InsumoAlimento.StockActualLibras = Math.Round(registro.InsumoAlimento.StockActualLibras + librasDevueltas, 2);
                registro.InsumoAlimento.StockActualQuintales = Math.Round(registro.InsumoAlimento.StockActualLibras / librasPorQuintal, 2);
                registro.InsumoAlimento.AlertaStockCriticoActiva = registro.InsumoAlimento.StockActualLibras < registro.InsumoAlimento.UmbralMinimoLibras;
                registro.InsumoAlimento.FechaUltimaModificacion = DateTime.Now;
                registro.InsumoAlimento.Sincronizado = false;
            }

            // 2. Descontar del consumo acumulado del Lote
            if (registro.Lote != null)
            {
                registro.Lote.ConsumoAcumuladoAlimentoLibras = Math.Max(0.00m, Math.Round(registro.Lote.ConsumoAcumuladoAlimentoLibras - librasDevueltas, 2));
                registro.Lote.CostoAcumuladoAlimento = Math.Max(0.00m, Math.Round(registro.Lote.CostoAcumuladoAlimento - costoRevertido, 2));
                registro.Lote.FechaUltimaModificacion = DateTime.Now;
                registro.Lote.Sincronizado = false;
            }

            // 3. Eliminar el registro
            _context.RegistrosAlimentacion.Remove(registro);
            await _context.SaveChangesAsync();

            // 4. Registro en Bitácora de Auditoría
            var auditoria = new BitacoraAuditoria
            {
                FechaHoraEvento = DateTime.Now,
                UsuarioId = usuario.Id,
                RolUsuarioEnEvento = usuario.Rol,
                Modulo = ModuloAlimentacion,
                TipoOperacion = "AnulacionRacionAlimento",
                EntidadAfectada = nameof(RegistroAlimentacion),
                RegistroAfectadoId = id,
                DescripcionOperacion = $"Anulación de ración #{id} en estanque {registro.Estanque?.Codigo ?? $"EST-{registro.EstanqueId}"}. Se reintegraron {librasDevueltas:N2} lb de '{registro.InsumoAlimento?.NombreProducto}' al inventario de almacén.",
                ValoresNuevosJson = JsonSerializer.Serialize(new
                {
                    RegistroId = id,
                    LibrasReintegradas = librasDevueltas,
                    CostoRevertidoRD = costoRevertido,
                    StockActualLibras = registro.InsumoAlimento?.StockActualLibras,
                    ConsumoAcumuladoLoteLibras = registro.Lote?.ConsumoAcumuladoAlimentoLibras
                }),
                EsInalterable = true
            };

            _context.BitacorasAuditoria.Add(auditoria);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return Resultado.Ok($"Ración #{id} eliminada con éxito. Se reintegraron {librasDevueltas:N2} lb al almacén y se ajustó el acumulado del lote.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error al eliminar la ración de alimentación #{Id}", id);
            return Resultado.Falla("No se pudo eliminar la ración de alimento. Ocurrió un error interno en la base de datos.");
        }
    }

    /// <summary>
    /// Determina la etapa técnica, el tipo de alimento y la dosis recomendada según los días transcurridos desde la siembra (RN-04).
    /// </summary>
    public static (string Etapa, string TipoAlimentoRequerido, decimal RacionSugerida, bool AplicaVasito) DeterminarPautaSegunEdad(int diasEdad)
        => PautaDosificacionEtapa.DeterminarPautaSegunEdad(diasEdad);

    private static TimeSpan ParsearHorario(string horarioStr)
    {
        if (string.IsNullOrWhiteSpace(horarioStr))
        {
            return DateTime.Now.TimeOfDay;
        }

        if (TimeSpan.TryParse(horarioStr.Trim(), out var ts))
        {
            return ts;
        }

        if (DateTime.TryParse(horarioStr.Trim(), out var dt))
        {
            return dt.TimeOfDay;
        }

        return DateTime.Now.TimeOfDay;
    }

    private static RacionDetalleDto MapearARacionDetalle(RegistroAlimentacion r)
    {
        return new RacionDetalleDto
        {
            Id = r.Id,
            FechaAlimentacion = r.FechaAlimentacion,
            HorarioToma = r.HorarioToma.ToString(@"hh\:mm"),
            EstanqueId = r.EstanqueId,
            CodigoEstanque = r.Estanque?.Codigo ?? $"EST-{r.EstanqueId:00}",
            NombreEstanque = r.Estanque?.Nombre ?? $"Estanque #{r.EstanqueId}",
            LoteId = r.LoteId,
            CodigoLote = r.Lote?.CodigoLote ?? $"LOT-{r.LoteId}",
            DiasEdadLote = r.DiasEdadLote,
            EtapaAlimentacion = r.EtapaAlimentacion,
            InsumoAlimentoId = r.InsumoAlimentoId,
            CodigoInsumo = r.InsumoAlimento?.Codigo ?? string.Empty,
            NombreAlimento = r.InsumoAlimento?.NombreProducto ?? string.Empty,
            UsaMedidaVasito = r.UsaMedidaVasito,
            NumeroMedidasVasito = r.NumeroMedidasVasito,
            EquivalenteVasitoLibrasAplicado = r.EquivalenteVasitoLibrasAplicado,
            RacionSugeridaLibras = r.RacionSugeridaLibras,
            CantidadLibrasServidas = r.CantidadLibrasServidas,
            CostoRacionImputado = r.CostoRacionImputado,
            StockRestanteAlmacenLibras = r.InsumoAlimento?.StockActualLibras ?? 0.00m,
            StockRestanteAlmacenQuintales = r.InsumoAlimento?.StockActualQuintales ?? 0.00m,
            AlertaStockCriticoActiva = r.InsumoAlimento?.AlertaStockCriticoActiva ?? false,
            ConsumoAcumuladoLoteLibras = r.Lote?.ConsumoAcumuladoAlimentoLibras ?? 0.00m,
            Observaciones = r.Observaciones,
            NombreOperario = r.UsuarioOperario?.NombreCompleto ?? string.Empty
        };
    }
}
