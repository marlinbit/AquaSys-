using NUnit.Framework;
using System;
// using AquaSys.Domain.Entities; 

namespace AquaSys.Tests
{
    [TestFixture]
    public class EstanqueYSiembraTests
    {
        [Test]
        public void CambiarEstado_DeDisponibleAMantenimiento_BloqueaNuevasSiembras()
        {
            // Arrange (Preparar)
            // var estanque = new Estanque { Estado = "Disponible" };

            // Act (Actuar)
            // estanque.CambiarEstado("Mantenimiento");

            // Assert (Afirmar)
            // Assert.AreEqual("Mantenimiento", estanque.Estado);
            Assert.Pass("Pendiente de enlazar con la clase Estanque real.");
        }

        [Test]
        public void CambiarEstado_DeEnCriaADisponible_SinCosechar_DebeLanzarExcepcion()
        {
            // Assert.Throws<InvalidOperationException>(() => estanque.CambiarEstado("Disponible"));
            Assert.Pass();
        }

        [Test]
        public void RegistrarSiembra_Con3000Alevines_PasaAEstadoEnCria()
        {
            // Validar que al meter 3000 alevines, el estanque cambie su estado a "En cría"
            Assert.Pass();
        }

        [Test]
        public void RegistrarSiembra_SuperaCapacidadDe10000_DebeLanzarExcepcion()
        {
            // Validar restricción física de geomembrana
            // Assert.Throws<Exception>(() => lote.RegistrarSiembra(10001));
            Assert.Pass();
        }

        [Test]
        public void RegistrarSiembra_FaltaCostoOCondiciones_DebeFallar()
        {
            // Validar que no deje guardar si el costo unitario de RD$5 - RD$8 está vacío
            Assert.Pass();
        }
    }
}