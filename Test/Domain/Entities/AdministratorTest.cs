using AutoTrackMinimalApi.Domain.DTOs.Enuns;
using AutoTrackMinimalApi.Domain.Entity;

namespace Test.Domain.Entities
{
    [TestClass]
    public class AdministratorTest
    {
        [TestMethod]
        public void TestGetAdministrator()
        {
            var admin = new Administrator
            {
                Id = 1,
                Email = "admin@teste.com",
                PasswordHash = "hash-de-exemplo",
                Profile = Profile.Admin
            };

            Assert.AreEqual(1, admin.Id);
            Assert.AreEqual("admin@teste.com", admin.Email);
            Assert.AreEqual("hash-de-exemplo", admin.PasswordHash);
            Assert.AreEqual(Profile.Admin, admin.Profile);
        }
    }
}
