using FrotaApi.Domain;

namespace Test.Domain
{
    [TestClass]
    public class PlacaTest
    {
        [TestMethod]
        [DataRow("ABC1234")]
        [DataRow("abc-1234")]
        [DataRow("ABC1D23")]
        [DataRow("abc1d23")]
        [DataRow(" ABC 1D23 ")]
        public void Placa_Valida_AntigaEMercosul(string placa)
        {
            Assert.IsTrue(Placa.EhValida(placa));
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("AB1234")]
        [DataRow("ABCD123")]
        [DataRow("ABC12D3")]
        [DataRow("1234ABC")]
        [DataRow("ABC12345")]
        public void Placa_Invalida(string placa)
        {
            Assert.IsFalse(Placa.EhValida(placa));
        }

        [TestMethod]
        public void Placa_Normaliza_MaiusculasSemHifen()
        {
            Assert.AreEqual("ABC1D23", Placa.Normalizar("abc-1d23"));
            Assert.AreEqual("ABC1234", Placa.Normalizar(" abc 1234 "));
        }
    }
}
