using FrotaApi.Domain.Entity;

namespace Test.Domain.Entities
{
    [TestClass]
    public class VehicleTest
    {
        [TestMethod]
        public void TestGetVehicle()
        {
            // Arrange
            var vehicle = new Vehicle
            {
                Id = 1,
                Name = "Ford",
                Model = "Fiesta",
                YearFabrication = 2020,
                Placa = "ABC1D23"
            };

            // Act & Assert
            Assert.AreEqual(1, vehicle.Id);
            Assert.AreEqual("Ford", vehicle.Name);
            Assert.AreEqual("Fiesta", vehicle.Model);
            Assert.AreEqual(2020, vehicle.YearFabrication);
            Assert.AreEqual("ABC1D23", vehicle.Placa);
        }
    }
}
