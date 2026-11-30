using AquaSys.Domain.Exceptions;
using AquaSys.Domain.ValueObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AquaSys.Tests.CORE.DOMAIN.ValueObjects;

[TestClass]
public class ValueObjectsDomainTests
{
    [TestMethod]
    public void CodigoEstanqueVO_FormatoValido_NormalizaMayusculas()
    {
        var vo = new CodigoEstanqueVO(" est-01 ");
        Assert.AreEqual("EST-01", vo.Valor);
    }

    [TestMethod]
    public void CodigoEstanqueVO_FormatoInvalido_LanzaValidacionDominioException()
    {
        Assert.ThrowsExactly<ValidacionDominioException>(() => new CodigoEstanqueVO("ESTANQUE-1"));
    }

    [TestMethod]
    public void FolioComprobanteVO_FormatoValido_CreaInstanciaCorrecta()
    {
        var vo = new FolioComprobanteVO("vta-20261129-001");
        Assert.AreEqual("VTA-20261129-001", vo.Valor);
    }

    [TestMethod]
    public void FolioComprobanteVO_FormatoInvalido_LanzaValidacionDominioException()
    {
        Assert.ThrowsExactly<ValidacionDominioException>(() => new FolioComprobanteVO("FAC-001"));
    }

    [TestMethod]
    public void TelefonoVO_ConFormatoDominicano_ExtraeDiezDigitos()
    {
        var vo = new TelefonoVO("(829) 657-9408");
        Assert.AreEqual("8296579408", vo.Valor);
    }

    [TestMethod]
    public void TelefonoVO_LongitudInvalida_LanzaValidacionDominioException()
    {
        Assert.ThrowsExactly<ValidacionDominioException>(() => new TelefonoVO("829-123"));
    }
}
