using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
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
                query = query.Where(v => v.EstanqueOrigenId == estanqueId.Value);
            }

            if (loteId.HasValue && loteId.Value > 0)
            {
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

            return Resultado<List<VentaDetalleDto>>.Ok(lista, $"Se encontraron {lista.Count} ventas registradas.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar historial de ventas");
            return Resultado<List<VentaDetalleDto>>.Falla("Error al consultar el historial de ventas.", new() { ex.Message }, 500);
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
}
