using FrotaApi.Domain.DTOs;
using FrotaApi.Domain.DTOs.Enuns;
using FrotaApi.Domain.Entity;
using FrotaApi.Domain.Services;
using FrotaApi.Infrastructure.Database;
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
        public async Task TestGetAdministrator()
        {
            var context = CreateDbContext();
            var service = CreateService(context);
            await service.RegisterAsync(new Administrator
            {
                Email = "admin@getadmin.com",
                Profile = Profile.Admin
            }, "SenhaForte1");

            var result = await service.GetAllAdminsAsync(1, 10);

            Assert.AreEqual(1, result.Total);
            Assert.AreEqual("admin@getadmin.com", result.Itens.First().Email);
        }

        [TestMethod]
        public async Task TestGetAllAdministrator()
        {
            var context = CreateDbContext();
            var service = CreateService(context);
            await service.RegisterAsync(new Administrator
            {
                Email = "admin1@test.com",
                Profile = Profile.Admin
            }, "SenhaForte1");
            await service.RegisterAsync(new Administrator
            {
                Email = "admin2@test.com",
                Profile = Profile.Admin
            }, "SenhaForte1");

            var admins = await service.GetAllAdminsAsync(1, 10);

            Assert.AreEqual(2, admins.Total);
        }

        [TestMethod]
        public async Task Registro_NaoGravaSenhaEmTextoPuro()
        {
            var context = CreateDbContext();
            var service = CreateService(context);

            var admin = await service.RegisterAsync(new Administrator
            {
                Email = "admin2@teste.com",
                Profile = Profile.Admin
            }, "SenhaForte1");

            Assert.AreNotEqual("SenhaForte1", admin.PasswordHash);
            Assert.IsFalse(string.IsNullOrWhiteSpace(admin.PasswordHash));
            Assert.AreEqual(1, (await service.GetAllAdminsAsync(1, 10)).Total);
        }

        [TestMethod]
        public async Task Login_ComSenhaCorreta_RetornaAdministrador()
        {
            var context = CreateDbContext();
            var service = CreateService(context);
            await service.RegisterAsync(new Administrator
            {
                Email = "login@test.com",
                Profile = Profile.Editor
            }, "SenhaForte1");

            var result = await service.LoginAsync(new LoginDto { Email = "login@test.com", Senha = "SenhaForte1" });

            Assert.IsNotNull(result);
            Assert.AreEqual("login@test.com", result.Email);
        }

        [TestMethod]
        public async Task Login_ComSenhaErrada_Falha()
        {
            var context = CreateDbContext();
            var service = CreateService(context);
            await service.RegisterAsync(new Administrator
            {
                Email = "login@test.com",
                Profile = Profile.Editor
            }, "SenhaForte1");

            var result = await service.LoginAsync(new LoginDto { Email = "login@test.com", Senha = "SenhaErrada1" });

            Assert.IsNull(result);
        }

        [TestMethod]
        public async Task Registro_ComEmailDuplicado_EhRecusado()
        {
            var context = CreateDbContext();
            var service = CreateService(context);
            await service.RegisterAsync(new Administrator
            {
                Email = "dup@test.com",
                Profile = Profile.Admin
            }, "SenhaForte1");

            await Assert.ThrowsExactlyAsync<FrotaApi.Domain.Exceptions.ConflitoException>(async () =>
                await service.RegisterAsync(new Administrator
                {
                    Email = " DUP@test.com ",
                    Profile = Profile.Editor
                }, "OutraSenha1"));
        }
    }
}
