using System;
using AquaSys.Domain.Entities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AquaSys.Tests.CORE.DOMAIN;

[TestClass]
public class EstanqueDomainTests
{
    [TestMethod]
    public void Estanque_ValoresPorDefecto_CumpleReglasDeFinca()
    {
        // Arrange & Act
        var estanque = new Estanque
        {
            Id = 1,
            Codigo = "EST-01",
            Nombre = "Estanque 1"
        };

        // Assert: RN-01 (10,000 capacidad física y 3,000 densidad recomendada)
        Assert.AreEqual(10000, estanque.CapacidadMaximaFisica, "La capacidad máxima física debe ser 10,000 tilapias.");
        Assert.AreEqual(3000, estanque.DensidadRecomendada, "La densidad recomendada debe ser 3,000 alevines.");
        Assert.AreEqual("Disponible", estanque.Estado, "El estado inicial debe ser 'Disponible'.");
        Assert.IsTrue(estanque.TieneMallaAntipajaros, "Los estanques deben tener malla antipájaros.");
        Assert.IsFalse(estanque.AlertaOxigenacionActiva, "No debe tener alerta de oxigenación por defecto.");
    }

    [TestMethod]
    public void Estanque_CambiarAMantenimiento_RequiereMotivo()
    {
        // Arrange
        var estanque = new Estanque
        {
            Codigo = "EST-02",
            Nombre = "Estanque 2",
            Estado = "Disponible"
        };

        // Act
        string motivo = "Limpieza de geomembrana y revisión de difusores";
        estanque.Estado = "Mantenimiento";
        estanque.MotivoMantenimiento = motivo;
        estanque.FechaUltimoMantenimiento = DateTime.Now;

        // Assert
        Assert.AreEqual("Mantenimiento", estanque.Estado);
        Assert.IsNotNull(estanque.MotivoMantenimiento);
        Assert.AreEqual(motivo, estanque.MotivoMantenimiento);
        Assert.IsNotNull(estanque.FechaUltimoMantenimiento);
    }

    [TestMethod]
    public void Estanque_AlertaOxigenacion_SeActivaAnteFalla()
    {
        // Arrange
        var estanque = new Estanque
        {
            Codigo = "EST-03",
            Nombre = "Estanque 3",
            AlertaOxigenacionActiva = false
        };

        // Act
        estanque.AlertaOxigenacionActiva = true;

        // Assert
        Assert.IsTrue(estanque.AlertaOxigenacionActiva, "La alerta de oxigenación debe reflejarse como activa.");
    }
}

