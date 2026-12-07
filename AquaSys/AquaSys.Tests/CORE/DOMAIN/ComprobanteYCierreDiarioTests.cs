using System;
using System.Collections.Generic;
using AquaSys.Aplication.Result;
using AquaSys.Aplication.Utilities.Mappers;
using AquaSys.Domain.Entities;
using AquaSys.Domain.Exceptions;
using AquaSys.Domain.ValueObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AquaSys.Tests.CORE.DOMAIN;

/// <summary>
/// Pruebas unitarias para HU-12:
/// Generación e impresión de comprobante interno de venta (Original y Copia)
/// y resumen / cuadre de cierre diario por modalidad comercial en RD$ (RNF-05).
/// </summary>
[TestClass]
public class ComprobanteYCierreDiarioTests
{
    private static Venta CrearVentaConfirmada(
        int id = 1,
        string folio = "VTA-20261201-001",
        string modalidad = "Viva",
        decimal libras = 50.00m,
        decimal precioPorLibra = 120.00m,
        string cliente = "Restaurante Neyba Seafood SRL")
    {
        return new Venta
        {
            Id = id,
            FolioUnicoComprobante = folio,
            FechaHoraVenta = new DateTime(2026, 12, 1, 10, 30, 0),
            EstanqueOrigenId = 1,
            EstanqueOrigen = new Estanque { Id = 1, Codigo = "EST-01", Nombre = "Estanque 1" },
            LoteOrigenId = 1,
            LoteOrigen = new Lote { Id = 1, CodigoLote = "LOT-202606-001" },
            NombreCliente = cliente,
            TipoVenta = "Al detalle",
            ModalidadComercial = modalidad,
            LibrasPesadas = libras,
            PrecioPorLibra = precioPorLibra,
            TotalPagado = Math.Round(libras * precioPorLibra, 2, MidpointRounding.AwayFromZero),
            ComprobanteEmitido = true,
            CantidadReimpresiones = 0,
            LeyendaImpresionActual = "Original",
            UsuarioDespachoId = 3,
            UsuarioDespacho = new Usuario { Id = 3, NombreCompleto = "Encargado de Ventas", Rol = "Encargado de Ventas" }
        };
    }

    [TestMethod]
    public void Comprobante_EmisionOriginal_ConConfiguracionGranja_DatosCompletos_Escenario1()
    {
        var config = new ConfiguracionGranja
        {
            NombreComercial = "Pescadería Santana (Finca Santana)",
            DireccionFisica = "Colonia Plaza Cacique, Finca Santana, Neyba, Provincia Baoruco, República Dominicana",
            TelefonoContacto = "(829) 657-9408"
        };
        var venta = CrearVentaConfirmada(
            folio: "VTA-20261201-001",
            modalidad: "Viva",
            libras: 50.00m,
            precioPorLibra: 120.00m);

        var folioVo = new FolioComprobanteVO(venta.FolioUnicoComprobante);
        var comprobante = venta.ToComprobanteDto(config, esCopia: false);

        Assert.IsTrue(venta.EsAptaParaComprobante());
        Assert.AreEqual("Pescadería Santana (Finca Santana)", comprobante.NombreNegocio);
        StringAssert.Contains(comprobante.DireccionNegocio, "Colonia Plaza Cacique");
        Assert.AreEqual("(829) 657-9408", comprobante.TelefonoNegocio);
        Assert.AreEqual(folioVo.Valor, comprobante.FolioUnicoComprobante);
        Assert.AreEqual("Viva", comprobante.ModalidadComercial);
        Assert.AreEqual(50.00m, comprobante.LibrasVendidas);
        Assert.AreEqual(120.00m, comprobante.PrecioPorLibra);
        Assert.AreEqual(6000.00m, comprobante.TotalPagadoRD);
        Assert.AreEqual("RD$", comprobante.Moneda);
        Assert.IsFalse(comprobante.EsCopia);
        Assert.AreEqual("Original", comprobante.LeyendaImpresion);
        Assert.AreEqual(0, comprobante.NumeroReimpresion);
    }

    [TestMethod]
    public void Comprobante_EmisionOriginal_SinConfiguracionGranja_UsaValoresPorDefecto_Escenario1()
    {
        var venta = CrearVentaConfirmada(
            folio: "VTA-20261201-002",
            modalidad: "Procesada / Fresca",
            libras: 10.00m,
            precioPorLibra: 170.00m);

        var comprobante = venta.ToComprobanteDto(config: null, esCopia: false);

        Assert.AreEqual("Pescadería Santana (Finca Santana)", comprobante.NombreNegocio);
        StringAssert.Contains(comprobante.DireccionNegocio, "Neyba, Provincia Baoruco");
        Assert.AreEqual("(829) 657-9408", comprobante.TelefonoNegocio);
        Assert.AreEqual("Procesada / Fresca", comprobante.ModalidadComercial);
        Assert.AreEqual(1700.00m, comprobante.TotalPagadoRD);
        Assert.AreEqual("Original", comprobante.LeyendaImpresion);
        Assert.IsFalse(comprobante.EsCopia);
    }

    [TestMethod]
    public void Comprobante_Reimpresion_MarcaLeyendaCopiaYSinAlterarMonto_Escenario2()
    {
        var venta = CrearVentaConfirmada(libras: 25.50m, precioPorLibra: 120.00m);
        decimal montoOriginal = venta.TotalPagado;
        decimal librasOriginales = venta.LibrasPesadas;
        DateTime horaReimpresion1 = new DateTime(2026, 12, 1, 11, 0, 0);
        DateTime horaReimpresion2 = new DateTime(2026, 12, 1, 11, 15, 0);

        venta.RegistrarReimpresion(horaReimpresion1);
        var copia1 = venta.ToComprobanteDto(null, esCopia: true, fechaHoraEmision: horaReimpresion1);

        venta.RegistrarReimpresion(horaReimpresion2);
        var copia2 = venta.ToComprobanteDto(null, esCopia: true, fechaHoraEmision: horaReimpresion2);

        Assert.AreEqual("Copia", venta.LeyendaImpresionActual);
        Assert.AreEqual(2, venta.CantidadReimpresiones);
        Assert.AreEqual(horaReimpresion2, venta.FechaUltimaReimpresion);
        Assert.IsTrue(copia1.EsCopia);
        Assert.AreEqual("Copia", copia1.LeyendaImpresion);
        Assert.AreEqual(1, copia1.NumeroReimpresion);
        Assert.IsTrue(copia2.EsCopia);
        Assert.AreEqual("Copia", copia2.LeyendaImpresion);
        Assert.AreEqual(2, copia2.NumeroReimpresion);
        Assert.AreEqual(2, copia2.CantidadReimpresionesTotales);
        Assert.AreEqual(montoOriginal, venta.TotalPagado);
        Assert.AreEqual(librasOriginales, venta.LibrasPesadas);
        Assert.AreEqual(montoOriginal, copia2.TotalPagadoRD);
    }

    [TestMethod]
    public void CierreDiario_CalculaTotalesPorModalidadYGranTotalConExactitudDecimal_Escenario3()
    {
        var ventasDelDia = new List<Venta>
        {
            CrearVentaConfirmada(1, "VTA-20261201-001", "Viva", 50.25m, 120.00m),
            CrearVentaConfirmada(2, "VTA-20261201-002", "Viva", 30.75m, 115.00m),
            CrearVentaConfirmada(3, "VTA-20261201-003", "Procesada / Fresca", 10.50m, 170.00m),
            CrearVentaConfirmada(4, "VTA-20261201-004", "Procesada / Fresca", 15.25m, 170.00m)
        };

        var cierre = new CierreDiario
        {
            Id = 1,
            CodigoCierre = "CIE-20261201-001",
            FechaJornada = new DateTime(2026, 12, 1),
            FechaHoraCierre = new DateTime(2026, 12, 1, 18, 0, 0),
            UsuarioResponsableId = 3,
            UsuarioResponsable = new Usuario { Id = 3, NombreCompleto = "Encargado de Ventas", Rol = "Encargado de Ventas" }
        };

        cierre.CalcularTotalesDesdeVentas(ventasDelDia);
        var detalleDtos = ventasDelDia.ConvertAll(v => v.ToResumenCierreItemDto());
        var resumenDto = cierre.ToResumenCierreDto(detalleDtos);

        Assert.AreEqual(81.00m, cierre.TotalLibrasModalidadViva);
        Assert.AreEqual(9566.25m, cierre.TotalIngresosModalidadViva);
        Assert.AreEqual(2, resumenDto.CantidadVentasViva);
        Assert.AreEqual(25.75m, cierre.TotalLibrasModalidadProcesada);
        Assert.AreEqual(4377.50m, cierre.TotalIngresosModalidadProcesada);
        Assert.AreEqual(2, resumenDto.CantidadVentasProcesada);
        Assert.AreEqual(4, cierre.TotalTransacciones);
        Assert.AreEqual(106.75m, cierre.GranTotalLibrasVendidas);
        Assert.AreEqual(13943.75m, cierre.GranTotalIngresosRD);
        Assert.IsTrue(resumenDto.CierreOficialGenerado);
        Assert.AreEqual("CIE-20261201-001", resumenDto.CodigoCierre);
        Assert.AreEqual(4, resumenDto.DetalleVentas.Count);
    }

    [TestMethod]
    public void CierreDiario_DiaSinVentas_TotalesCeroYMensajeControlado()
    {
        DateTime fechaSinVentas = new DateTime(2026, 12, 2);
        var cierre = new CierreDiario { FechaJornada = fechaSinVentas };

        cierre.CalcularTotalesDesdeVentas(new List<Venta>());
        string mensajeBloqueo = MensajesDominio.SinVentasParaCierreDiario(fechaSinVentas);

        Assert.AreEqual(0, cierre.TotalTransacciones);
        Assert.AreEqual(0.00m, cierre.TotalLibrasModalidadViva);
        Assert.AreEqual(0.00m, cierre.TotalIngresosModalidadViva);
        Assert.AreEqual(0.00m, cierre.TotalLibrasModalidadProcesada);
        Assert.AreEqual(0.00m, cierre.TotalIngresosModalidadProcesada);
        Assert.AreEqual(0.00m, cierre.GranTotalLibrasVendidas);
        Assert.AreEqual(0.00m, cierre.GranTotalIngresosRD);
        StringAssert.Contains(mensajeBloqueo, "02/12/2026");
        StringAssert.Contains(mensajeBloqueo, "No es posible generar un cierre diario vacío");
    }

    [TestMethod]
    public void Comprobante_VentaNoConfirmada_LanzaVentaInvalidaException()
    {
        var ventaIncompleta = CrearVentaConfirmada(id: 99);
        ventaIncompleta.ComprobanteEmitido = false;

        Assert.IsFalse(ventaIncompleta.EsAptaParaComprobante());
        var ex = Assert.ThrowsExactly<VentaInvalidaException>(() =>
        {
            ventaIncompleta.RegistrarReimpresion(DateTime.Now);
        });

        Assert.AreEqual("RN-08", ex.CodigoError);
        StringAssert.Contains(ex.Message, "no se encuentra confirmada");
    }

    [TestMethod]
    public void ComprobanteYCierre_ErroresNegocio_MensajesControladosSinExponerBD()
    {
        var resNoEncontrada = Resultado.NoEncontrado(MensajesDominio.VentaNoEncontrada(9999));
        var resDuplicado = Resultado.Falla(
            MensajesDominio.CierreDiarioYaRegistrado(new DateTime(2026, 12, 1), "CIE-20261201-001"),
            null,
            409,
            "HU-12");
        var resAcceso = Resultado.NoAutorizado(MensajesDominio.AccesoDenegadoVentasYCierre("Encargado de Crianza"));

        Assert.AreEqual(404, resNoEncontrada.CodigoEstado);
        StringAssert.Contains(resNoEncontrada.Mensaje, "#9999");
        Assert.IsFalse(resNoEncontrada.Mensaje.Contains("SQL", StringComparison.OrdinalIgnoreCase));

        Assert.AreEqual(409, resDuplicado.CodigoEstado);
        StringAssert.Contains(resDuplicado.Mensaje, "CIE-20261201-001");
        StringAssert.Contains(resDuplicado.Mensaje, "duplicados");

        Assert.AreEqual(403, resAcceso.CodigoEstado);
        StringAssert.Contains(resAcceso.Mensaje, "Encargado de Crianza");
    }
}
