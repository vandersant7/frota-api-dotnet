using FrotaApi.Infrastructure.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Test.Infrastructure.Database
{
    /// <summary>
    /// Fábrica dos testes de integração. Por padrão usa EF InMemory (uso
    /// local). Quando a variável FROTA_TEST_ADMIN_CONNECTION está definida
    /// (CI), cria um banco PostgreSQL descartável por classe de teste,
    /// aplica as migrations reais e apaga o banco ao final — é assim que a
    /// suíte prova índices únicos e tradução SQL contra PostgreSQL de
    /// verdade, sem um teste interferir no outro.
    /// </summary>
    public class CustomWebApplicationFactory : WebApplicationFactory<Program>
    {
        private readonly string? _adminConnectionString;
        private readonly string? _databaseName;
        private readonly string? _connectionString;

        public bool UsaPostgreSqlReal => _connectionString is not null;

        public CustomWebApplicationFactory()
        {
            // Chave gerada em tempo de execução só para os testes:
            // nenhum segredo fixo versionado.
            Environment.SetEnvironmentVariable(
                "Jwt__Key", Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable("Jwt__Issuer", "frota-api-testes");
            Environment.SetEnvironmentVariable("Jwt__Audience", "frota-api-testes-clientes");

            _adminConnectionString =
                Environment.GetEnvironmentVariable("FROTA_TEST_ADMIN_CONNECTION");
            if (!string.IsNullOrWhiteSpace(_adminConnectionString))
            {
                _databaseName = "frota_test_" + Guid.NewGuid().ToString("N")[..16];
                using (var admin = new NpgsqlConnection(_adminConnectionString))
                {
                    admin.Open();
                    using var create = new NpgsqlCommand(
                        $"CREATE DATABASE \"{_databaseName}\"", admin);
                    create.ExecuteNonQuery();
                }

                var builder = new NpgsqlConnectionStringBuilder(_adminConnectionString)
                {
                    Database = _databaseName
                };
                _connectionString = builder.ConnectionString;

                var options = new DbContextOptionsBuilder<AppDbContext>()
                    .UseNpgsql(_connectionString)
                    .Options;
                using var db = new AppDbContext(options);
                db.Database.Migrate();
            }
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            if (_connectionString is not null)
            {
                // Program.cs usa PostgreSQL quando há connection string.
                builder.UseSetting(
                    "ConnectionStrings:DefaultConnection", _connectionString);
                return;
            }

            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }

                var databaseName = "InMemoryDbForTesting-" + Guid.NewGuid();
                services.AddDbContext<AppDbContext>(options =>
                {
                    options.UseInMemoryDatabase(databaseName);
                });
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && _adminConnectionString is not null && _databaseName is not null)
            {
                try
                {
                    using var admin = new NpgsqlConnection(_adminConnectionString);
                    admin.Open();
                    using var drop = new NpgsqlCommand(
                        $"DROP DATABASE IF EXISTS \"{_databaseName}\" WITH (FORCE)", admin);
                    drop.ExecuteNonQuery();
                }
                catch (Exception)
                {
                    // Banco descartável do CI: se a limpeza falhar, o serviço
                    // PostgreSQL do job é destruído ao final de qualquer forma.
                }
            }
        }
    }
}
