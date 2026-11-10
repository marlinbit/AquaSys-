using System;
using AquaSys.Domain.Entities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AquaSys.Tests.CORE.DOMAIN;

[TestClass]
public class OxigenacionDomainTests
{
    [TestMethod]
    public void RegistroOxigenacion_CreacionNormal_FlujoContinuo()
    {
        // Arrange & Act
        var registro = new RegistroOxigenacion
        {
            EstanqueId = 1,
            UsuarioResponsableId = 2,
            FechaHoraChequeo = DateTime.Now,
            EquipoSupervisado = "Blower Principal 01",
            EstadoOperativo = "Óptimo",
            FlujoAireContinuo = true,
            DestacarAlertaRojaEnPanel = false
        };

        // Assert
        Assert.AreEqual("Óptimo", registro.EstadoOperativo);
        Assert.IsTrue(registro.FlujoAireContinuo);
        Assert.IsFalse(registro.DestacarAlertaRojaEnPanel);
    }

    [TestMethod]
    public void RegistroOxigenacion_ReporteAnomalia_ActivaAlertaRoja()
    {
        // Arrange & Act
        var registro = new RegistroOxigenacion
        {
            EstanqueId = 2,
            UsuarioResponsableId = 2,
            FechaHoraChequeo = DateTime.Now,
            EquipoSupervisado = "Blower 02 (Respaldo)",
            EstadoOperativo = "Falla",
            FlujoAireContinuo = false,
            DestacarAlertaRojaEnPanel = true,
            ObservacionIncidencia = "Baja presión en paleta difusora izquierda"
        };

        // Assert
        Assert.AreEqual("Falla", registro.EstadoOperativo);
        Assert.IsFalse(registro.FlujoAireContinuo);
        Assert.IsTrue(registro.DestacarAlertaRojaEnPanel);
        Assert.IsNotNull(registro.ObservacionIncidencia);
    }
}
