using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FrotaApi.Domain.DTOs;
using FrotaApi.Domain.DTOs.Enuns;
using FrotaApi.Domain.Entity;
using FrotaApi.Domain.Interfaces;
using FrotaApi.Domain.ModelViews;
using FrotaApi.Infrastructure.Database;
using Microsoft.Extensions.DependencyInjection;
using Test.Infrastructure.Database;

namespace Test.Requests
{
    [TestClass]
    public class VeiculosTest
    {
        private static CustomWebApplicationFactory? _factory;
        private static HttpClient? _adminClient;
        private static HttpClient? _editorClient;
        private static HttpClient? _anonClient;

        [ClassInitialize]
        public static async Task ClassInit(TestContext context)
        {
            _factory = new CustomWebApplicationFactory();
            _anonClient = _factory.CreateClient();

            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var services = scope.ServiceProvider.GetRequiredService<IAdministratorServices>();
                if (!db.Administrators.Any(a => a.Email == "admin@veiculos.com"))
                {
                    await services.RegisterAsync(new Administrator
                    {
                        Email = "admin@veiculos.com",
                        Profile = Profile.Admin
                    }, "P@ssw0rd");
                }
                if (!db.Administrators.Any(a => a.Email == "editor@veiculos.com"))
                {
                    await services.RegisterAsync(new Administrator
                    {
                        Email = "editor@veiculos.com",
                        Profile = Profile.Editor
                    }, "P@ssw0rd");
                }
            }

            _adminClient = await CriarClienteAutenticadoAsync("admin@veiculos.com");
            _editorClient = await CriarClienteAutenticadoAsync("editor@veiculos.com");
        }

        [ClassCleanup]
        public static void ClassCleanup()
        {
            _adminClient?.Dispose();
            _editorClient?.Dispose();
            _anonClient?.Dispose();
            _factory?.Dispose();
        }

        private static async Task<HttpClient> CriarClienteAutenticadoAsync(string email)
        {
            Assert.IsNotNull(_factory);
            var client = _factory.CreateClient();
            var response = await client.PostAsJsonAsync("/auth/login",
                new LoginDto { Email = email, Senha = "P@ssw0rd" });
            response.EnsureSuccessStatusCode();
            var login = await response.Content.ReadFromJsonAsync<AdmLoggedInDto>();
            Assert.IsNotNull(login?.Token);
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", login.Token);
            return client;
        }

        private static VehicleDTO NovoVeiculo(string placa, string nome = "Ford", string modelo = "Fiesta") => new()
        {
            Nome = nome,
            Modelo = modelo,
            AnoFabricacao = 2022,
            Placa = placa
        };

        [TestMethod]
        public async Task CriarVeiculo_PlacaMercosul_NormalizaERetorna201()
        {
            Assert.IsNotNull(_adminClient);
            var response = await _adminClient.PostAsJsonAsync("/veiculos", NovoVeiculo("xyz-9a87"));

            Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
            var veiculo = await response.Content.ReadFromJsonAsync<VeiculoDTO>();
            Assert.IsNotNull(veiculo);
            Assert.AreEqual("XYZ9A87", veiculo.Placa);
        }

        [TestMethod]
        public async Task CriarVeiculo_PlacaAntiga_Retorna201()
        {
            Assert.IsNotNull(_adminClient);
            var response = await _adminClient.PostAsJsonAsync("/veiculos", NovoVeiculo("QWE4567"));

            Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        }

        [TestMethod]
        public async Task CriarVeiculo_PlacaInvalida_RetornaProblemDetails400()
        {
            Assert.IsNotNull(_adminClient);
            var response = await _adminClient.PostAsJsonAsync("/veiculos", NovoVeiculo("AB12"));

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.AreEqual("application/problem+json",
                response.Content.Headers.ContentType?.MediaType);
            var corpo = await response.Content.ReadAsStringAsync();
            StringAssert.Contains(corpo, "Placa inválida");
        }

        [TestMethod]
        public async Task CriarVeiculo_PlacaDuplicada_Retorna409()
        {
            Assert.IsNotNull(_adminClient);
            var primeira = await _adminClient.PostAsJsonAsync("/veiculos", NovoVeiculo("DUP1A11"));
            Assert.AreEqual(HttpStatusCode.Created, primeira.StatusCode);

            var segunda = await _adminClient.PostAsJsonAsync("/veiculos", NovoVeiculo("dup-1a11"));
            Assert.AreEqual(HttpStatusCode.Conflict, segunda.StatusCode);
            var corpo = await segunda.Content.ReadAsStringAsync();
            StringAssert.Contains(corpo, "placa DUP1A11");
        }

        [TestMethod]
        public async Task BuscarVeiculos_SemAcentoNemCaixa_Encontrar()
        {
            Assert.IsNotNull(_adminClient);
            var criar = await _adminClient.PostAsJsonAsync("/veiculos",
                NovoVeiculo("BUS2B22", nome: "Caminhão Baú", modelo: "Trânsito"));
            Assert.AreEqual(HttpStatusCode.Created, criar.StatusCode);

            var response = await _adminClient.GetAsync("/veiculos?busca=caminhao%20bau");
            response.EnsureSuccessStatusCode();
            var pagina = await response.Content.ReadFromJsonAsync<PaginaResultado<VeiculoDTO>>();

            Assert.IsNotNull(pagina);
            Assert.IsTrue(pagina.Itens.Any(v => v.Placa == "BUS2B22"));

            var porPlaca = await _adminClient.GetAsync("/veiculos?busca=bus-2b22");
            var paginaPlaca = await porPlaca.Content.ReadFromJsonAsync<PaginaResultado<VeiculoDTO>>();
            Assert.IsNotNull(paginaPlaca);
            Assert.IsTrue(paginaPlaca.Itens.Any(v => v.Placa == "BUS2B22"));
        }

        [TestMethod]
        public async Task ListarVeiculos_PaginacaoComTotal()
        {
            Assert.IsNotNull(_adminClient);
            foreach (var placa in new[] { "PAG3C31", "PAG3C32", "PAG3C33" })
            {
                var criar = await _adminClient.PostAsJsonAsync("/veiculos",
                    NovoVeiculo(placa, nome: "PaginaTeste", modelo: "ModeloPaginacao"));
                Assert.AreEqual(HttpStatusCode.Created, criar.StatusCode);
            }

            var response = await _adminClient.GetAsync(
                "/veiculos?busca=paginateste&pagina=2&tamanhoPagina=2");
            response.EnsureSuccessStatusCode();
            var pagina = await response.Content.ReadFromJsonAsync<PaginaResultado<VeiculoDTO>>();

            Assert.IsNotNull(pagina);
            Assert.AreEqual(3, pagina.Total);
            Assert.AreEqual(2, pagina.Pagina);
            Assert.HasCount(1, pagina.Itens);
        }

        [TestMethod]
        public async Task Editor_NaoCriaAdministrador_NemExcluiVeiculo()
        {
            Assert.IsNotNull(_adminClient);
            Assert.IsNotNull(_editorClient);

            var criarAdmin = await _editorClient.PostAsJsonAsync("/administradores",
                new AdministratorCreateDTO
                {
                    Email = "novo@veiculos.com",
                    Password = "SenhaForte1",
                    Profile = Profile.Editor
                });
            Assert.AreEqual(HttpStatusCode.Forbidden, criarAdmin.StatusCode);

            var criarVeiculo = await _adminClient.PostAsJsonAsync("/veiculos", NovoVeiculo("EDT4D44"));
            Assert.AreEqual(HttpStatusCode.Created, criarVeiculo.StatusCode);
            var veiculo = await criarVeiculo.Content.ReadFromJsonAsync<VeiculoDTO>();
            Assert.IsNotNull(veiculo);

            var excluir = await _editorClient.DeleteAsync($"/veiculos/{veiculo.Id}");
            Assert.AreEqual(HttpStatusCode.Forbidden, excluir.StatusCode);

            // Editor pode editar.
            var editar = await _editorClient.PutAsJsonAsync($"/veiculos/{veiculo.Id}",
                NovoVeiculo("EDT4D44", modelo: "Editado"));
            Assert.AreEqual(HttpStatusCode.OK, editar.StatusCode);
        }

        [TestMethod]
        public async Task SemToken_Retorna401()
        {
            Assert.IsNotNull(_anonClient);
            var response = await _anonClient.GetAsync("/veiculos");
            Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [TestMethod]
        public async Task VeiculoInexistente_RetornaProblemDetails404()
        {
            Assert.IsNotNull(_adminClient);
            var response = await _adminClient.GetAsync("/veiculos/999999");

            Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
            Assert.AreEqual("application/problem+json",
                response.Content.Headers.ContentType?.MediaType);
        }
    }
}
