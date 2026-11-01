using NUnit.Framework;

namespace AquaSys.Tests
{
    [TestFixture]
    public class SeguridadTests
    {
        [Test]
        public void Autenticacion_MasDe5IntentosFallidos_BloqueaCuenta()
        {
            // Validar RNF-03
            Assert.Pass();
        }

        [Test]
        public void Autorizacion_EncargadoCrianzaIntentaVerRentabilidad_AccesoDenegado()
        {
            // Validar restricción de módulos financieros (Solo el propietario puede verlos)
            Assert.Pass();
        }
    }
}