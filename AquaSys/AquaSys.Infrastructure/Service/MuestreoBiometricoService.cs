using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;
using AquaSys.Aplication.Contracts.Services;
using AquaSys.Aplication.Utilities.Mappers;
using AquaSys.Domain.Entities;
using AquaSys.Domain.Exceptions;
using AquaSys.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AquaSys.Infrastructure.Services;

/// <summary>
/// Implementación del servicio de aplicación para el registro y monitoreo de muestreos biométricos (HU-07, RN-07).
/// Controla la evaluación de rangos comerciales (0.50 a 1.25 lb), avisos de peso insuficiente/rechazo,
/// evolución histórica y garantía de población viva intacta (peces devueltos vivos al agua).
/// </summary>
public class MuestreoBiometricoService : IMuestreoBiometricoService
{
    private const string EstadoEnCria = "En cría";
    private const string EstadoLoteCerrado = "Cosechado / Cerrado";

    private readonly AquaSysDbContext _context;
    private readonly ILogger<MuestreoBiometricoService> _logger;

    public MuestreoBiometricoService(AquaSysDbContext context, ILogger<MuestreoBiometricoService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// HU-07: Registra el pesaje de una muestra de peces vivos, calcula el peso promedio unitario,
    /// evalúa el rango comercial y registra la auditoría inalterable en una transacción atómica.
    /// </summary>
    public async Task<Resultado<MuestreoBiometricoDetalleDto>> RegistrarMuestreoAsync(RegistrarMuestreoBiometricoDto dto)
    {
        try
        {
            var errores = new List<string>();

            // 1. Control de autorización por roles (RN-10 / RNF-03)
            var usuario = await _context.Usuarios.FindAsync(dto.UsuarioId);
            if (usuario == null || !usuario.Activo)
            {
                errores.Add("El usuario especificado no existe o está inactivo en el sistema.");
                return Resultado<MuestreoBiometricoDetalleDto>.NoAutorizado("Usuario no autorizado.");
            }

            bool esRolAutorizado = usuario.Rol.Contains("Crianza", StringComparison.OrdinalIgnoreCase) ||
                                   usuario.Rol.Contains("Producción", StringComparison.OrdinalIgnoreCase) ||
                                   usuario.Rol.Contains("Propietario", StringComparison.OrdinalIgnoreCase) ||
                                   usuario.Rol.Contains("Administrador", StringComparison.OrdinalIgnoreCase);

            if (!esRolAutorizado)
            {
                errores.Add($"El rol '{usuario.Rol}' no tiene permisos para registrar muestreos biométricos. Solo 'Encargado de Crianza' y 'Propietario / Administrador' están autorizados.");
                return Resultado<MuestreoBiometricoDetalleDto>.NoAutorizado("Acceso denegado: Rol no autorizado.");
            }

            // 2. Validación obligatoria del estanque (HU-07 / Dependencia HU-01)
            if (dto.EstanqueId <= 0)
            {
                errores.Add("Debe seleccionar un identificador de estanque válido.");
                return Resultado<MuestreoBiometricoDetalleDto>.Falla("Identificador de estanque no válido.", errores, 400, "RN-07");
            }

            var estanque = await _context.Estanques.FirstOrDefaultAsync(e => e.Id == dto.EstanqueId);
            if (estanque == null)
            {
                return Resultado<MuestreoBiometricoDetalleDto>.NoEncontrado(MensajesDominio.EstanqueNoEncontrado(dto.EstanqueId));
            }

            if (!estanque.Estado.Equals(EstadoEnCria, StringComparison.OrdinalIgnoreCase))
            {
                errores.Add($"El estanque {estanque.Nombre} ({estanque.Codigo}) está en estado '{estanque.Estado}'. Solo se admiten muestreos en estanques con estado '{EstadoEnCria}'.");
                return Resultado<MuestreoBiometricoDetalleDto>.Falla(
                    $"El estanque {estanque.Codigo} no está en estado '{EstadoEnCria}'. Estado actual: '{estanque.Estado}'.",
                    errores, 400, "RN-07");
            }

            // 3. Validación de lote activo en cría en el estanque (HU-07 / HU-02)
            var lote = await _context.Lotes
                .Where(l => l.EstanqueId == dto.EstanqueId && l.EstadoLote != EstadoLoteCerrado)
                .OrderByDescending(l => l.FechaSiembra)
                .FirstOrDefaultAsync();

            if (lote == null)
            {
                errores.Add(MensajesDominio.EstanqueSinLoteParaMuestreo(estanque.Codigo));
                return Resultado<MuestreoBiometricoDetalleDto>.Falla(
                    MensajesDominio.EstanqueSinLoteParaMuestreo(estanque.Codigo),
                    errores, 400, "RN-07");
            }

            if (dto.LoteId.HasValue && dto.LoteId.Value != lote.Id)
            {
                errores.Add($"El lote #{dto.LoteId.Value} no corresponde al lote activo actual ({lote.CodigoLote}) del estanque {estanque.Codigo}.");
                return Resultado<MuestreoBiometricoDetalleDto>.Falla(
                    $"El lote especificado no coincide con el lote activo del estanque {estanque.Codigo}.",
                    errores, 400, "RN-07");
            }

            // 4. Validación de datos de la muestra (RN-07, RN-10)
            if (dto.NumeroPecesMuestra <= 0)
            {
                errores.Add(MensajesDominio.MuestraPecesInvalida);
            }

            if (dto.PesoConjuntoMuestraLibras <= 0)
            {
                errores.Add(MensajesDominio.PesoConjuntoInvalido);
            }

            int poblacionDisponible = lote.PoblacionActualEstimada > 0 ? lote.PoblacionActualEstimada : lote.CantidadAlevinesSembrados;
            if (dto.NumeroPecesMuestra > poblacionDisponible)
            {
                errores.Add(MensajesDominio.MuestraSuperaPoblacion(dto.NumeroPecesMuestra, poblacionDisponible));
            }

            if (errores.Count > 0)
            {
                string mensajeError = errores.Count == 1 ? errores[0] : $"Se encontraron {errores.Count} errores en la solicitud de muestreo.";
                return Resultado<MuestreoBiometricoDetalleDto>.Falla(mensajeError, errores, 400, "RN-07");
            }

            // 5. Cálculo biométrico y evaluación de evolución respecto al muestreo anterior (Escenario 1 y 3)
            int diasEdad = lote.CalcularDiasEdad(dto.FechaMuestreo);
            decimal pesoPromedioCalculado = MuestreoBiometrico.CalcularPesoPromedio(dto.NumeroPecesMuestra, dto.PesoConjuntoMuestraLibras);

            var ultimoMuestreo = await _context.MuestreosBiometricos
                .Where(m => m.LoteId == lote.Id && m.FechaMuestreo <= dto.FechaMuestreo)
                .OrderByDescending(m => m.FechaMuestreo)
                .ThenByDescending(m => m.Id)
                .FirstOrDefaultAsync();

            var nuevoMuestreo = new MuestreoBiometrico
            {
                EstanqueId = estanque.Id,
                LoteId = lote.Id,
                FechaMuestreo = dto.FechaMuestreo,
                DiasEdadLote = diasEdad,
                Observaciones = dto.Observaciones,
                UsuarioOperarioId = usuario.Id,
                FechaCreacion = DateTime.Now,
                Sincronizado = false
            };

            nuevoMuestreo.EstablecerCalculosBiometricos(
                dto.NumeroPecesMuestra,
                dto.PesoConjuntoMuestraLibras,
                ultimoMuestreo?.PesoPromedioUnitarioLibras);

            // 6. Transacción atómica: Guardado del muestreo + Registro de Auditoría (RNF-04, RNF-05, RNF-06)
            // REGLA CRÍTICA: NO se descuenta población (peces devueltos vivos al agua).
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                _context.MuestreosBiometricos.Add(nuevoMuestreo);
                await _context.SaveChangesAsync();

                string clasificacion = AquaSysMapperExtensions.ObtenerClasificacionComercial(nuevoMuestreo.PesoPromedioUnitarioLibras);
                string evaluacion = AquaSysMapperExtensions.ObtenerMensajeEvaluacion(nuevoMuestreo.PesoPromedioUnitarioLibras);

                var auditoria = new BitacoraAuditoria
                {
                    FechaHoraEvento = DateTime.Now,
                    UsuarioId = usuario.Id,
                    RolUsuarioEnEvento = usuario.Rol,
                    Modulo = "Biometría y Crecimiento",
                    TipoOperacion = "RegistroMuestreoBiometrico",
                    EntidadAfectada = nameof(MuestreoBiometrico),
                    RegistroAfectadoId = nuevoMuestreo.Id,
                    DescripcionOperacion = $"Muestreo biométrico en {estanque.Codigo} (Lote '{lote.CodigoLote}'): Muestra de {dto.NumeroPecesMuestra:N0} peces con {dto.PesoConjuntoMuestraLibras:N2} lb. Promedio: {nuevoMuestreo.PesoPromedioUnitarioLibras:N2} lb/pez. Clasificación: {clasificacion}. Población viva intacta: {poblacionDisponible:N0} peces.",
                    ValoresNuevosJson = JsonSerializer.Serialize(new
                    {
                        MuestreoId = nuevoMuestreo.Id,
                        Estanque = estanque.Codigo,
                        Lote = lote.CodigoLote,
                        NumeroPecesMuestra = dto.NumeroPecesMuestra,
                        PesoConjuntoLibras = dto.PesoConjuntoMuestraLibras,
                        PesoPromedioUnitarioLibras = nuevoMuestreo.PesoPromedioUnitarioLibras,
                        DentroRangoComercialOptimo = nuevoMuestreo.DentroRangoComercialOptimo,
                        AlertaPesoInsuficiente = nuevoMuestreo.AlertaPesoInsuficiente,
                        GananciaPesoRespectoAnteriorLb = nuevoMuestreo.GananciaPesoRespectoAnteriorLb,
                        PecesDevueltosVivosAlAgua = true,
                        PoblacionLoteMantenida = poblacionDisponible
                    }),
                    EsInalterable = true
                };

                _context.BitacorasAuditoria.Add(auditoria);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                nuevoMuestreo.Estanque = estanque;
                nuevoMuestreo.Lote = lote;
                nuevoMuestreo.UsuarioOperario = usuario;

                var detalleDto = nuevoMuestreo.ToDetalleDto(poblacionDisponible);

                string mensajeExito = nuevoMuestreo.AlertaPesoInsuficiente
                    ? $"Muestreo registrado con éxito (Promedio: {nuevoMuestreo.PesoPromedioUnitarioLibras:N2} lb). {evaluacion}"
                    : $"Muestreo biométrico registrado exitosamente. Promedio: {nuevoMuestreo.PesoPromedioUnitarioLibras:N2} lb/pez ({clasificacion}). Peces devueltos vivos al agua.";

                return Resultado<MuestreoBiometricoDetalleDto>.Creado(detalleDto, mensajeExito);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error de concurrencia al registrar muestreo biométrico en estanque #{EstanqueId}", dto.EstanqueId);
                return Resultado<MuestreoBiometricoDetalleDto>.Falla(
                    "Los datos del estanque fueron modificados por otro usuario. Intente registrar el muestreo nuevamente.",
                    new() { "Conflicto de concurrencia al persistir el muestreo biométrico en el servidor." },
                    409);
            }
            catch (DbUpdateException ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error de clave foránea o restricción al registrar muestreo en estanque #{EstanqueId}", dto.EstanqueId);
                return Resultado<MuestreoBiometricoDetalleDto>.Falla(
                    "No se pudo vincular el muestreo con el estanque o lote seleccionado. Verifique que el lote esté activo en cría.",
                    new() { "No se pudo vincular el registro con el estanque o lote seleccionado." },
                    400);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error crítico al registrar muestreo biométrico en estanque #{EstanqueId}", dto.EstanqueId);
                return Resultado<MuestreoBiometricoDetalleDto>.Falla(
                    "Ocurrió un inconveniente al registrar el muestreo biométrico. La operación fue cancelada de forma segura.",
                    new() { "Inconveniente al procesar el pesaje biométrico en el servidor." },
                    500);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error no controlado durante la preparación del muestreo biométrico.");
            return Resultado<MuestreoBiometricoDetalleDto>.Falla(
                "Ocurrió un inconveniente al validar los datos del muestreo biométrico. Intente nuevamente.",
                new() { "Inconveniente al procesar la solicitud en el servidor." },
                500);
        }
    }

    /// <summary>
    /// HU-07: Consulta el historial de muestreos biométricos con filtros opcionales por estanque, lote o rango de fechas.
    /// Valida la existencia del estanque o lote si son especificados, e informa adecuadamente si no hay registros.
    /// </summary>
    public async Task<Resultado<List<MuestreoBiometricoDetalleDto>>> ObtenerHistorialAsync(
        int? estanqueId = null,
        int? loteId = null,
        DateTime? fechaInicio = null,
        DateTime? fechaFin = null)
    {
        try
        {
            // Validación previa de estanque si se envía en el filtro
            if (estanqueId.HasValue && estanqueId.Value > 0)
            {
                bool existeEstanque = await _context.Estanques.AnyAsync(e => e.Id == estanqueId.Value);
                if (!existeEstanque)
                {
                    return Resultado<List<MuestreoBiometricoDetalleDto>>.NoEncontrado(
                        MensajesDominio.EstanqueNoEncontrado(estanqueId.Value));
                }
            }

            // Validación previa de lote si se envía en el filtro
            if (loteId.HasValue && loteId.Value > 0)
            {
                bool existeLote = await _context.Lotes.AnyAsync(l => l.Id == loteId.Value);
                if (!existeLote)
                {
                    return Resultado<List<MuestreoBiometricoDetalleDto>>.NoEncontrado(
                        $"El lote #{loteId.Value} no existe en los registros de la piscigranja.");
                }
            }

            var query = _context.MuestreosBiometricos
                .Include(m => m.Estanque)
                .Include(m => m.Lote)
                .Include(m => m.UsuarioOperario)
                .AsQueryable();

            if (estanqueId.HasValue && estanqueId.Value > 0)
            {
                query = query.Where(m => m.EstanqueId == estanqueId.Value);
            }

            if (loteId.HasValue && loteId.Value > 0)
            {
                query = query.Where(m => m.LoteId == loteId.Value);
            }

            if (fechaInicio.HasValue)
            {
                query = query.Where(m => m.FechaMuestreo >= fechaInicio.Value);
            }

            if (fechaFin.HasValue)
            {
                query = query.Where(m => m.FechaMuestreo <= fechaFin.Value);
            }

            var registros = await query
                .OrderByDescending(m => m.FechaMuestreo)
                .ThenByDescending(m => m.Id)
                .ToListAsync();

            var listaDto = registros.Select(m => m.ToDetalleDto()).ToList();

            if (listaDto.Count == 0)
            {
                return Resultado<List<MuestreoBiometricoDetalleDto>>.Ok(
                    listaDto,
                    "No se obtuvieron muestreos biométricos.");
            }

            string mensaje = listaDto.Count == 1
                ? "Se obtuvo 1 registro de muestreo biométrico."
                : $"Se obtuvieron {listaDto.Count} registros de muestreo biométrico.";

            return Resultado<List<MuestreoBiometricoDetalleDto>>.Ok(listaDto, mensaje);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar historial de muestreos biométricos.");
            return Resultado<List<MuestreoBiometricoDetalleDto>>.Falla(
                "Ocurrió un inconveniente al consultar el historial de muestreos en el servidor.",
                new() { "Inconveniente al recuperar los datos de biometría." },
                500);
        }
    }

    /// <summary>
    /// HU-07: Obtiene el detalle de un muestreo específico por su ID.
    /// </summary>
    public async Task<Resultado<MuestreoBiometricoDetalleDto>> ObtenerPorIdAsync(int id)
    {
        try
        {
            var muestreo = await _context.MuestreosBiometricos
                .Include(m => m.Estanque)
                .Include(m => m.Lote)
                .Include(m => m.UsuarioOperario)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (muestreo == null)
            {
                return Resultado<MuestreoBiometricoDetalleDto>.NoEncontrado($"El muestreo biométrico #{id} no existe en los registros de la granja.");
            }

            return Resultado<MuestreoBiometricoDetalleDto>.Ok(
                muestreo.ToDetalleDto(),
                "Detalle de muestreo biométrico obtenido exitosamente.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar el muestreo biométrico #{Id}", id);
            return Resultado<MuestreoBiometricoDetalleDto>.Falla(
                "Ocurrió un inconveniente al consultar el muestreo en el almacenamiento local.",
                new() { "Error interno al recuperar el registro de biometría." },
                500);
        }
    }

    /// <summary>
    /// HU-07 Escenario 3: Consulta la evolución cronológica y ganancia acumulada de peso del lote activo de un estanque.
    /// </summary>
    public async Task<Resultado<HistorialMuestreoLoteDto>> ObtenerEvolucionPorEstanqueAsync(int estanqueId)
    {
        try
        {
            var estanque = await _context.Estanques.FirstOrDefaultAsync(e => e.Id == estanqueId);
            if (estanque == null)
            {
                return Resultado<HistorialMuestreoLoteDto>.NoEncontrado(MensajesDominio.EstanqueNoEncontrado(estanqueId));
            }

            var lote = await _context.Lotes
                .Where(l => l.EstanqueId == estanqueId && l.EstadoLote != EstadoLoteCerrado)
                .OrderByDescending(l => l.FechaSiembra)
                .FirstOrDefaultAsync();

            if (lote == null)
            {
                return Resultado<HistorialMuestreoLoteDto>.Falla(
                    MensajesDominio.EstanqueSinLoteParaMuestreo(estanque.Codigo),
                    new() { MensajesDominio.EstanqueSinLoteParaMuestreo(estanque.Codigo) },
                    404);
            }

            return await ObtenerEvolucionPorLoteInternoAsync(lote, estanque);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar evolución biométrica del estanque #{EstanqueId}", estanqueId);
            return Resultado<HistorialMuestreoLoteDto>.Falla(
                "Ocurrió un inconveniente al consultar la evolución del estanque en el almacenamiento local.",
                new() { "Error interno al procesar la curva de crecimiento del estanque." },
                500);
        }
    }

    /// <summary>
    /// HU-07 Escenario 3: Consulta la evolución cronológica y ganancia acumulada de peso de un lote específico.
    /// </summary>
    public async Task<Resultado<HistorialMuestreoLoteDto>> ObtenerEvolucionPorLoteAsync(int loteId)
    {
        try
        {
            var lote = await _context.Lotes
                .Include(l => l.Estanque)
                .FirstOrDefaultAsync(l => l.Id == loteId);

            if (lote == null)
            {
                return Resultado<HistorialMuestreoLoteDto>.NoEncontrado($"El lote #{loteId} no existe en los registros de la granja.");
            }

            return await ObtenerEvolucionPorLoteInternoAsync(lote, lote.Estanque);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar evolución biométrica del lote #{LoteId}", loteId);
            return Resultado<HistorialMuestreoLoteDto>.Falla(
                "Ocurrió un inconveniente al consultar la evolución del lote en el almacenamiento local.",
                new() { "Error interno al procesar la curva de crecimiento del lote." },
                500);
        }
    }

    private async Task<Resultado<HistorialMuestreoLoteDto>> ObtenerEvolucionPorLoteInternoAsync(Lote lote, Estanque estanque)
    {
        var muestreos = await _context.MuestreosBiometricos
            .Include(m => m.Estanque)
            .Include(m => m.Lote)
            .Include(m => m.UsuarioOperario)
            .Where(m => m.LoteId == lote.Id)
            .OrderBy(m => m.FechaMuestreo)
            .ThenBy(m => m.Id)
            .ToListAsync();

        var listaDto = muestreos.Select(m => m.ToDetalleDto(lote.PoblacionActualEstimada)).ToList();

        decimal? ultimoPeso = listaDto.LastOrDefault()?.PesoPromedioUnitarioLibras;
        decimal? primerPeso = listaDto.FirstOrDefault()?.PesoPromedioUnitarioLibras;
        decimal? gananciaTotal = (ultimoPeso.HasValue && primerPeso.HasValue)
            ? Math.Round(ultimoPeso.Value - primerPeso.Value, 2)
            : null;

        bool enRangoOptimo = ultimoPeso.HasValue &&
                             ultimoPeso.Value >= MuestreoBiometrico.PesoComercialMinimoLb &&
                             ultimoPeso.Value <= MuestreoBiometrico.PesoComercialMaximoLb;

        string clasificacionActual = ultimoPeso.HasValue
            ? AquaSysMapperExtensions.ObtenerClasificacionComercial(ultimoPeso.Value)
            : "Sin muestreos registrados aún";

        var resumen = new HistorialMuestreoLoteDto
        {
            LoteId = lote.Id,
            CodigoLote = lote.CodigoLote,
            EstanqueId = estanque.Id,
            CodigoEstanque = estanque.Codigo,
            TotalMuestreosRealizados = listaDto.Count,
            UltimoPesoPromedioLb = ultimoPeso,
            GananciaTotalAcumuladaLb = gananciaTotal,
            DentroRangoComercialOptimo = enRangoOptimo,
            ClasificacionActual = clasificacionActual,
            Muestreos = listaDto
        };

        return Resultado<HistorialMuestreoLoteDto>.Ok(
            resumen,
            $"Evolución biométrica del lote '{lote.CodigoLote}' obtenida con {listaDto.Count} muestreos registrados.");
    }
}
