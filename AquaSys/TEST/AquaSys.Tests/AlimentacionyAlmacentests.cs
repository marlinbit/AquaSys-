using NUnit.Framework;
using AquaSys.Domain.Entities;
using System;

namespace AquaSys.Tests
{
    [TestFixture]
    public class AlimentacionYAlmacenTests
    {
        [Test]
        public void IngresarQuintales_10Quintales_Suma1000LibrasAlInventario()
        {
            // 1. PREPARAR: Creamos un insumo vacío y una compra de 10 quintales
            var insumoAlimento = new Insumo
            {
                Categoria = "Alimento Balanceado",
                StockActualLibras = 0,
                StockActualQuintales = 0
            };

            var nuevaCompra = new EntradaAlmacen
            {
                TipoEntrada = "Alimento por Quintales",
                CantidadQuintales = 10m,
                CostoUnitario = 3600m
            };

            // 2. ACTUAR: Ejecutamos la función que vamos a programar en el Paso 2
            insumoAlimento.RegistrarEntrada(nuevaCompra);

            // 3. AFIRMAR: Verif// 3. AFIRMAR: Verificamos que las matemáticas del sistema sean perfectas
            // 3. AFIRMAR: Verificamos que las matemáticas del sistema sean perfectas
            Assert.That(nuevaCompra.CantidadLibrasSumadas, Is.EqualTo(1000m));
            Assert.That(nuevaCompra.CostoTotalGasto, Is.EqualTo(36000m));
            Assert.That(insumoAlimento.StockActualLibras, Is.EqualTo(1000m));
            Assert.That(insumoAlimento.StockActualQuintales, Is.EqualTo(10m));
        }

        [Test]
        public void IngresarQuintales_CantidadCero_DebeLanzarError()
        {
            var insumo = new Insumo();
            var compraInvalida = new EntradaAlmacen { CantidadQuintales = 0m, CostoUnitario = 3600m };

            // Verifica que el sistema rechace compras de 0 quintales
            Assert.Throws<ArgumentException>(() => insumo.RegistrarEntrada(compraInvalida));
        }
    }
}