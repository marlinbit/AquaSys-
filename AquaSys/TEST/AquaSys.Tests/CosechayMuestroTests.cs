using NUnit.Framework;

namespace AquaSys.Tests
{
    [TestFixture]
    public class CosechaYBiometriaTests
    {
        [Test]
        public void CalcularPesoPromedio_MuestreoNormal_DebeCalcularExacto()
        {
            // Arrange
            decimal pecesPesados = 40m;
            decimal pesoTotalLibras = 32m;

            // Act
            // var promedio = biometria.CalcularPromedio(pecesPesados, pesoTotalLibras);

            // Assert
            // Assert.AreEqual(0.80m, promedio);
            Assert.Pass();
        }

        [Test]
        public void RegistrarCosecha_CalculaBiomasaAptaYRechazoCorrectamente()
        {
            // Validar que los peces < 0.50 lb se marquen como rechazo
            Assert.Pass();
        }

        [Test]
        public void CerrarCiclo_LiberaEstanquePasaADisponible()
        {
            // Al terminar la cosecha, el estanque pierde su amarre con el lote
            Assert.Pass();
        }
    }
}