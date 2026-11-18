using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;
using AquaSys.Aplication.Services;
using AquaSys.Domain.Entities;
using AquaSys.Domain.Exceptions;
using AquaSys.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AquaSys.Infrastructure.Services;

/// <summary>
/// Implementación del servicio de aplicación para el control de aplicaciones sanitarias y desparasitantes (HU-06, RN-06).
/// Maneja transacciones atómicas para descontar el insumo del almacén (RN-05) e imputar el costo sanitario al lote activo.
/// </summary>
public class SanidadService : ISanidadService
{
    private const string ModuloSanidad = "Control Sanitario";
    private const string EstadoLoteCerrado = "Cosechado / Cerrado";

    private readonly AquaSysDbContext _context;
    private readonly ILogger<SanidadService> _logger;

    public SanidadService(AquaSysDbContext context, ILogger<SanidadService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// HU-06: Registra una aplicación sanitaria de desparasitante disuelto directamente en el agua.
    /// Descuenta la dosis de las existencias del almacén en libras y suma el costo al lote en cría.
    /// </summary>
    public async Task<Resultado<AplicacionSanitariaDetalleDto>> RegistrarAplicacionAsync(RegistrarAplicacionSanitariaDto dto)
    {
        var errores = new List<string>();

        // 1. Validación de usuario y autorización por roles (RN-10 / RNF-03)
        var usuario = await _context.Usuarios.FindAsync(dto.UsuarioId);
        if (usuario == null || !usuario.Activo)
        {
            errores.Add("El usuario especificado no existe o está inactivo en el sistema.");
            return Resultado<AplicacionSanitariaDetalleDto>.NoAutorizado("Usuario no autorizado.");
        }

        bool esRolAutorizado = usuario.Rol.Contains("Crianza", StringComparison.OrdinalIgnoreCase) ||
                               usuario.Rol.Contains("Producción", StringComparison.OrdinalIgnoreCase) ||
                               usuario.Rol.Contains("Propietario", StringComparison.OrdinalIgnoreCase) ||
                               usuario.Rol.Contains("Administrador", StringComparison.OrdinalIgnoreCase);

        if (!esRolAutorizado)
        {
            errores.Add($"El rol '{usuario.Rol}' no tiene permisos para registrar aplicaciones sanitarias. Solo 'Encargado de Crianza' y 'Propietario / Administrador' están autorizados.");
            return Resultado<AplicacionSanitariaDetalleDto>.NoAutorizado("Acceso denegado: Rol no autorizado.");
        }

        // 2. Validación obligatoria del estanque (HU-06 Escenario 2)
        if (dto.EstanqueId <= 0)
        {
            errores.Add(MensajesDominio.EstanqueAfectadoObligatorio);
            return Resultado<AplicacionSanitariaDetalleDto>.Falla(MensajesDominio.EstanqueAfectadoObligatorio, errores, 400, "RN-06");
        }

        var estanque = await _context.Estanques.FirstOrDefaultAsync(e => e.Id == dto.EstanqueId);
        if (estanque == null)
        {
            return Resultado<AplicacionSanitariaDetalleDto>.NoEncontrado(MensajesDominio.EstanqueNoEncontrado(dto.EstanqueId));
        }

        // 3. Validación de lote activo en cría
        var lote = await _context.Lotes
            .Where(l => l.EstanqueId == dto.EstanqueId && l.EstadoLote != EstadoLoteCerrado)
            .OrderByDescending(l => l.FechaSiembra)
            .FirstOrDefaultAsync();

        if (lote == null)
        {
            errores.Add(MensajesDominio.EstanqueSinLoteEnCria(estanque.Codigo));
            return Resultado<AplicacionSanitariaDetalleDto>.Falla(
                MensajesDominio.EstanqueSinLoteEnCria(estanque.Codigo), errores, 400, "RN-06");
        }

        // 4. Validación obligatoria del síntoma observado (HU-06 Escenario 2)
        if (string.IsNullOrWhiteSpace(dto.SintomaObservado))
        {
            errores.Add(MensajesDominio.SintomaObservadoObligatorio);
            return Resultado<AplicacionSanitariaDetalleDto>.Falla(MensajesDominio.SintomaObservadoObligatorio, errores, 400, "RN-06");
        }

        // 5. Validación de la dosis
        if (dto.DosisAplicada <= 0)
        {
            errores.Add(MensajesDominio.DosisSanitariaInvalida);
            return Resultado<AplicacionSanitariaDetalleDto>.Falla(MensajesDominio.DosisSanitariaInvalida, errores, 400, "RN-06");
        }

        // 6. Validación de insumo sanitario
        if (dto.InsumoSanitarioId <= 0)
        {
            errores.Add("Debe seleccionar un insumo sanitario válido.");
            return Resultado<AplicacionSanitariaDetalleDto>.Falla("Insumo sanitario inválido.", errores, 400);
        }

        var insumo = await _context.Insumos.FirstOrDefaultAsync(i => i.Id == dto.InsumoSanitarioId && i.Activo);
        if (insumo == null)
        {
            return Resultado<AplicacionSanitariaDetalleDto>.NoEncontrado(MensajesDominio.InsumoNoEncontrado(dto.InsumoSanitarioId));
        }

        bool esSanitario = insumo.Categoria.Contains("Sanitario", StringComparison.OrdinalIgnoreCase) ||
                           insumo.Categoria.Contains("Desparasitante", StringComparison.OrdinalIgnoreCase);

        if (!esSanitario)
        {
            errores.Add(MensajesDominio.InsumoNoSanitario(insumo.NombreProducto));
            return Resultado<AplicacionSanitariaDetalleDto>.Falla(MensajesDominio.InsumoNoSanitario(insumo.NombreProducto), errores, 400, "RN-06");
        }

        // 7. Validación de existencias en almacén (RN-05)
        if (insumo.StockActualLibras < dto.DosisAplicada)
        {
            string msgStock = MensajesDominio.StockInsuficiente(insumo.NombreProducto, dto.DosisAplicada, insumo.StockActualLibras);
            errores.Add(msgStock);
            return Resultado<AplicacionSanitariaDetalleDto>.Falla(msgStock, errores, 400, "RN-05");
        }

        // 8. Transacción atómica de registro, descuento de almacén y afectación de costos
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // Descontar del almacén en libras y quintales
            insumo.StockActualLibras -= dto.DosisAplicada;
            insumo.StockActualQuintales = Math.Round(insumo.StockActualLibras / 100m, 2);
            insumo.AlertaStockCriticoActiva = insumo.StockActualLibras < insumo.UmbralMinimoLibras;

            // Cálculo de costo imputado al lote
            decimal costoPorLibra = insumo.CostoPromedioPorLibra > 0 
                ? insumo.CostoPromedioPorLibra 
                : (insumo.CostoReferenciaQuintal > 0 ? insumo.CostoReferenciaQuintal / 100m : 36.00m);
            decimal costoImputado = Math.Round(dto.DosisAplicada * costoPorLibra, 2);

            // Imputar costo al lote en cría
            lote.CostoAcumuladoSanitario += costoImputado;

            // Crear entidad de aplicación sanitaria
            var aplicacion = new AplicacionSanitaria
            {
                EstanqueId = estanque.Id,
                LoteId = lote.Id,
                InsumoSanitarioId = insumo.Id,
                FechaHoraAplicacion = dto.FechaHoraAplicacion,
                TipoAnomaliaDetectada = dto.TipoAnomaliaDetectada,
                SintomaObservado = dto.SintomaObservado.Trim(),
                DosisAplicada = dto.DosisAplicada,
                UnidadMedida = string.IsNullOrWhiteSpace(dto.UnidadMedida) ? "Libras" : dto.UnidadMedida,
                MetodoAplicacion = string.IsNullOrWhiteSpace(dto.MetodoAplicacion) ? "Disuelto directamente en el agua del estanque" : dto.MetodoAplicacion,
                CostoTratamientoImputado = costoImputado,
                Observaciones = dto.Observaciones?.Trim(),
                UsuarioOperarioId = usuario.Id,
                Activo = true,
                FechaCreacion = DateTime.Now
            };

            _context.AplicacionesSanitarias.Add(aplicacion);

            // Registro inmutable en bitácora de auditoría (RNF-06)
            var auditoria = new BitacoraAuditoria
            {
                FechaHoraEvento = DateTime.Now,
                UsuarioId = usuario.Id,
                Modulo = ModuloSanidad,
                Accion = "Registro de Tratamiento Sanitario",
                EntidadAfectada = "AplicacionSanitaria",
                DetalleOperacion = $"Aplicación de {dto.DosisAplicada:N2} lb de '{insumo.NombreProducto}' en {estanque.Nombre} ({lote.CodigoLote}). Anomalía: {dto.TipoAnomaliaDetectada}. Síntoma: {dto.SintomaObservado}. Costo: RD${costoImputado:N2}.",
                Exitoso = true,
                TipoOperacion = "Inserción",
                DescripcionOperacion = "Tratamiento sanitario con descuento en almacén"
            };

            _context.BitacorasAuditoria.Add(auditoria);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            var detalleDto = new AplicacionSanitariaDetalleDto
            {
                Id = aplicacion.Id,
                FechaHoraAplicacion = aplicacion.FechaHoraAplicacion,
                EstanqueId = estanque.Id,
                CodigoEstanque = estanque.Codigo,
                NombreEstanque = estanque.Nombre,
                LoteId = lote.Id,
                CodigoLote = lote.CodigoLote,
                InsumoSanitarioId = insumo.Id,
                CodigoInsumo = insumo.Codigo,
                NombreInsumo = insumo.NombreProducto,
                TipoAnomaliaDetectada = aplicacion.TipoAnomaliaDetectada,
                SintomaObservado = aplicacion.SintomaObservado,
                DosisAplicada = aplicacion.DosisAplicada,
                UnidadMedida = aplicacion.UnidadMedida,
                MetodoAplicacion = aplicacion.MetodoAplicacion,
                CostoTratamientoImputado = aplicacion.CostoTratamientoImputado,
                StockRestanteInsumoLibras = insumo.StockActualLibras,
                Observaciones = aplicacion.Observaciones,
                NombreOperario = usuario.NombreCompleto
            };

            return Resultado<AplicacionSanitariaDetalleDto>.Creado(
                detalleDto, 
                $"Tratamiento sanitario registrado exitosamente en {estanque.Codigo}. Se descontaron {dto.DosisAplicada:N2} lb de '{insumo.NombreProducto}' del almacén.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error al registrar la aplicación sanitaria en el estanque #{EstanqueId}", dto.EstanqueId);
            return Resultado<AplicacionSanitariaDetalleDto>.Falla(
                "Ocurrió un error interno al registrar la aplicación sanitaria en la base de datos.",
                new() { ex.Message },
                500);
        }
    }

    /// <summary>
    /// HU-06: Consulta el historial de aplicaciones sanitarias con filtros opcionales.
    /// </summary>
    public async Task<Resultado<List<AplicacionSanitariaDetalleDto>>> ObtenerHistorialAsync(
        int? estanqueId = null, int? loteId = null, DateTime? fechaInicio = null, DateTime? fechaFin = null)
    {
        try
        {
            var query = _context.AplicacionesSanitarias
                .AsNoTracking()
                .Include(a => a.Estanque)
                .Include(a => a.Lote)
                .Include(a => a.InsumoSanitario)
                .Include(a => a.UsuarioOperario)
                .Where(a => a.Activo);

            if (estanqueId.HasValue && estanqueId.Value > 0)
            {
                query = query.Where(a => a.EstanqueId == estanqueId.Value);
            }

            if (loteId.HasValue && loteId.Value > 0)
            {
                query = query.Where(a => a.LoteId == loteId.Value);
            }

            if (fechaInicio.HasValue)
            {
                query = query.Where(a => a.FechaHoraAplicacion >= fechaInicio.Value.Date);
            }

            if (fechaFin.HasValue)
            {
                DateTime finDia = fechaFin.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(a => a.FechaHoraAplicacion <= finDia);
            }

            var lista = await query
                .OrderByDescending(a => a.FechaHoraAplicacion)
                .Select(a => new AplicacionSanitariaDetalleDto
                {
                    Id = a.Id,
                    FechaHoraAplicacion = a.FechaHoraAplicacion,
                    EstanqueId = a.EstanqueId,
                    CodigoEstanque = a.Estanque.Codigo,
                    NombreEstanque = a.Estanque.Nombre,
                    LoteId = a.LoteId,
                    CodigoLote = a.Lote.CodigoLote,
                    InsumoSanitarioId = a.InsumoSanitarioId,
                    CodigoInsumo = a.InsumoSanitario.Codigo,
                    NombreInsumo = a.InsumoSanitario.NombreProducto,
                    TipoAnomaliaDetectada = a.TipoAnomaliaDetectada,
                    SintomaObservado = a.SintomaObservado,
                    DosisAplicada = a.DosisAplicada,
                    UnidadMedida = a.UnidadMedida,
                    MetodoAplicacion = a.MetodoAplicacion,
                    CostoTratamientoImputado = a.CostoTratamientoImputado,
                    StockRestanteInsumoLibras = a.InsumoSanitario.StockActualLibras,
                    Observaciones = a.Observaciones,
                    NombreOperario = a.UsuarioOperario.NombreCompleto
                })
                .ToListAsync();

            return Resultado<List<AplicacionSanitariaDetalleDto>>.Ok(
                lista, $"Se encontraron {lista.Count} registros de tratamientos sanitarios.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar historial de aplicaciones sanitarias.");
            return Resultado<List<AplicacionSanitariaDetalleDto>>.Falla(
                "No se pudo consultar el historial sanitario.", new() { ex.Message }, 500);
        }
    }

    /// <summary>
    /// HU-06 Escenario 3: Consulta cronológica completa de todos los tratamientos sanitarios recibidos por un lote.
    /// Esencial para la trazabilidad biológica en la ficha del lote antes de la cosecha final.
    /// </summary>
    public async Task<Resultado<ResumenSanitarioLoteDto>> ObtenerHistorialPorLoteAsync(int loteId)
    {
        try
        {
            var lote = await _context.Lotes
                .AsNoTracking()
                .Include(l => l.Estanque)
                .FirstOrDefaultAsync(l => l.Id == loteId);

            if (lote == null)
            {
                return Resultado<ResumenSanitarioLoteDto>.NoEncontrado($"No se encontró el lote #{loteId}.");
            }

            var tratamientos = await _context.AplicacionesSanitarias
                .AsNoTracking()
                .Include(a => a.Estanque)
                .Include(a => a.InsumoSanitario)
                .Include(a => a.UsuarioOperario)
                .Where(a => a.LoteId == loteId && a.Activo)
                .OrderBy(a => a.FechaHoraAplicacion) // Cronológico para trazabilidad histórica
                .Select(a => new AplicacionSanitariaDetalleDto
                {
                    Id = a.Id,
                    FechaHoraAplicacion = a.FechaHoraAplicacion,
                    EstanqueId = a.EstanqueId,
                    CodigoEstanque = a.Estanque.Codigo,
                    NombreEstanque = a.Estanque.Nombre,
                    LoteId = a.LoteId,
                    CodigoLote = lote.CodigoLote,
                    InsumoSanitarioId = a.InsumoSanitarioId,
                    CodigoInsumo = a.InsumoSanitario.Codigo,
                    NombreInsumo = a.InsumoSanitario.NombreProducto,
                    TipoAnomaliaDetectada = a.TipoAnomaliaDetectada,
                    SintomaObservado = a.SintomaObservado,
                    DosisAplicada = a.DosisAplicada,
                    UnidadMedida = a.UnidadMedida,
                    MetodoAplicacion = a.MetodoAplicacion,
                    CostoTratamientoImputado = a.CostoTratamientoImputado,
                    StockRestanteInsumoLibras = a.InsumoSanitario.StockActualLibras,
                    Observaciones = a.Observaciones,
                    NombreOperario = a.UsuarioOperario.NombreCompleto
                })
                .ToListAsync();

            var resumen = new ResumenSanitarioLoteDto
            {
                LoteId = lote.Id,
                CodigoLote = lote.CodigoLote,
                EstanqueId = lote.EstanqueId,
                CodigoEstanque = lote.Estanque.Codigo,
                NombreEstanque = lote.Estanque.Nombre,
                TotalTratamientosRecibidos = tratamientos.Count,
                CostoTotalSanitarioRD = lote.CostoAcumuladoSanitario,
                Tratamientos = tratamientos
            };

            return Resultado<ResumenSanitarioLoteDto>.Ok(
                resumen, 
                $"Ficha sanitaria del lote {lote.CodigoLote}: {tratamientos.Count} aplicaciones registradas (Costo total: RD${lote.CostoAcumuladoSanitario:N2}).");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar historial sanitario del lote #{LoteId}", loteId);
            return Resultado<ResumenSanitarioLoteDto>.Falla(
                "No se pudo consultar la ficha sanitaria del lote.", new() { ex.Message }, 500);
        }
    }

    /// <summary>
    /// HU-06: Consulta los desparasitantes e insumos sanitarios disponibles en el almacén.
    /// </summary>
    public async Task<Resultado<List<InsumoSanitarioDisponibleDto>>> ObtenerInsumosSanitariosDisponiblesAsync()
    {
        try
        {
            var insumos = await _context.Insumos
                .AsNoTracking()
                .Where(i => i.Activo && (i.Categoria.Contains("Sanitario") || i.Categoria.Contains("Desparasitante")))
                .OrderBy(i => i.NombreProducto)
                .Select(i => new InsumoSanitarioDisponibleDto
                {
                    Id = i.Id,
                    Codigo = i.Codigo,
                    NombreProducto = i.NombreProducto,
                    StockActualLibras = i.StockActualLibras,
                    CostoPromedioPorLibra = i.CostoPromedioPorLibra > 0 ? i.CostoPromedioPorLibra : (i.CostoReferenciaQuintal / 100m)
                })
                .ToListAsync();

            return Resultado<List<InsumoSanitarioDisponibleDto>>.Ok(
                insumos, $"Se encontraron {insumos.Count} insumos sanitarios en almacén.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar insumos sanitarios disponibles.");
            return Resultado<List<InsumoSanitarioDisponibleDto>>.Falla(
                "No se pudieron consultar los insumos sanitarios.", new() { ex.Message }, 500);
        }
    }

    /// <summary>
    /// HU-06: Anula una aplicación sanitaria por error, devolviendo las libras al almacén y restando el costo al lote.
    /// </summary>
    public async Task<Resultado> AnularAplicacionAsync(int id, int usuarioId, string motivoAnulacion)
    {
        var aplicacion = await _context.AplicacionesSanitarias
            .Include(a => a.InsumoSanitario)
            .Include(a => a.Lote)
            .Include(a => a.Estanque)
            .FirstOrDefaultAsync(a => a.Id == id && a.Activo);

        if (aplicacion == null)
        {
            return Resultado.NoEncontrado($"No se encontró la aplicación sanitaria #{id} o ya se encuentra anulada.");
        }

        var usuario = await _context.Usuarios.FindAsync(usuarioId);
        if (usuario == null || !usuario.Activo)
        {
            return Resultado.NoAutorizado("Usuario no autorizado para anular aplicaciones sanitarias.");
        }

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // Reintegrar libras al almacén
            aplicacion.InsumoSanitario.StockActualLibras += aplicacion.DosisAplicada;
            aplicacion.InsumoSanitario.StockActualQuintales = Math.Round(aplicacion.InsumoSanitario.StockActualLibras / 100m, 2);
            aplicacion.InsumoSanitario.AlertaStockCriticoActiva = aplicacion.InsumoSanitario.StockActualLibras < aplicacion.InsumoSanitario.UmbralMinimoLibras;

            // Restar costo al lote
            aplicacion.Lote.CostoAcumuladoSanitario = Math.Max(0, aplicacion.Lote.CostoAcumuladoSanitario - aplicacion.CostoTratamientoImputado);

            // Desactivar aplicación
            aplicacion.Activo = false;
            aplicacion.Observaciones = string.IsNullOrWhiteSpace(aplicacion.Observaciones)
                ? $"[ANULADO por {usuario.NombreCompleto}]: {motivoAnulacion}"
                : $"{aplicacion.Observaciones} | [ANULADO por {usuario.NombreCompleto}]: {motivoAnulacion}";

            // Registrar en auditoría
            _context.BitacorasAuditoria.Add(new BitacoraAuditoria
            {
                FechaHoraEvento = DateTime.Now,
                UsuarioId = usuario.Id,
                Modulo = ModuloSanidad,
                Accion = "Anulación de Tratamiento Sanitario",
                EntidadAfectada = "AplicacionSanitaria",
                DetalleOperacion = $"Anulación de tratamiento #{id} en {aplicacion.Estanque.Codigo}. Se reintegraron {aplicacion.DosisAplicada:N2} lb de '{aplicacion.InsumoSanitario.NombreProducto}'. Motivo: {motivoAnulacion}.",
                Exitoso = true,
                TipoOperacion = "Modificación",
                DescripcionOperacion = "Reversión de tratamiento sanitario"
            });

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Resultado.Ok($"Aplicación sanitaria #{id} anulada con éxito. Se reintegraron {aplicacion.DosisAplicada:N2} lb de '{aplicacion.InsumoSanitario.NombreProducto}' al inventario.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error al anular la aplicación sanitaria #{Id}", id);
            return Resultado.Falla("No se pudo anular la aplicación sanitaria debido a un error interno.", new() { ex.Message }, 500);
        }
    }
}
