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
/// Implementación del servicio de aplicación para el registro y facturación de ventas de tilapia (HU-11 / RN-08).
/// Controla pesaje en libras, bandas tarifarias autorizadas (Viva: RD$110-RD$130/lb; Procesada: RD$170/lb),
/// descuento inmediato de la biomasa comercial cosechada y emisión del folio único de comprobante interno.
/// </summary>
public class VentaService : IVentaService
{
    private const string ModuloVentas = "Ventas y Despacho";
    private const string ModalidadViva = "Viva";
    private const string ModalidadProcesada = "Procesada / Fresca";

    public const decimal TarifaMinimaViva = 110.00m;
    public const decimal TarifaMaximaViva = 130.00m;
    public const decimal TarifaOficialProcesada = 170.00m;

    private readonly AquaSysDbContext _context;
    private readonly ILogger<VentaService> _logger;

    public VentaService(AquaSysDbContext context, ILogger<VentaService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// HU-11: Registra una venta por pesaje en libras, valida las tarifas por modalidad (RN-08),
    /// descuenta el pescado vendido de la biomasa comercial cosechada (HU-08) y emite el comprobante interno.
    /// </summary>
    public async Task<Resultado<VentaDetalleDto>> RegistrarVentaAsync(RegistrarVentaDto dto)
    {
        try
        {
            var errores = new List<string>();

            // 1. Control de autorización por roles (RN-10 / RNF-03)
            var usuarioDespacho = await _context.Usuarios.FindAsync(dto.UsuarioDespachoId);
            if (usuarioDespacho == null || !usuarioDespacho.Activo)
            {
                errores.Add("El usuario de despacho especificado no existe o está inactivo en el sistema.");
                return Resultado<VentaDetalleDto>.NoAutorizado("Usuario de despacho no válido.");
            }

            bool esRolAutorizado = usuarioDespacho.Rol.Contains("Venta", StringComparison.OrdinalIgnoreCase) ||
                                   usuarioDespacho.Rol.Contains("Despacho", StringComparison.OrdinalIgnoreCase) ||
                                   usuarioDespacho.Rol.Contains("Propietario", StringComparison.OrdinalIgnoreCase) ||
                                   usuarioDespacho.Rol.Contains("Administrador", StringComparison.OrdinalIgnoreCase);

            if (!esRolAutorizado)
            {
                errores.Add($"El usuario '{usuarioDespacho.NombreCompleto}' con rol '{usuarioDespacho.Rol}' no tiene permisos para despachar y cobrar ventas.");
                return Resultado<VentaDetalleDto>.NoAutorizado("Acceso denegado: solo el Encargado de Ventas / Despacho o Administrador pueden registrar ventas.");
            }

            // 2. Validación de estanque y lote de origen
            var estanque = await _context.Estanques.FindAsync(dto.EstanqueOrigenId);
            if (estanque == null)
            {
                return Resultado<VentaDetalleDto>.NoEncontrado(MensajesDominio.EstanqueNoEncontrado(dto.EstanqueOrigenId));
            }

            Lote? lote = null;
            if (dto.LoteOrigenId.HasValue && dto.LoteOrigenId.Value > 0)
            {
                lote = await _context.Lotes
                    .Include(l => l.Cosechas)
                    .FirstOrDefaultAsync(l => l.Id == dto.LoteOrigenId.Value && l.EstanqueId == dto.EstanqueOrigenId);

                if (lote == null)
                {
                    return Resultado<VentaDetalleDto>.NoEncontrado($"El lote #{dto.LoteOrigenId.Value} no existe o no pertenece al estanque {estanque.Codigo}.");
                }
            }
            else
            {
                // Buscar lote con biomasa comercial disponible o el último lote del estanque
                lote = await _context.Lotes
                    .Include(l => l.Cosechas)
                    .Where(l => l.EstanqueId == dto.EstanqueOrigenId && l.BiomasaComercialDisponibleLibras > 0)
                    .OrderByDescending(l => l.FechaSiembra)
                    .FirstOrDefaultAsync()
                    ?? await _context.Lotes
                        .Include(l => l.Cosechas)
                        .Where(l => l.EstanqueId == dto.EstanqueOrigenId)
                        .OrderByDescending(l => l.FechaSiembra)
                        .FirstOrDefaultAsync();
            }

            if (lote == null)
            {
                string msgSinLote = MensajesDominio.EstanqueSinBiomasaCosechada(estanque.Codigo);
                errores.Add(msgSinLote);
                return Resultado<VentaDetalleDto>.Falla(msgSinLote, errores, 400, "RN-08");
            }

            // 3. Validación de peso en libras (HU-11 Escenario 3)
            if (dto.LibrasPesadas <= 0)
            {
                errores.Add(MensajesDominio.PesoVentaInvalido);
                return Resultado<VentaDetalleDto>.Falla(MensajesDominio.PesoVentaInvalido, errores, 400, "RN-08");
            }

            // 4. Normalización y validación de modalidad comercial y bandas tarifarias (RN-08)
            string modalidadNormalizada = dto.ModalidadComercial?.Trim().ToLowerInvariant() switch
            {
                "viva" or "pie" => ModalidadViva,
                "procesada" or "fresca" or "procesada / fresca" or "procesada/fresca" => ModalidadProcesada,
                _ => string.Empty
            };

            if (string.IsNullOrEmpty(modalidadNormalizada))
            {
                errores.Add(MensajesDominio.ModalidadComercialInvalida);
                return Resultado<VentaDetalleDto>.Falla(MensajesDominio.ModalidadComercialInvalida, errores, 400, "RN-08");
            }

            bool precioEnBanda = false;
            if (modalidadNormalizada == ModalidadViva)
            {
                precioEnBanda = dto.PrecioPorLibra >= TarifaMinimaViva && dto.PrecioPorLibra <= TarifaMaximaViva;
                if (!precioEnBanda && !dto.PrecioFueraDeBandaAutorizado)
                {
                    string msgBanda = MensajesDominio.TarifaVivaFueraDeBanda(dto.PrecioPorLibra);
                    errores.Add(msgBanda);
                    return Resultado<VentaDetalleDto>.Falla(msgBanda, errores, 400, "RN-08");
                }
            }
            else // Modalidad Procesada / Fresca
            {
                precioEnBanda = dto.PrecioPorLibra == TarifaOficialProcesada;
                if (!precioEnBanda && !dto.PrecioFueraDeBandaAutorizado)
                {
                    string msgBanda = MensajesDominio.TarifaProcesadaFueraDeBanda(dto.PrecioPorLibra);
                    errores.Add(msgBanda);
                    return Resultado<VentaDetalleDto>.Falla(msgBanda, errores, 400, "RN-08");
                }
            }

            // Si el precio estuvo fuera de banda pero se marcó autorizado, verificar que el autorizador sea Propietario o Admin
            Usuario? usuarioAutorizador = null;
            if (!precioEnBanda && dto.PrecioFueraDeBandaAutorizado)
            {
                if (!dto.UsuarioAutorizadorPrecioId.HasValue || dto.UsuarioAutorizadorPrecioId.Value <= 0)
                {
                    errores.Add("Para aplicar una tarifa fuera de banda se requiere indicar el identificador del Propietario autorizador.");
                    return Resultado<VentaDetalleDto>.Falla("Autorización de precio incompleta.", errores, 400, "RN-08");
                }

                usuarioAutorizador = await _context.Usuarios.FindAsync(dto.UsuarioAutorizadorPrecioId.Value);
                if (usuarioAutorizador == null || !usuarioAutorizador.Activo ||
                    (!usuarioAutorizador.Rol.Contains("Propietario", StringComparison.OrdinalIgnoreCase) &&
                     !usuarioAutorizador.Rol.Contains("Administrador", StringComparison.OrdinalIgnoreCase)))
                {
                    errores.Add("El usuario autorizador no tiene rol de Propietario / Administrador para autorizar precios especiales.");
                    return Resultado<VentaDetalleDto>.NoAutorizado("Autorización no válida: solo el Propietario puede autorizar precios fuera de banda.");
                }
            }

            // 5. Validación de biomasa cosechada disponible (HU-08 / HU-11)
            Cosecha? cosechaOrigen = null;
            if (dto.CosechaOrigenId.HasValue && dto.CosechaOrigenId.Value > 0)
            {
                cosechaOrigen = await _context.Cosechas.FindAsync(dto.CosechaOrigenId.Value);
                if (cosechaOrigen == null || cosechaOrigen.LoteId != lote.Id)
                {
                    return Resultado<VentaDetalleDto>.NoEncontrado($"La cosecha #{dto.CosechaOrigenId.Value} no existe o no corresponde al lote {lote.CodigoLote}.");
                }

                if (cosechaOrigen.LibrasDisponiblesActuales < dto.LibrasPesadas)
                {
                    string msgStock = MensajesDominio.BiomasaInsuficienteParaVenta(dto.LibrasPesadas, cosechaOrigen.LibrasDisponiblesActuales);
                    errores.Add(msgStock);
                    return Resultado<VentaDetalleDto>.Falla(msgStock, errores, 400, "RN-08");
                }
            }
            else
            {
                // Validar saldo global del lote
                decimal biomasaTotalDisponible = lote.BiomasaComercialDisponibleLibras;
                if (biomasaTotalDisponible < dto.LibrasPesadas)
                {
                    // Si el lote no tiene biomasa acreditada aún, verificar sumatoria de cosechas con saldo
                    decimal saldoCosechas = await _context.Cosechas
                        .Where(c => c.LoteId == lote.Id && c.LibrasDisponiblesActuales > 0)
                        .SumAsync(c => c.LibrasDisponiblesActuales);

                    decimal saldoEfectivo = Math.Max(biomasaTotalDisponible, saldoCosechas);

                    if (saldoEfectivo < dto.LibrasPesadas)
                    {
                        string msgStock = MensajesDominio.BiomasaInsuficienteParaVenta(dto.LibrasPesadas, saldoEfectivo);
                        errores.Add(msgStock);
                        return Resultado<VentaDetalleDto>.Falla(msgStock, errores, 400, "RN-08");
                    }
                }
            }

            // 6. Cálculo automático del monto total cobrado
            decimal totalPagado = Math.Round(dto.LibrasPesadas * dto.PrecioPorLibra, 2);

            // 7. Generación de folio único de comprobante interno de despacho
            DateTime ahora = DateTime.Now;
            DateTime inicioDia = DateTime.Today;
            DateTime finDia = inicioDia.AddDays(1);

            int correlativoHoy = await _context.Ventas
                .CountAsync(v => v.FechaHoraVenta >= inicioDia && v.FechaHoraVenta < finDia) + 1;

            string folio = $"VTA-{ahora:yyyyMMdd}-{correlativoHoy:D3}";

            // 8. Transacción atómica de persistencia y descuento de inventario
            using var transaction = await _context.Database.BeginTransactionAsync();

            var venta = new Venta
            {
                FolioUnicoComprobante = folio,
                FechaHoraVenta = ahora,
                EstanqueOrigenId = estanque.Id,
                LoteOrigenId = lote.Id,
                CosechaOrigenId = cosechaOrigen?.Id,
                NombreCliente = string.IsNullOrWhiteSpace(dto.NombreCliente) ? "Cliente de Contado" : dto.NombreCliente.Trim(),
                TipoVenta = string.IsNullOrWhiteSpace(dto.TipoVenta) ? "Al detalle" : dto.TipoVenta.Trim(),
                ModalidadComercial = modalidadNormalizada,
                LibrasPesadas = dto.LibrasPesadas,
                PrecioPorLibra = dto.PrecioPorLibra,
                TotalPagado = totalPagado,
                PrecioFueraDeBandaAutorizado = !precioEnBanda && dto.PrecioFueraDeBandaAutorizado,
                UsuarioAutorizadorPrecioId = usuarioAutorizador?.Id,
                ComprobanteEmitido = true,
                CantidadReimpresiones = 0,
                LeyendaImpresionActual = "Original",
                UsuarioDespachoId = usuarioDespacho.Id,
                FechaCreacion = ahora
            };

            _context.Ventas.Add(venta);

            // Descontar libras de la cosecha o de las cosechas del lote (FIFO)
            if (cosechaOrigen != null)
            {
                cosechaOrigen.LibrasDisponiblesActuales = Math.Max(0, cosechaOrigen.LibrasDisponiblesActuales - dto.LibrasPesadas);
                cosechaOrigen.FechaUltimaModificacion = ahora;
            }
            else
            {
                decimal porDescontar = dto.LibrasPesadas;
                var cosechasConSaldo = await _context.Cosechas
                    .Where(c => c.LoteId == lote.Id && c.LibrasDisponiblesActuales > 0)
                    .OrderBy(c => c.FechaCosecha)
                    .ToListAsync();

                foreach (var c in cosechasConSaldo)
                {
                    if (porDescontar <= 0) break;
                    decimal deducir = Math.Min(c.LibrasDisponiblesActuales, porDescontar);
                    c.LibrasDisponiblesActuales -= deducir;
                    c.FechaUltimaModificacion = ahora;
                    porDescontar -= deducir;
                }
            }

            // Descontar saldo global en el lote
            lote.BiomasaComercialDisponibleLibras = Math.Max(0, lote.BiomasaComercialDisponibleLibras - dto.LibrasPesadas);
            lote.FechaUltimaModificacion = ahora;

            // Registro inmutable en bitácora de auditoría (RNF-06)
            var auditoria = new BitacoraAuditoria
            {
                FechaHoraEvento = ahora,
                UsuarioId = usuarioDespacho.Id,
                RolUsuarioEnEvento = usuarioDespacho.Rol,
                Modulo = ModuloVentas,
                TipoOperacion = "RegistroVenta",
                EntidadAfectada = nameof(Venta),
                DescripcionOperacion = $"Venta {folio} despachada a '{venta.NombreCliente}': {dto.LibrasPesadas:N2} lb de tilapia {modalidadNormalizada} a RD${dto.PrecioPorLibra:N2}/lb. Total: RD${totalPagado:N2}. Origen: {estanque.Codigo} ({lote.CodigoLote}). Biomasa restante: {lote.BiomasaComercialDisponibleLibras:N2} lb.",
                ValoresNuevosJson = JsonSerializer.Serialize(new
                {
                    Folio = folio,
                    Cliente = venta.NombreCliente,
                    Modalidad = modalidadNormalizada,
                    Libras = dto.LibrasPesadas,
                    PrecioLibra = dto.PrecioPorLibra,
                    Total = totalPagado,
                    PrecioAutorizado = venta.PrecioFueraDeBandaAutorizado,
                    Estanque = estanque.Codigo,
                    Lote = lote.CodigoLote,
                    BiomasaRestanteLote = lote.BiomasaComercialDisponibleLibras
                }),
                EsInalterable = true
            };

            _context.BitacorasAuditoria.Add(auditoria);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            string mensajeCobro = $"Venta completada. Total liquidado: RD${totalPagado:N2} por {dto.LibrasPesadas:N2} lb de tilapia {modalidadNormalizada}. Comprobante: {folio}.";

            var detalleDto = new VentaDetalleDto
            {
                Id = venta.Id,
                FolioUnicoComprobante = venta.FolioUnicoComprobante,
                FechaHoraVenta = venta.FechaHoraVenta,
                EstanqueOrigenId = estanque.Id,
                CodigoEstanque = estanque.Codigo,
                NombreEstanque = estanque.Nombre,
                LoteOrigenId = lote.Id,
                CodigoLote = lote.CodigoLote,
                CosechaOrigenId = venta.CosechaOrigenId,
                NombreCliente = venta.NombreCliente,
                TipoVenta = venta.TipoVenta,
                ModalidadComercial = venta.ModalidadComercial,
                LibrasPesadas = venta.LibrasPesadas,
                PrecioPorLibra = venta.PrecioPorLibra,
                TotalPagado = venta.TotalPagado,
                PrecioFueraDeBandaAutorizado = venta.PrecioFueraDeBandaAutorizado,
                ComprobanteEmitido = venta.ComprobanteEmitido,
                CantidadReimpresiones = venta.CantidadReimpresiones,
                LeyendaImpresionActual = venta.LeyendaImpresionActual,
                SaldoBiomasaRestanteLibras = lote.BiomasaComercialDisponibleLibras,
                UsuarioDespachoId = usuarioDespacho.Id,
                NombreUsuarioDespacho = usuarioDespacho.NombreCompleto,
                MensajeCobro = mensajeCobro
            };

            return Resultado<VentaDetalleDto>.Ok(detalleDto, mensajeCobro);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al registrar la venta en el estanque #{EstanqueId}", dto.EstanqueOrigenId);
            return Resultado<VentaDetalleDto>.Falla("Error interno al procesar la venta.", new() { ex.Message }, 500);
        }
    }

    /// <summary>
    /// HU-11: Consulta el historial de ventas realizadas con filtros opcionales.
    /// </summary>
    public async Task<Resultado<List<VentaDetalleDto>>> ObtenerHistorialVentasAsync(
        int? estanqueId = null,
        int? loteId = null,
        DateTime? fechaInicio = null,
        DateTime? fechaFin = null,
        string? modalidad = null)
    {
        try
        {
            var query = _context.Ventas
                .AsNoTracking()
                .Include(v => v.EstanqueOrigen)
                .Include(v => v.LoteOrigen)
                .Include(v => v.UsuarioDespacho)
                .AsQueryable();

            if (estanqueId.HasValue && estanqueId.Value > 0)
            {
                bool existeEstanque = await _context.Estanques.AnyAsync(e => e.Id == estanqueId.Value);
                if (!existeEstanque)
                {
                    return Resultado<List<VentaDetalleDto>>.NoEncontrado(MensajesDominio.EstanqueNoEncontrado(estanqueId.Value));
                }

                query = query.Where(v => v.EstanqueOrigenId == estanqueId.Value);
            }

            if (loteId.HasValue && loteId.Value > 0)
            {
                bool existeLote = await _context.Lotes.AnyAsync(l => l.Id == loteId.Value);
                if (!existeLote)
                {
                    return Resultado<List<VentaDetalleDto>>.NoEncontrado(MensajesDominio.LoteNoEncontrado(loteId.Value));
                }

                query = query.Where(v => v.LoteOrigenId == loteId.Value);
            }

            if (fechaInicio.HasValue)
            {
                query = query.Where(v => v.FechaHoraVenta >= fechaInicio.Value);
            }

            if (fechaFin.HasValue)
            {
                query = query.Where(v => v.FechaHoraVenta <= fechaFin.Value);
            }

            if (!string.IsNullOrWhiteSpace(modalidad))
            {
                query = query.Where(v => v.ModalidadComercial.Contains(modalidad));
            }

            var lista = await query
                .OrderByDescending(v => v.FechaHoraVenta)
                .Select(v => new VentaDetalleDto
                {
                    Id = v.Id,
                    FolioUnicoComprobante = v.FolioUnicoComprobante,
                    FechaHoraVenta = v.FechaHoraVenta,
                    EstanqueOrigenId = v.EstanqueOrigenId,
                    CodigoEstanque = v.EstanqueOrigen.Codigo,
                    NombreEstanque = v.EstanqueOrigen.Nombre,
                    LoteOrigenId = v.LoteOrigenId,
                    CodigoLote = v.LoteOrigen.CodigoLote,
                    CosechaOrigenId = v.CosechaOrigenId,
                    NombreCliente = v.NombreCliente,
                    TipoVenta = v.TipoVenta,
                    ModalidadComercial = v.ModalidadComercial,
                    LibrasPesadas = v.LibrasPesadas,
                    PrecioPorLibra = v.PrecioPorLibra,
                    TotalPagado = v.TotalPagado,
                    PrecioFueraDeBandaAutorizado = v.PrecioFueraDeBandaAutorizado,
                    ComprobanteEmitido = v.ComprobanteEmitido,
                    CantidadReimpresiones = v.CantidadReimpresiones,
                    LeyendaImpresionActual = v.LeyendaImpresionActual,
                    SaldoBiomasaRestanteLibras = v.LoteOrigen.BiomasaComercialDisponibleLibras,
                    UsuarioDespachoId = v.UsuarioDespachoId,
                    NombreUsuarioDespacho = v.UsuarioDespacho.NombreCompleto,
                    MensajeCobro = $"Comprobante: {v.FolioUnicoComprobante} | RD${v.TotalPagado:N2}"
                })
                .ToListAsync();

            string mensaje = lista.Count == 0
                ? "No se encontraron ventas registradas."
                : $"Se encontraron {lista.Count} ventas registradas.";

            return Resultado<List<VentaDetalleDto>>.Ok(lista, mensaje);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar historial de ventas");
            return Resultado<List<VentaDetalleDto>>.Falla("Error al consultar el historial de ventas.", new() { "No se pudo consultar el historial de ventas en este momento." }, 500);
        }
    }

    /// <summary>
    /// HU-11: Obtiene el detalle de una venta por ID.
    /// </summary>
    public async Task<Resultado<VentaDetalleDto>> ObtenerVentaPorIdAsync(int id)
    {
        try
        {
            var v = await _context.Ventas
                .AsNoTracking()
                .Include(v => v.EstanqueOrigen)
                .Include(v => v.LoteOrigen)
                .Include(v => v.UsuarioDespacho)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (v == null)
            {
                return Resultado<VentaDetalleDto>.NoEncontrado($"No se encontró la venta #{id}.");
            }

            var detalle = new VentaDetalleDto
            {
                Id = v.Id,
                FolioUnicoComprobante = v.FolioUnicoComprobante,
                FechaHoraVenta = v.FechaHoraVenta,
                EstanqueOrigenId = v.EstanqueOrigenId,
                CodigoEstanque = v.EstanqueOrigen.Codigo,
                NombreEstanque = v.EstanqueOrigen.Nombre,
                LoteOrigenId = v.LoteOrigenId,
                CodigoLote = v.LoteOrigen.CodigoLote,
                CosechaOrigenId = v.CosechaOrigenId,
                NombreCliente = v.NombreCliente,
                TipoVenta = v.TipoVenta,
                ModalidadComercial = v.ModalidadComercial,
                LibrasPesadas = v.LibrasPesadas,
                PrecioPorLibra = v.PrecioPorLibra,
                TotalPagado = v.TotalPagado,
                PrecioFueraDeBandaAutorizado = v.PrecioFueraDeBandaAutorizado,
                ComprobanteEmitido = v.ComprobanteEmitido,
                CantidadReimpresiones = v.CantidadReimpresiones,
                LeyendaImpresionActual = v.LeyendaImpresionActual,
                SaldoBiomasaRestanteLibras = v.LoteOrigen.BiomasaComercialDisponibleLibras,
                UsuarioDespachoId = v.UsuarioDespachoId,
                NombreUsuarioDespacho = v.UsuarioDespacho.NombreCompleto,
                MensajeCobro = $"Comprobante: {v.FolioUnicoComprobante} | RD${v.TotalPagado:N2}"
            };

            return Resultado<VentaDetalleDto>.Ok(detalle);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar venta #{Id}", id);
            return Resultado<VentaDetalleDto>.Falla("Error al obtener el detalle de la venta.", new() { ex.Message }, 500);
        }
    }

    /// <summary>
    /// HU-11: Obtiene el detalle de una venta por su folio único de comprobante.
    /// </summary>
    public async Task<Resultado<VentaDetalleDto>> ObtenerVentaPorFolioAsync(string folio)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(folio))
            {
                return Resultado<VentaDetalleDto>.Falla("Debe proporcionar un folio de comprobante válido.");
            }

            var v = await _context.Ventas
                .AsNoTracking()
                .Include(v => v.EstanqueOrigen)
                .Include(v => v.LoteOrigen)
                .Include(v => v.UsuarioDespacho)
                .FirstOrDefaultAsync(v => v.FolioUnicoComprobante == folio.Trim());

            if (v == null)
            {
                return Resultado<VentaDetalleDto>.NoEncontrado($"No se encontró la venta con comprobante '{folio}'.");
            }

            var detalle = new VentaDetalleDto
            {
                Id = v.Id,
                FolioUnicoComprobante = v.FolioUnicoComprobante,
                FechaHoraVenta = v.FechaHoraVenta,
                EstanqueOrigenId = v.EstanqueOrigenId,
                CodigoEstanque = v.EstanqueOrigen.Codigo,
                NombreEstanque = v.EstanqueOrigen.Nombre,
                LoteOrigenId = v.LoteOrigenId,
                CodigoLote = v.LoteOrigen.CodigoLote,
                CosechaOrigenId = v.CosechaOrigenId,
                NombreCliente = v.NombreCliente,
                TipoVenta = v.TipoVenta,
                ModalidadComercial = v.ModalidadComercial,
                LibrasPesadas = v.LibrasPesadas,
                PrecioPorLibra = v.PrecioPorLibra,
                TotalPagado = v.TotalPagado,
                PrecioFueraDeBandaAutorizado = v.PrecioFueraDeBandaAutorizado,
                ComprobanteEmitido = v.ComprobanteEmitido,
                CantidadReimpresiones = v.CantidadReimpresiones,
                LeyendaImpresionActual = v.LeyendaImpresionActual,
                SaldoBiomasaRestanteLibras = v.LoteOrigen.BiomasaComercialDisponibleLibras,
                UsuarioDespachoId = v.UsuarioDespachoId,
                NombreUsuarioDespacho = v.UsuarioDespacho.NombreCompleto,
                MensajeCobro = $"Comprobante: {v.FolioUnicoComprobante} | RD${v.TotalPagado:N2}"
            };

            return Resultado<VentaDetalleDto>.Ok(detalle);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar venta con folio '{Folio}'", folio);
            return Resultado<VentaDetalleDto>.Falla("Error al buscar la venta por folio.", new() { ex.Message }, 500);
        }
    }

    /// <summary>
    /// HU-11: Cotiza rápidamente el total a pagar según libras y modalidad comercial, evaluando bandas (RN-08).
    /// </summary>
    public async Task<Resultado<ResultadoCotizacionVentaDto>> CotizarVentaAsync(SimularCotizacionVentaDto dto)
    {
        await Task.CompletedTask;

        if (dto.LibrasPesadas <= 0)
        {
            return Resultado<ResultadoCotizacionVentaDto>.Falla(MensajesDominio.PesoVentaInvalido, null, 400, "RN-08");
        }

        string modalidad = dto.ModalidadComercial?.Trim().ToLowerInvariant() switch
        {
            "viva" or "pie" => ModalidadViva,
            "procesada" or "fresca" or "procesada / fresca" => ModalidadProcesada,
            _ => string.Empty
        };

        if (string.IsNullOrEmpty(modalidad))
        {
            return Resultado<ResultadoCotizacionVentaDto>.Falla(MensajesDominio.ModalidadComercialInvalida, null, 400, "RN-08");
        }

        decimal tarifaAplicada;
        decimal bandaMin;
        decimal bandaMax;
        bool enBanda;

        if (modalidad == ModalidadViva)
        {
            bandaMin = TarifaMinimaViva;
            bandaMax = TarifaMaximaViva;
            tarifaAplicada = dto.PrecioPorLibra.HasValue && dto.PrecioPorLibra.Value > 0
                ? dto.PrecioPorLibra.Value
                : 120.00m; // Tarifa estándar intermedia de referencia

            enBanda = tarifaAplicada >= bandaMin && tarifaAplicada <= bandaMax;
        }
        else // Procesada
        {
            bandaMin = TarifaOficialProcesada;
            bandaMax = TarifaOficialProcesada;
            tarifaAplicada = dto.PrecioPorLibra.HasValue && dto.PrecioPorLibra.Value > 0
                ? dto.PrecioPorLibra.Value
                : TarifaOficialProcesada;

            enBanda = tarifaAplicada == TarifaOficialProcesada;
        }

        decimal totalEstimado = Math.Round(dto.LibrasPesadas * tarifaAplicada, 2);
        string mensaje = enBanda
            ? $"Cotización calculada: {dto.LibrasPesadas:N2} lb de tilapia {modalidad} a RD${tarifaAplicada:N2}/lb = RD${totalEstimado:N2} (Tarifa autorizada en banda)."
            : $"Atención: La tarifa de RD${tarifaAplicada:N2}/lb está fuera de banda autorizada ({bandaMin:N2} - {bandaMax:N2}). Requerirá autorización del Propietario al momento de cobrar.";

        var res = new ResultadoCotizacionVentaDto
        {
            ModalidadComercial = modalidad,
            LibrasPesadas = dto.LibrasPesadas,
            PrecioPorLibraAplicado = tarifaAplicada,
            TotalEstimado = totalEstimado,
            EstaEnBandaAutorizada = enBanda,
            BandaMinima = bandaMin,
            BandaMaxima = bandaMax,
            RequiereAutorizacionPropietario = !enBanda,
            Mensaje = mensaje
        };

        return Resultado<ResultadoCotizacionVentaDto>.Ok(res);
    }

    // =========================================================================
    // HU-12: COMPROBANTE INTERNO DE DESPACHO Y RESUMEN DE CIERRE DIARIO
    // =========================================================================

    private async Task<(Usuario? Usuario, string? ErrorMensaje)> ValidarUsuarioAutorizadoVentasAsync(int usuarioId)
    {
        if (usuarioId <= 0)
        {
            return (null, "Debe indicar un identificador de usuario válido.");
        }

        var usuario = await _context.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == usuarioId);

        if (usuario == null || !usuario.Activo)
        {
            return (null, "El usuario especificado no existe o está inactivo en el sistema.");
        }

        bool esRolAutorizado = usuario.Rol.Contains("Venta", StringComparison.OrdinalIgnoreCase) ||
                               usuario.Rol.Contains("Despacho", StringComparison.OrdinalIgnoreCase) ||
                               usuario.Rol.Contains("Propietario", StringComparison.OrdinalIgnoreCase) ||
                               usuario.Rol.Contains("Administrador", StringComparison.OrdinalIgnoreCase);

        if (!esRolAutorizado)
        {
            return (null, MensajesDominio.AccesoDenegadoVentasYCierre(usuario.Rol));
        }

        return (usuario, null);
    }

    public async Task<Resultado<ComprobanteVentaDto>> ObtenerComprobanteVentaAsync(int ventaId, int usuarioId)
    {
        try
        {
            if (ventaId <= 0)
            {
                return Resultado<ComprobanteVentaDto>.Falla("El identificador de la venta debe ser mayor a cero.", null, 400, "HU-12");
            }

            var (usuario, errorAuth) = await ValidarUsuarioAutorizadoVentasAsync(usuarioId);
            if (usuario == null)
            {
                return Resultado<ComprobanteVentaDto>.NoAutorizado(errorAuth!);
            }

            var venta = await _context.Ventas
                .AsNoTracking()
                .Include(v => v.EstanqueOrigen)
                .Include(v => v.LoteOrigen)
                .Include(v => v.UsuarioDespacho)
                .FirstOrDefaultAsync(v => v.Id == ventaId);

            if (venta == null)
            {
                return Resultado<ComprobanteVentaDto>.NoEncontrado(MensajesDominio.VentaNoEncontrada(ventaId));
            }

            if (!venta.EsAptaParaComprobante())
            {
                return Resultado<ComprobanteVentaDto>.Falla(
                    MensajesDominio.VentaNoConfirmadaParaComprobante(ventaId),
                    null,
                    400,
                    "HU-12");
            }

            var config = await _context.ConfiguracionesGranja
                .AsNoTracking()
                .FirstOrDefaultAsync();

            DateTime ahora = DateTime.Now;
            var comprobante = venta.ToComprobanteDto(config, esCopia: false, fechaHoraEmision: ahora);

            _context.BitacorasAuditoria.Add(new BitacoraAuditoria
            {
                FechaHoraEvento = ahora,
                UsuarioId = usuario.Id,
                RolUsuarioEnEvento = usuario.Rol,
                Modulo = ModuloVentas,
                TipoOperacion = "EmisionComprobante",
                EntidadAfectada = nameof(Venta),
                RegistroAfectadoId = venta.Id,
                DescripcionOperacion = $"Comprobante interno {venta.FolioUnicoComprobante} emitido (Original) para la venta #{venta.Id}. Modalidad: {venta.ModalidadComercial}, {venta.LibrasPesadas:N2} lb, Total: RD${venta.TotalPagado:N2}.",
                ValoresNuevosJson = JsonSerializer.Serialize(new
                {
                    venta.Id,
                    venta.FolioUnicoComprobante,
                    Leyenda = "Original",
                    venta.ModalidadComercial,
                    venta.LibrasPesadas,
                    venta.PrecioPorLibra,
                    venta.TotalPagado
                }),
                EsInalterable = true
            });

            await _context.SaveChangesAsync();

            return Resultado<ComprobanteVentaDto>.Ok(
                comprobante,
                $"Comprobante interno {venta.FolioUnicoComprobante} generado exitosamente (Original).");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al emitir comprobante para la venta #{VentaId}", ventaId);
            return Resultado<ComprobanteVentaDto>.Falla(
                "Ocurrió un inconveniente interno al generar el comprobante de venta.",
                new() { "No se pudo emitir el comprobante en este momento." },
                500);
        }
    }

    public async Task<Resultado<ComprobanteVentaDto>> ObtenerComprobantePorFolioAsync(string folio, int usuarioId)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(folio))
            {
                return Resultado<ComprobanteVentaDto>.Falla("Debe proporcionar un folio de comprobante válido.", null, 400, "HU-12");
            }

            var (usuario, errorAuth) = await ValidarUsuarioAutorizadoVentasAsync(usuarioId);
            if (usuario == null)
            {
                return Resultado<ComprobanteVentaDto>.NoAutorizado(errorAuth!);
            }

            string folioNormalizado = folio.Trim().ToUpperInvariant();
            var venta = await _context.Ventas
                .AsNoTracking()
                .Include(v => v.EstanqueOrigen)
                .Include(v => v.LoteOrigen)
                .Include(v => v.UsuarioDespacho)
                .FirstOrDefaultAsync(v => v.FolioUnicoComprobante == folioNormalizado);

            if (venta == null)
            {
                return Resultado<ComprobanteVentaDto>.NoEncontrado(MensajesDominio.VentaPorFolioNoEncontrada(folioNormalizado));
            }

            if (!venta.EsAptaParaComprobante())
            {
                return Resultado<ComprobanteVentaDto>.Falla(
                    MensajesDominio.VentaNoConfirmadaParaComprobante(venta.Id),
                    null,
                    400,
                    "HU-12");
            }

            var config = await _context.ConfiguracionesGranja
                .AsNoTracking()
                .FirstOrDefaultAsync();

            DateTime ahora = DateTime.Now;
            var comprobante = venta.ToComprobanteDto(config, esCopia: false, fechaHoraEmision: ahora);

            _context.BitacorasAuditoria.Add(new BitacoraAuditoria
            {
                FechaHoraEvento = ahora,
                UsuarioId = usuario.Id,
                RolUsuarioEnEvento = usuario.Rol,
                Modulo = ModuloVentas,
                TipoOperacion = "EmisionComprobante",
                EntidadAfectada = nameof(Venta),
                RegistroAfectadoId = venta.Id,
                DescripcionOperacion = $"Comprobante interno {venta.FolioUnicoComprobante} consultado/emitido (Original) por folio.",
                ValoresNuevosJson = JsonSerializer.Serialize(new
                {
                    venta.Id,
                    venta.FolioUnicoComprobante,
                    Leyenda = "Original",
                    venta.TotalPagado
                }),
                EsInalterable = true
            });

            await _context.SaveChangesAsync();

            return Resultado<ComprobanteVentaDto>.Ok(
                comprobante,
                $"Comprobante interno {venta.FolioUnicoComprobante} generado exitosamente (Original).");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al emitir comprobante por folio '{Folio}'", folio);
            return Resultado<ComprobanteVentaDto>.Falla(
                "Ocurrió un inconveniente interno al consultar el comprobante por folio.",
                new() { "No se pudo emitir el comprobante en este momento." },
                500);
        }
    }

    public async Task<Resultado<ComprobanteVentaDto>> ReimprimirComprobanteAsync(int ventaId, ReimprimirComprobanteDto dto)
    {
        try
        {
            if (ventaId <= 0)
            {
                return Resultado<ComprobanteVentaDto>.Falla("El identificador de la venta debe ser mayor a cero.", null, 400, "HU-12");
            }

            if (dto == null)
            {
                return Resultado<ComprobanteVentaDto>.Falla("Debe proporcionar los datos para solicitar la reimpresión.", null, 400, "HU-12");
            }

            var (usuario, errorAuth) = await ValidarUsuarioAutorizadoVentasAsync(dto.UsuarioId);
            if (usuario == null)
            {
                return Resultado<ComprobanteVentaDto>.NoAutorizado(errorAuth!);
            }

            var venta = await _context.Ventas
                .Include(v => v.EstanqueOrigen)
                .Include(v => v.LoteOrigen)
                .Include(v => v.UsuarioDespacho)
                .FirstOrDefaultAsync(v => v.Id == ventaId);

            if (venta == null)
            {
                return Resultado<ComprobanteVentaDto>.NoEncontrado(MensajesDominio.VentaNoEncontrada(ventaId));
            }

            if (!venta.EsAptaParaComprobante())
            {
                return Resultado<ComprobanteVentaDto>.Falla(
                    MensajesDominio.VentaNoConfirmadaParaComprobante(ventaId),
                    null,
                    400,
                    "HU-12");
            }

            DateTime ahora = DateTime.Now;
            var estadoAnterior = new
            {
                venta.CantidadReimpresiones,
                venta.LeyendaImpresionActual,
                venta.FechaUltimaReimpresion
            };

            venta.RegistrarReimpresion(ahora);

            string motivoTexto = string.IsNullOrWhiteSpace(dto.Motivo)
                ? "Solicitud de reimpresión de comprobante."
                : dto.Motivo.Trim();

            _context.BitacorasAuditoria.Add(new BitacoraAuditoria
            {
                FechaHoraEvento = ahora,
                UsuarioId = usuario.Id,
                RolUsuarioEnEvento = usuario.Rol,
                Modulo = ModuloVentas,
                TipoOperacion = "ReimpresionComprobante",
                EntidadAfectada = nameof(Venta),
                RegistroAfectadoId = venta.Id,
                DescripcionOperacion = $"Reimpresión #{venta.CantidadReimpresiones} (Copia) del comprobante {venta.FolioUnicoComprobante}. Motivo: {motivoTexto}. Monto inalterado: RD${venta.TotalPagado:N2}.",
                ValoresAnterioresJson = JsonSerializer.Serialize(estadoAnterior),
                ValoresNuevosJson = JsonSerializer.Serialize(new
                {
                    venta.CantidadReimpresiones,
                    venta.LeyendaImpresionActual,
                    venta.FechaUltimaReimpresion,
                    Motivo = motivoTexto,
                    TotalPagadoInalterado = venta.TotalPagado
                }),
                EsInalterable = true
            });

            await _context.SaveChangesAsync();

            var config = await _context.ConfiguracionesGranja
                .AsNoTracking()
                .FirstOrDefaultAsync();

            var comprobanteCopia = venta.ToComprobanteDto(config, esCopia: true, fechaHoraEmision: ahora);

            return Resultado<ComprobanteVentaDto>.Ok(
                comprobanteCopia,
                $"Comprobante {venta.FolioUnicoComprobante} reimpreso exitosamente con leyenda 'Copia' (Copia #{venta.CantidadReimpresiones}).");
        }
        catch (DomainException dex)
        {
            return Resultado<ComprobanteVentaDto>.DesdeExcepcion(dex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al reimprimir comprobante de la venta #{VentaId}", ventaId);
            return Resultado<ComprobanteVentaDto>.Falla(
                "Ocurrió un inconveniente interno al reimprimir el comprobante.",
                new() { "No se pudo completar la reimpresión del comprobante." },
                500);
        }
    }

    public async Task<Resultado<ResumenCierreDiarioDto>> ObtenerResumenCierreDiarioAsync(DateTime? fecha, int usuarioId)
    {
        try
        {
            var (usuario, errorAuth) = await ValidarUsuarioAutorizadoVentasAsync(usuarioId);
            if (usuario == null)
            {
                return Resultado<ResumenCierreDiarioDto>.NoAutorizado(errorAuth!);
            }

            DateTime fechaJornada = (fecha ?? DateTime.Today).Date;
            DateTime finJornada = fechaJornada.AddDays(1);

            var cierrePersistido = await _context.CierresDiarios
                .AsNoTracking()
                .Include(c => c.UsuarioResponsable)
                .FirstOrDefaultAsync(c => c.FechaJornada >= fechaJornada && c.FechaJornada < finJornada);

            var detalleVentas = await _context.Ventas
                .AsNoTracking()
                .Where(v => v.FechaHoraVenta >= fechaJornada && v.FechaHoraVenta < finJornada)
                .OrderBy(v => v.FechaHoraVenta)
                .Select(v => new VentaResumenCierreDto
                {
                    VentaId = v.Id,
                    FolioUnicoComprobante = v.FolioUnicoComprobante,
                    FechaHoraVenta = v.FechaHoraVenta,
                    NombreCliente = v.NombreCliente,
                    ModalidadComercial = v.ModalidadComercial,
                    LibrasPesadas = v.LibrasPesadas,
                    PrecioPorLibra = v.PrecioPorLibra,
                    TotalPagadoRD = v.TotalPagado,
                    CantidadReimpresiones = v.CantidadReimpresiones
                })
                .ToListAsync();

            if (cierrePersistido != null)
            {
                var dtoPersistido = cierrePersistido.ToResumenCierreDto(detalleVentas);
                return Resultado<ResumenCierreDiarioDto>.Ok(
                    dtoPersistido,
                    $"Cierre diario oficial {cierrePersistido.CodigoCierre} consultado para la fecha {fechaJornada:dd/MM/yyyy}.");
            }

            int cantViva = 0;
            decimal librasViva = 0.00m;
            decimal ingresosViva = 0.00m;
            int cantProcesada = 0;
            decimal librasProcesada = 0.00m;
            decimal ingresosProcesada = 0.00m;

            foreach (var v in detalleVentas)
            {
                if (string.Equals(v.ModalidadComercial, ModalidadViva, StringComparison.OrdinalIgnoreCase))
                {
                    cantViva++;
                    librasViva += v.LibrasPesadas;
                    ingresosViva += v.TotalPagadoRD;
                }
                else
                {
                    cantProcesada++;
                    librasProcesada += v.LibrasPesadas;
                    ingresosProcesada += v.TotalPagadoRD;
                }
            }

            librasViva = Math.Round(librasViva, 2, MidpointRounding.AwayFromZero);
            ingresosViva = Math.Round(ingresosViva, 2, MidpointRounding.AwayFromZero);
            librasProcesada = Math.Round(librasProcesada, 2, MidpointRounding.AwayFromZero);
            ingresosProcesada = Math.Round(ingresosProcesada, 2, MidpointRounding.AwayFromZero);

            var resumenPreview = new ResumenCierreDiarioDto
            {
                CierreDiarioId = null,
                CodigoCierre = null,
                CierreOficialGenerado = false,
                FechaJornada = fechaJornada,
                FechaHoraCierre = null,
                TotalTransacciones = detalleVentas.Count,
                CantidadVentasViva = cantViva,
                TotalLibrasModalidadViva = librasViva,
                TotalIngresosModalidadViva = ingresosViva,
                CantidadVentasProcesada = cantProcesada,
                TotalLibrasModalidadProcesada = librasProcesada,
                TotalIngresosModalidadProcesada = ingresosProcesada,
                GranTotalLibrasVendidas = Math.Round(librasViva + librasProcesada, 2, MidpointRounding.AwayFromZero),
                GranTotalIngresosRD = Math.Round(ingresosViva + ingresosProcesada, 2, MidpointRounding.AwayFromZero),
                Moneda = "RD$",
                ObservacionesCuadre = null,
                UsuarioResponsableId = null,
                NombreUsuarioResponsable = null,
                DetalleVentas = detalleVentas
            };

            string mensaje = detalleVentas.Count == 0
                ? $"No se registraron ventas para la fecha {fechaJornada:dd/MM/yyyy}."
                : $"Cuadre preliminar del {fechaJornada:dd/MM/yyyy}: {detalleVentas.Count} ventas por un gran total de RD${resumenPreview.GranTotalIngresosRD:N2} ({resumenPreview.GranTotalLibrasVendidas:N2} lb).";

            return Resultado<ResumenCierreDiarioDto>.Ok(resumenPreview, mensaje);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar el resumen de cierre diario para la fecha {Fecha}", fecha);
            return Resultado<ResumenCierreDiarioDto>.Falla(
                "Ocurrió un inconveniente interno al consultar el resumen de cierre diario.",
                new() { "No se pudo obtener el cuadre diario en este momento." },
                500);
        }
    }

    public async Task<Resultado<ResumenCierreDiarioDto>> EjecutarCierreDiarioAsync(EjecutarCierreDiarioDto dto)
    {
        try
        {
            if (dto == null)
            {
                return Resultado<ResumenCierreDiarioDto>.Falla("Debe proporcionar los datos para ejecutar el cierre diario.", null, 400, "HU-12");
            }

            var (usuario, errorAuth) = await ValidarUsuarioAutorizadoVentasAsync(dto.UsuarioResponsableId);
            if (usuario == null)
            {
                return Resultado<ResumenCierreDiarioDto>.NoAutorizado(errorAuth!);
            }

            DateTime fechaJornada = (dto.FechaJornada ?? DateTime.Today).Date;
            DateTime finJornada = fechaJornada.AddDays(1);

            var cierreExistente = await _context.CierresDiarios
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.FechaJornada >= fechaJornada && c.FechaJornada < finJornada);

            if (cierreExistente != null)
            {
                return Resultado<ResumenCierreDiarioDto>.Falla(
                    MensajesDominio.CierreDiarioYaRegistrado(fechaJornada, cierreExistente.CodigoCierre),
                    null,
                    409,
                    "HU-12");
            }

            var ventasDelDia = await _context.Ventas
                .Where(v => v.FechaHoraVenta >= fechaJornada && v.FechaHoraVenta < finJornada)
                .OrderBy(v => v.FechaHoraVenta)
                .ToListAsync();

            if (ventasDelDia.Count == 0)
            {
                return Resultado<ResumenCierreDiarioDto>.Falla(
                    MensajesDominio.SinVentasParaCierreDiario(fechaJornada),
                    null,
                    400,
                    "HU-12");
            }

            DateTime ahora = DateTime.Now;
            string codigoCierre = $"CIE-{fechaJornada:yyyyMMdd}-001";

            using var transaction = await _context.Database.BeginTransactionAsync();

            var cierre = new CierreDiario
            {
                CodigoCierre = codigoCierre,
                FechaJornada = fechaJornada,
                FechaHoraCierre = ahora,
                ObservacionesCuadre = string.IsNullOrWhiteSpace(dto.ObservacionesCuadre) ? null : dto.ObservacionesCuadre.Trim(),
                UsuarioResponsableId = usuario.Id,
                FechaCreacion = ahora
            };

            cierre.CalcularTotalesDesdeVentas(ventasDelDia);

            _context.CierresDiarios.Add(cierre);

            foreach (var venta in ventasDelDia)
            {
                venta.CierreDiario = cierre;
                venta.FechaUltimaModificacion = ahora;
            }

            await _context.SaveChangesAsync();

            _context.BitacorasAuditoria.Add(new BitacoraAuditoria
            {
                FechaHoraEvento = ahora,
                UsuarioId = usuario.Id,
                RolUsuarioEnEvento = usuario.Rol,
                Modulo = ModuloVentas,
                TipoOperacion = "CierreDiario",
                EntidadAfectada = nameof(CierreDiario),
                RegistroAfectadoId = cierre.Id,
                DescripcionOperacion = $"Cierre diario oficial {cierre.CodigoCierre} ejecutado para el {fechaJornada:dd/MM/yyyy}. Transacciones: {cierre.TotalTransacciones}. Viva: {cierre.TotalLibrasModalidadViva:N2} lb (RD${cierre.TotalIngresosModalidadViva:N2}). Procesada: {cierre.TotalLibrasModalidadProcesada:N2} lb (RD${cierre.TotalIngresosModalidadProcesada:N2}). Gran Total: {cierre.GranTotalLibrasVendidas:N2} lb / RD${cierre.GranTotalIngresosRD:N2}.",
                ValoresNuevosJson = JsonSerializer.Serialize(new
                {
                    cierre.Id,
                    cierre.CodigoCierre,
                    FechaJornada = fechaJornada.ToString("yyyy-MM-dd"),
                    cierre.TotalTransacciones,
                    cierre.TotalLibrasModalidadViva,
                    cierre.TotalIngresosModalidadViva,
                    cierre.TotalLibrasModalidadProcesada,
                    cierre.TotalIngresosModalidadProcesada,
                    cierre.GranTotalLibrasVendidas,
                    cierre.GranTotalIngresosRD
                }),
                EsInalterable = true
            });

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            var detalleDto = ventasDelDia.Select(v => v.ToResumenCierreItemDto()).ToList();
            cierre.UsuarioResponsable = usuario;
            var resumenDto = cierre.ToResumenCierreDto(detalleDto);

            return Resultado<ResumenCierreDiarioDto>.Creado(
                resumenDto,
                $"Cierre diario oficial {cierre.CodigoCierre} generado exitosamente. Total: {cierre.TotalTransacciones} ventas por RD${cierre.GranTotalIngresosRD:N2} ({cierre.GranTotalLibrasVendidas:N2} lb).");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al ejecutar el cierre diario para la fecha {Fecha}", dto?.FechaJornada);
            return Resultado<ResumenCierreDiarioDto>.Falla(
                "Ocurrió un inconveniente interno al generar el cierre diario.",
                new() { "No se pudo completar el cierre diario en este momento." },
                500);
        }
    }

    public async Task<Resultado<List<ResumenCierreDiarioDto>>> ObtenerHistorialCierresDiariosAsync(
        DateTime? fechaInicio = null,
        DateTime? fechaFin = null,
        int usuarioId = 1)
    {
        try
        {
            var (usuario, errorAuth) = await ValidarUsuarioAutorizadoVentasAsync(usuarioId);
            if (usuario == null)
            {
                return Resultado<List<ResumenCierreDiarioDto>>.NoAutorizado(errorAuth!);
            }

            var query = _context.CierresDiarios
                .AsNoTracking()
                .Include(c => c.UsuarioResponsable)
                .AsQueryable();

            if (fechaInicio.HasValue)
            {
                DateTime inicio = fechaInicio.Value.Date;
                query = query.Where(c => c.FechaJornada >= inicio);
            }

            if (fechaFin.HasValue)
            {
                DateTime finExclusivo = fechaFin.Value.Date.AddDays(1);
                query = query.Where(c => c.FechaJornada < finExclusivo);
            }

            var lista = await query
                .OrderByDescending(c => c.FechaJornada)
                .Select(c => new ResumenCierreDiarioDto
                {
                    CierreDiarioId = c.Id,
                    CodigoCierre = c.CodigoCierre,
                    CierreOficialGenerado = true,
                    FechaJornada = c.FechaJornada,
                    FechaHoraCierre = c.FechaHoraCierre,
                    TotalTransacciones = c.TotalTransacciones,
                    CantidadVentasViva = c.VentasIncluidas.Count(v => v.ModalidadComercial == ModalidadViva),
                    TotalLibrasModalidadViva = c.TotalLibrasModalidadViva,
                    TotalIngresosModalidadViva = c.TotalIngresosModalidadViva,
                    CantidadVentasProcesada = c.VentasIncluidas.Count(v => v.ModalidadComercial != ModalidadViva),
                    TotalLibrasModalidadProcesada = c.TotalLibrasModalidadProcesada,
                    TotalIngresosModalidadProcesada = c.TotalIngresosModalidadProcesada,
                    GranTotalLibrasVendidas = c.GranTotalLibrasVendidas,
                    GranTotalIngresosRD = c.GranTotalIngresosRD,
                    Moneda = "RD$",
                    ObservacionesCuadre = c.ObservacionesCuadre,
                    UsuarioResponsableId = c.UsuarioResponsableId,
                    NombreUsuarioResponsable = c.UsuarioResponsable.NombreCompleto
                })
                .ToListAsync();

            string mensaje = lista.Count == 0
                ? "No se encontraron cierres diarios registrados en el rango consultado."
                : $"Se obtuvieron {lista.Count} cierres diarios oficiales.";

            return Resultado<List<ResumenCierreDiarioDto>>.Ok(lista, mensaje);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar el historial de cierres diarios");
            return Resultado<List<ResumenCierreDiarioDto>>.Falla(
                "Ocurrió un inconveniente interno al consultar el historial de cierres diarios.",
                new() { "No se pudo obtener el listado de cierres diarios." },
                500);
        }
    }
}
