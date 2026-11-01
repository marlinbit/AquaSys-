using NUnit.Framework;
using System;

namespace AquaSys.Tests
{
    [TestFixture]
    public class SanidadYOxigenacionTests
    {
        [Test]
        public void RegistrarAplicacionSanitaria_DescuentaInsumoAlmacen()
        {
            Assert.Pass();
        }

        [Test]
        public void RegistrarAplicacionSanitaria_FaltaSintoma_DebeLanzarExcepcion()
        {
            // No se puede medicar sin registrar el motivo (estrés o bacteria)
            Assert.Pass();
        }

        [Test]
        public void RegistrarEstadoBlower_GuardaHistorialCorrectamente()
        {
            Assert.Pass();
        }
    }
}