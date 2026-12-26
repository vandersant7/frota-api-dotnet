using AutoTrackMinimalApi.Infrastructure.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Test.Infrastructure.Database
{
    public class CustomWebApplicationFactory : WebApplicationFactory<Program>
    {
        public CustomWebApplicationFactory()
        {
            // Chave gerada em tempo de execução só para os testes:
            // nenhum segredo fixo versionado.
            Environment.SetEnvironmentVariable(
                "Jwt__Key", Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable("Jwt__Issuer", "frota-api-testes");
            Environment.SetEnvironmentVariable("Jwt__Audience", "frota-api-testes-clientes");
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");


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
    }
}
