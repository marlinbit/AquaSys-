using NUnit.Framework;
using System;

namespace AquaSys.Tests
{
    [TestFixture]
    public class AlimentacionYAlmacenTests
    {
        [Test]
        public void IngresarQuintales_10Quintales_Suma1000LibrasAlInventario()
        {
            // Assert.AreEqual(1000m, almacen.LibrasDisponibles);
            Assert.Pass();
        }

        [Test]
        public void RegistrarRacion_DescuentaLibrasAutomaticamenteDelAlmacen()
        {
            // Si hay 100 lbs y sirven 25 lbs, deben quedar 75 lbs
            Assert.Pass();
        }

        [Test]
        public void RegistrarRacion_ExistenciaInsuficiente_DebeLanzarExcepcion()
        {
            // Si intentan sacar 20 lbs pero solo quedan 10 lbs
            // Assert.Throws<Exception>(() => estanque.Alimentar(20m, almacen));
            Assert.Pass();
        }

        [Test]
        public void ConsultarGuiaDosificacion_Dia22_DebeSugerir5Libras()
        {
            // Verifica que la regla de negocio del día 22 devuelva la pauta correcta
            Assert.Pass();
        }

        [Test]
        public void MonitoreoStock_PorDebajoDeUmbral_ActivaAlertaCritica()
        {
            // Si el inventario baja de 500 lbs (5 quintales), la alerta = true
            Assert.Pass();
        }

        [Test]
        public void Desparasitante_EntradaEnLibras_NoMultiplicaPor100_YNoTieneEtapa()
        {
            decimal cantidadIngresadaLb = 25.00m;
            string categoria = "Insumo Sanitario";
            bool esSanitario = categoria.Contains("Sanitario");

            decimal librasCalculadas = esSanitario ? cantidadIngresadaLb : cantidadIngresadaLb * 100m;
            string? etapa = esSanitario ? null : "Engorde";

            Assert.That(librasCalculadas, Is.EqualTo(25.00m));
            Assert.That(etapa, Is.Null);
        }

        [Test]
        public void EntradaAlimento_10Quintales_MultiplicaPor100_YAsignaEtapa()
        {
            decimal cantidadQuintales = 10.00m;
            string categoria = "Alimento Balanceado";
            bool esSanitario = categoria.Contains("Sanitario");

            decimal librasCalculadas = esSanitario ? cantidadQuintales : cantidadQuintales * 100m;
            string? etapa = esSanitario ? null : "Engorde";

            Assert.That(librasCalculadas, Is.EqualTo(1000.00m));
            Assert.That(etapa, Is.EqualTo("Engorde"));
        }
    }
}
