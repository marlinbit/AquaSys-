using System;
using AquaSys.Aplication.DTOs;
using AquaSys.Domain.Entities;

namespace AquaSys.Aplication.Utilities.Mappers;

public static class AquaSysMapperExtensions
{
    public static EstanqueResumenDto ToResumenDto(this Estanque estanque, string? loteVigente = null, int? poblacion = null)
    {
        return new EstanqueResumenDto
        {
            Id = estanque.Id,
            Codigo = estanque.Codigo,
            Nombre = estanque.Nombre,
            TipoMaterial = estanque.TipoMaterial,
            TieneMallaAntipajaros = estanque.TieneMallaAntipajaros,
            CapacidadMaximaFisica = estanque.CapacidadMaximaFisica,
            DensidadRecomendada = estanque.DensidadRecomendada,
            Estado = estanque.Estado,
            MotivoMantenimiento = estanque.MotivoMantenimiento,
            FechaUltimoMantenimiento = estanque.FechaUltimoMantenimiento,
            AlertaOxigenacionActiva = estanque.AlertaOxigenacionActiva,
            CodigoLoteVigente = loteVigente,
            PoblacionActual = poblacion
        };
    }

    public static InsumoResumenStockDto ToResumenStockDto(this Insumo insumo)
    {
        return new InsumoResumenStockDto
        {
            Id = insumo.Id,
            Codigo = insumo.Codigo,
            NombreProducto = insumo.NombreProducto,
            Categoria = insumo.Categoria,
            EtapaAlimento = insumo.EtapaAlimento,
            StockActualQuintales = insumo.StockActualQuintales,
            StockActualLibras = insumo.StockActualLibras,
            UmbralMinimoQuintales = insumo.UmbralMinimoQuintales,
            UmbralMinimoLibras = insumo.UmbralMinimoLibras,
            AlertaStockCriticoActiva = insumo.AlertaStockCriticoActiva,
            CostoReferenciaQuintal = insumo.CostoReferenciaQuintal,
            CostoPromedioPorLibra = insumo.CostoPromedioPorLibra,
            Activo = insumo.Activo
        };
    }

    public static ChequeoOxigenacionListadoDto ToListadoDto(this RegistroOxigenacion reg)
    {
        return new ChequeoOxigenacionListadoDto
        {
            Id = reg.Id,
            FechaHoraChequeo = reg.FechaHoraChequeo,
            CodigoEstanque = reg.Estanque?.Codigo ?? string.Empty,
            NombreEstanque = reg.Estanque?.Nombre ?? string.Empty,
            EstadoOperativo = reg.EstadoOperativo,
            EquipoSupervisado = reg.EquipoSupervisado,
            FlujoAireContinuo = reg.FlujoAireContinuo,
            DestacarAlertaRoja = reg.DestacarAlertaRojaEnPanel,
            Observacion = reg.ObservacionIncidencia,
            NombreResponsable = reg.UsuarioResponsable?.NombreCompleto ?? "Supervisor"
        };
    }

    public static string ObtenerClasificacionComercial(decimal pesoPromedioLb)
    {
        if (pesoPromedioLb < MuestreoBiometrico.PesoComercialMinimoLb)
        {
            return "Bajo peso comercial / Clasifica como rechazo (< 0.50 lb)";
        }
        if (pesoPromedioLb <= MuestreoBiometrico.PesoComercialMaximoLb)
        {
            return "Rango comercial óptimo (0.50 a 1.25 lb)";
        }
        return "Superior al rango comercial estándar (> 1.25 lb)";
    }

    public static string ObtenerMensajeEvaluacion(decimal pesoPromedioLb)
    {
        if (pesoPromedioLb < MuestreoBiometrico.PesoComercialMinimoLb)
        {
            return "ADVERTENCIA: El lote aún está por debajo del peso comercial mínimo (0.50 lb). Se clasificaría como rechazo si se cosecha hoy.";
        }
        if (pesoPromedioLb <= MuestreoBiometrico.PesoComercialMaximoLb)
        {
            return "El peso promedio calculado está dentro del rango comercial óptimo (0.50 a 1.25 lb) para cosecha y venta.";
        }
        return "AVISO: El lote supera el rango comercial estándar (1.25 lb). Se encuentra en categoría superior o jumbo.";
    }

    public static MuestreoBiometricoDetalleDto ToDetalleDto(this MuestreoBiometrico m, int? poblacionActual = null)
    {
        return new MuestreoBiometricoDetalleDto
        {
            Id = m.Id,
            EstanqueId = m.EstanqueId,
            CodigoEstanque = m.Estanque?.Codigo ?? string.Empty,
            NombreEstanque = m.Estanque?.Nombre ?? string.Empty,
            LoteId = m.LoteId,
            CodigoLote = m.Lote?.CodigoLote ?? string.Empty,
            FechaMuestreo = m.FechaMuestreo,
            DiasEdadLote = m.DiasEdadLote,
            NumeroPecesMuestra = m.NumeroPecesMuestra,
            PesoConjuntoMuestraLibras = m.PesoConjuntoMuestraLibras,
            PesoPromedioUnitarioLibras = m.PesoPromedioUnitarioLibras,
            DentroRangoComercialOptimo = m.DentroRangoComercialOptimo,
            AlertaPesoInsuficiente = m.AlertaPesoInsuficiente,
            ClasificacionComercial = ObtenerClasificacionComercial(m.PesoPromedioUnitarioLibras),
            MensajeEvaluacion = ObtenerMensajeEvaluacion(m.PesoPromedioUnitarioLibras),
            GananciaPesoRespectoAnteriorLb = m.GananciaPesoRespectoAnteriorLb,
            PecesDevueltosVivosAlAgua = m.PecesDevueltosVivosAlAgua,
            PoblacionActualLote = poblacionActual ?? m.Lote?.PoblacionActualEstimada ?? 0,
            Observaciones = m.Observaciones,
            UsuarioOperarioId = m.UsuarioOperarioId,
            NombreOperario = m.UsuarioOperario?.NombreCompleto ?? "Encargado de Crianza",
            FechaRegistro = m.FechaCreacion
        };
    }

    // =========================================================================
    // HU-12: Mappers de Comprobante de Venta y Cierre Diario
    // =========================================================================

    public const string NombreNegocioPorDefecto = "Pescadería Santana (Finca Santana)";
    public const string DireccionNegocioPorDefecto = "Colonia Plaza Cacique, Finca Santana, Neyba, Provincia Baoruco, República Dominicana";
    public const string TelefonoNegocioPorDefecto = "(829) 657-9408";

    public static ComprobanteVentaDto ToComprobanteDto(
        this Venta venta,
        ConfiguracionGranja? config = null,
        bool esCopia = false,
        DateTime? fechaHoraEmision = null)
    {
        return new ComprobanteVentaDto
        {
            NombreNegocio = !string.IsNullOrWhiteSpace(config?.NombreComercial)
                ? config.NombreComercial
                : NombreNegocioPorDefecto,
            DireccionNegocio = !string.IsNullOrWhiteSpace(config?.DireccionFisica)
                ? config.DireccionFisica
                : DireccionNegocioPorDefecto,
            TelefonoNegocio = !string.IsNullOrWhiteSpace(config?.TelefonoContacto)
                ? config.TelefonoContacto
                : TelefonoNegocioPorDefecto,
            TipoDocumento = "Comprobante Interno de Despacho (No fiscal / Sin e-CF)",
            VentaId = venta.Id,
            FolioUnicoComprobante = venta.FolioUnicoComprobante,
            FechaHoraVenta = venta.FechaHoraVenta,
            FechaHoraEmision = fechaHoraEmision ?? DateTime.Now,
            EsCopia = esCopia,
            LeyendaImpresion = esCopia ? "Copia" : "Original",
            NumeroReimpresion = esCopia ? venta.CantidadReimpresiones : 0,
            CantidadReimpresionesTotales = venta.CantidadReimpresiones,
            NombreCliente = venta.NombreCliente,
            TipoVenta = venta.TipoVenta,
            CodigoEstanque = venta.EstanqueOrigen?.Codigo ?? string.Empty,
            CodigoLote = venta.LoteOrigen?.CodigoLote ?? string.Empty,
            ModalidadComercial = venta.ModalidadComercial,
            LibrasVendidas = venta.LibrasPesadas,
            PrecioPorLibra = venta.PrecioPorLibra,
            TotalPagadoRD = venta.TotalPagado,
            Moneda = "RD$",
            NombreUsuarioDespacho = venta.UsuarioDespacho?.NombreCompleto ?? "Encargado de Ventas / Despacho",
            NotaPie = esCopia
                ? $"COPIA #{venta.CantidadReimpresiones} — Comprobante interno de despacho. Pescadería Santana."
                : "ORIGINAL — Gracias por su compra en Pescadería Santana. Comprobante interno de despacho."
        };
    }

    public static VentaResumenCierreDto ToResumenCierreItemDto(this Venta venta)
    {
        return new VentaResumenCierreDto
        {
            VentaId = venta.Id,
            FolioUnicoComprobante = venta.FolioUnicoComprobante,
            FechaHoraVenta = venta.FechaHoraVenta,
            NombreCliente = venta.NombreCliente,
            ModalidadComercial = venta.ModalidadComercial,
            LibrasPesadas = venta.LibrasPesadas,
            PrecioPorLibra = venta.PrecioPorLibra,
            TotalPagadoRD = venta.TotalPagado,
            CantidadReimpresiones = venta.CantidadReimpresiones
        };
    }

    public static ResumenCierreDiarioDto ToResumenCierreDto(
        this CierreDiario cierre,
        System.Collections.Generic.List<VentaResumenCierreDto>? detalleVentas = null,
        int? cantidadVentasViva = null,
        int? cantidadVentasProcesada = null)
    {
        var items = detalleVentas ?? new System.Collections.Generic.List<VentaResumenCierreDto>();
        int cantViva = cantidadVentasViva ?? items.FindAll(v => string.Equals(v.ModalidadComercial, "Viva", StringComparison.OrdinalIgnoreCase)).Count;
        int cantProc = cantidadVentasProcesada ?? items.FindAll(v => !string.Equals(v.ModalidadComercial, "Viva", StringComparison.OrdinalIgnoreCase)).Count;

        return new ResumenCierreDiarioDto
        {
            CierreDiarioId = cierre.Id > 0 ? cierre.Id : null,
            CodigoCierre = string.IsNullOrWhiteSpace(cierre.CodigoCierre) ? null : cierre.CodigoCierre,
            CierreOficialGenerado = cierre.Id > 0,
            FechaJornada = cierre.FechaJornada.Date,
            FechaHoraCierre = cierre.Id > 0 ? cierre.FechaHoraCierre : null,
            TotalTransacciones = cierre.TotalTransacciones,
            CantidadVentasViva = cantViva,
            TotalLibrasModalidadViva = cierre.TotalLibrasModalidadViva,
            TotalIngresosModalidadViva = cierre.TotalIngresosModalidadViva,
            CantidadVentasProcesada = cantProc,
            TotalLibrasModalidadProcesada = cierre.TotalLibrasModalidadProcesada,
            TotalIngresosModalidadProcesada = cierre.TotalIngresosModalidadProcesada,
            GranTotalLibrasVendidas = cierre.GranTotalLibrasVendidas,
            GranTotalIngresosRD = cierre.GranTotalIngresosRD,
            Moneda = "RD$",
            ObservacionesCuadre = cierre.ObservacionesCuadre,
            UsuarioResponsableId = cierre.UsuarioResponsableId > 0 ? cierre.UsuarioResponsableId : null,
            NombreUsuarioResponsable = cierre.UsuarioResponsable?.NombreCompleto,
            DetalleVentas = items
        };
    }
}
