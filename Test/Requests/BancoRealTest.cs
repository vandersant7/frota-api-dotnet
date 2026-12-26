using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FrotaApi.Domain.DTOs;
using FrotaApi.Domain.DTOs.Enuns;
using FrotaApi.Domain.Entity;
using FrotaApi.Domain.Interfaces;
using FrotaApi.Domain.ModelViews;
using FrotaApi.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Test.Infrastructure.Database;

namespace Test.Requests
{
    /// <summary>
    /// Provas que só valem contra PostgreSQL real: índices únicos e busca
    /// traduzida para SQL. Rodam no CI (FROTA_TEST_ADMIN_CONNECTION
    /// definida); localmente, sem banco, ficam inconclusivos de forma
    /// declarada em vez de fingir cobertura.
    /// </summary>
    [TestClass]
    public class BancoRealTest
    {
        private static CustomWebApplicationFactory? _factory;
        private static HttpClient? _adminClient;

        [ClassInitialize]
        public static async Task ClassInit(TestContext context)
        {
            _factory = new CustomWebApplicationFactory();
            if (!_factory.UsaPostgreSqlReal)
            {
                return;
            }

            using (var scope = _factory.Services.CreateScope())
            {
                var services = scope.ServiceProvider
                    .GetRequiredService<IAdministratorServices>();
                await services.RegisterAsync(new Administrator
                {
                    Email = "admin@bancoreal.com",
                    Profile = Profile.Admin
                }, "P@ssw0rd");
            }

            var client = _factory.CreateClient();
            var response = await client.PostAsJsonAsync("/auth/login",
                new LoginDto { Email = "admin@bancoreal.com", Senha = "P@ssw0rd" });
            response.EnsureSuccessStatusCode();
            var login = await response.Content.ReadFromJsonAsync<AdmLoggedInDto>();
            Assert.IsNotNull(login?.Token);
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", login.Token);
            _adminClient = client;
        }

        [ClassCleanup]
        public static void ClassCleanup()
        {
            _adminClient?.Dispose();
            _factory?.Dispose();
        }

        private static void ExigirBancoReal()
        {
            if (_factory is null || !_factory.UsaPostgreSqlReal)
            {
                Assert.Inconclusive(
                    "Requer PostgreSQL real: defina FROTA_TEST_ADMIN_CONNECTION " +
                    "(o CI define). Localmente este teste não prova nada.");
            }
        }

        [TestMethod]
        public async Task IndiceUnicoDePlaca_EhImpostoPeloBanco()
        {
            ExigirBancoReal();
            Assert.IsNotNull(_factory);

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var primeiro = new Vehicle();
            primeiro.AtualizarDados("Fiat", "Uno", 2020, "UNQ1A11");
            db.Vehicles.Add(primeiro);
            await db.SaveChangesAsync();

            // Direto no DbContext, sem a pré-checagem do serviço: quem recusa
            // é o índice único do PostgreSQL.
            var segundo = new Vehicle();
            segundo.AtualizarDados("Fiat", "Palio", 2021, "UNQ1A11");
            db.Vehicles.Add(segundo);
            await Assert.ThrowsExactlyAsync<DbUpdateException>(
                async () => await db.SaveChangesAsync());
        }

        [TestMethod]
        public async Task IndiceUnicoDeEmail_EhImpostoPeloBanco()
        {
            ExigirBancoReal();
            Assert.IsNotNull(_factory);

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Administrators.Add(new Administrator
            {
                Email = "unico@bancoreal.com",
                PasswordHash = "hash-de-teste",
                Profile = Profile.Editor
            });
            await db.SaveChangesAsync();

            db.Administrators.Add(new Administrator
            {
                Email = "unico@bancoreal.com",
                PasswordHash = "outro-hash-de-teste",
                Profile = Profile.Admin
            });
            await Assert.ThrowsExactlyAsync<DbUpdateException>(
                async () => await db.SaveChangesAsync());
        }

        [TestMethod]
        public async Task BuscaSemAcento_TraduzParaSqlEEncontra()
        {
            ExigirBancoReal();
            Assert.IsNotNull(_adminClient);

            var criar = await _adminClient.PostAsJsonAsync("/veiculos", new VehicleDTO
            {
                Nome = "Caminhão Aéreo",
                Modelo = "Ônibus",
                AnoFabricacao = 2023,
                Placa = "SQL2B22"
            });
            Assert.AreEqual(HttpStatusCode.Created, criar.StatusCode);

            var busca = await _adminClient.GetAsync("/veiculos?busca=caminhao aereo");
            Assert.AreEqual(HttpStatusCode.OK, busca.StatusCode);
            var corpo = await busca.Content.ReadAsStringAsync();
            StringAssert.Contains(corpo, "SQL2B22");
        }
    }
}
