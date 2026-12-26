using System.Net;
using System.Net.Http.Json;
using AutoTrackMinimalApi.Domain.DTOs;
using AutoTrackMinimalApi.Domain.DTOs.Enuns;
using AutoTrackMinimalApi.Domain.Entity;
using AutoTrackMinimalApi.Domain.ModelViews;
using AutoTrackMinimalApi.Infrastructure.Database;
using AutoTrackMinimalApi.Infrastructure.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Test.Infrastructure.Database;

namespace Test.Requests
{
    [TestClass]
    public class LoginTestsMSTest
    {
        private static CustomWebApplicationFactory? _factory;
        private static HttpClient? _client;

        [ClassInitialize]
        public static void ClassInit(TestContext context)
        {
            _factory = new CustomWebApplicationFactory();
            _client = _factory.CreateClient();

            using var scope = _factory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if (!dbContext.Administrators.Any(a => a.Email == "admin@test.com"))
            {
                var services = scope.ServiceProvider.GetRequiredService<IAdministratorServices>();
                services.Register(new Administrator
                {
                    Email = "admin@test.com",
                    Profile = Profile.Admin
                }, "P@ssw0rd");
            }
        }

        [ClassCleanup]
        public static void ClassCleanup()
        {
            _client?.Dispose();
            _factory?.Dispose();
        }

        [TestMethod]
        public async Task Login_Retorna_Token_Quando_Credenciais_Validas()
        {
            Assert.IsNotNull(_client);
            var loginDto = new LoginDto { Email = "admin@test.com", Senha = "P@ssw0rd" };

            var response = await _client.PostAsJsonAsync("/administrator/login", loginDto);
            response.EnsureSuccessStatusCode();

            var loginResult = await response.Content.ReadFromJsonAsync<AdmLoggedInDto>();

            Assert.IsNotNull(loginResult, "O resultado do login não pode ser nulo.");
            Assert.IsFalse(string.IsNullOrEmpty(loginResult.Token), "O token não foi retornado.");
        }

        [TestMethod]
        public async Task Login_ComSenhaErrada_Retorna_Unauthorized()
        {
            Assert.IsNotNull(_client);
            var loginDto = new LoginDto { Email = "admin@test.com", Senha = "senha-errada" };

            var response = await _client.PostAsJsonAsync("/administrator/login", loginDto);

            Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }
}
