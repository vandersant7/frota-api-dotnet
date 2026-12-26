using AutoTrackMinimalApi.Domain.DTOs;
using AutoTrackMinimalApi.Domain.DTOs.Enuns;
using AutoTrackMinimalApi.Domain.Entity;
using AutoTrackMinimalApi.Domain.Services;
using AutoTrackMinimalApi.Infrastructure.Database;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Test.Domain.Services
{
    [TestClass]
    public class AdministratorServiceTest
    {
        private AppDbContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            return new AppDbContext(options);
        }

        private AdministratorServices CreateService(AppDbContext context) =>
            new AdministratorServices(context, new PasswordHasher<Administrator>());

        [TestMethod]
        public void TestGetAdministrator()
        {
            var context = CreateDbContext();
            var service = CreateService(context);
            service.Register(new Administrator
            {
                Email = "admin@getadmin.com",
                Profile = Profile.Admin
            }, "SenhaForte1");

            var result = service.GetAllAdmins(1);

            Assert.HasCount(1, result);
            Assert.AreEqual("admin@getadmin.com", result.First().Email);
        }

        [TestMethod]
        public void TestGetAllAdministrator()
        {
            var context = CreateDbContext();
            var service = CreateService(context);
            service.Register(new Administrator
            {
                Email = "admin1@test.com",
                Profile = Profile.Admin
            }, "SenhaForte1");
            service.Register(new Administrator
            {
                Email = "admin2@test.com",
                Profile = Profile.Admin
            }, "SenhaForte1");

            var admins = service.GetAllAdmins(0);

            Assert.HasCount(2, admins);
        }

        [TestMethod]
        public void Registro_NaoGravaSenhaEmTextoPuro()
        {
            var context = CreateDbContext();
            var service = CreateService(context);

            var admin = service.Register(new Administrator
            {
                Email = "admin2@teste.com",
                Profile = Profile.Admin
            }, "SenhaForte1");

            Assert.AreNotEqual("SenhaForte1", admin.PasswordHash);
            Assert.IsFalse(string.IsNullOrWhiteSpace(admin.PasswordHash));
            Assert.HasCount(1, service.GetAllAdmins(0));
        }

        [TestMethod]
        public void Login_ComSenhaCorreta_RetornaAdministrador()
        {
            var context = CreateDbContext();
            var service = CreateService(context);
            service.Register(new Administrator
            {
                Email = "login@test.com",
                Profile = Profile.Editor
            }, "SenhaForte1");

            var result = service.Login(new LoginDto { Email = "login@test.com", Senha = "SenhaForte1" });

            Assert.IsNotNull(result);
            Assert.AreEqual("login@test.com", result.Email);
        }

        [TestMethod]
        public void Login_ComSenhaErrada_Falha()
        {
            var context = CreateDbContext();
            var service = CreateService(context);
            service.Register(new Administrator
            {
                Email = "login@test.com",
                Profile = Profile.Editor
            }, "SenhaForte1");

            var result = service.Login(new LoginDto { Email = "login@test.com", Senha = "SenhaErrada1" });

            Assert.IsNull(result);
        }

        [TestMethod]
        public void Registro_ComEmailDuplicado_EhRecusado()
        {
            var context = CreateDbContext();
            var service = CreateService(context);
            service.Register(new Administrator
            {
                Email = "dup@test.com",
                Profile = Profile.Admin
            }, "SenhaForte1");

            Assert.ThrowsExactly<InvalidOperationException>(() =>
                service.Register(new Administrator
                {
                    Email = " DUP@test.com ",
                    Profile = Profile.Editor
                }, "OutraSenha1"));
        }
    }
}
