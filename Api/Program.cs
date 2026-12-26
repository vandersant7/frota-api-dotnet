using System.Text;
using FluentValidation;
using FrotaApi.Domain.DTOs;
using FrotaApi.Domain.DTOs.Enuns;
using FrotaApi.Domain.Entity;
using FrotaApi.Domain.Interfaces;
using FrotaApi.Domain.ModelViews;
using FrotaApi.Domain.Services;
using FrotaApi.Domain.Validators;
using FrotaApi.Endpoints;
using FrotaApi.Infrastructure.Auth;
using FrotaApi.Infrastructure.Database;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Segredos somente por configuração/ambiente (user-secrets, variáveis de
// ambiente ou cofre). Sem chave configurada a aplicação não sobe: não existe
// chave de reserva no código.
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
{
    throw new InvalidOperationException(
        "Configuração obrigatória ausente: defina Jwt:Key com pelo menos 32 caracteres " +
        "(ex.: variável de ambiente Jwt__Key ou user-secrets).");
}
var jwtOptions = new JwtOptions(
    jwtKey,
    builder.Configuration["Jwt:Issuer"] ?? "frota-api",
    builder.Configuration["Jwt:Audience"] ?? "frota-api-clientes");
builder.Services.AddSingleton(jwtOptions);
builder.Services.AddScoped<JwtTokenService>();

builder.Services.AddAuthentication(option =>
{
    option.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    option.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(option =>
{
    option.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateLifetime = true,
        ValidateIssuer = true,
        ValidIssuer = jwtOptions.Issuer,
        ValidateAudience = true,
        ValidAudience = jwtOptions.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key))
    };
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Admin", policy => policy.RequireRole(nameof(Profile.Admin)));
    options.AddPolicy("AdminOuEditor", policy =>
        policy.RequireRole(nameof(Profile.Admin), nameof(Profile.Editor)));
});
builder.Services.AddProblemDetails();
builder.Services.AddScoped<IPasswordHasher<Administrator>, PasswordHasher<Administrator>>();
builder.Services.AddScoped<IAdministratorServices, AdministratorServices>();
builder.Services.AddScoped<IVehiclesServices, VehiclesServices>();
builder.Services.AddScoped<IValidator<LoginDto>, LoginDtoValidator>();
builder.Services.AddScoped<IValidator<AdministratorCreateDTO>, AdministratorCreateDtoValidator>();
builder.Services.AddScoped<IValidator<VehicleDTO>, VehicleDtoValidator>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Frota API",
        Version = "v1",
        Description = "API de gestão de veículos e administradores, com autenticação JWT e papéis Admin/Editor."
    });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Insira seu token JWT aqui"
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        { new OpenApiSecuritySchemeReference("Bearer", document), new List<string>() }
    });
});

// Banco de dados: PostgreSQL quando há connection string (inclusive nos
// testes de integração do CI, contra banco real); EF InMemory somente no
// ambiente Testing sem connection string (testes locais).
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var usaPostgreSql = !string.IsNullOrWhiteSpace(connectionString);
if (usaPostgreSql)
{
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(connectionString));
}
else if (builder.Environment.IsEnvironment("Testing"))
{
    var inMemoryDbName = builder.Configuration["InMemoryDatabase:Name"] ?? "TestDb";
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseInMemoryDatabase(inMemoryDbName));
}
else
{
    throw new InvalidOperationException(
        "Configuração obrigatória ausente: defina ConnectionStrings:DefaultConnection " +
        "(ex.: variável de ambiente ConnectionStrings__DefaultConnection).");
}

var app = builder.Build();

// Migrations na subida somente quando explicitamente habilitado
// (Database__ApplyMigrationsOnStartup=true, como no Docker Compose de
// demonstração). Fora disso, aplicar migrations é passo manual e consciente.
if (usaPostgreSql &&
    builder.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    using var migrationScope = app.Services.CreateScope();
    var migrationDb = migrationScope.ServiceProvider.GetRequiredService<AppDbContext>();
    await migrationDb.Database.MigrateAsync();
}

// Seed de desenvolvimento: somente em Development e somente com e-mail e
// senha vindos da configuração (Seed__AdminEmail / Seed__AdminPassword).
if (app.Environment.IsDevelopment())
{
    var seedEmail = builder.Configuration["Seed:AdminEmail"];
    var seedPassword = builder.Configuration["Seed:AdminPassword"];
    if (!string.IsNullOrWhiteSpace(seedEmail) && !string.IsNullOrEmpty(seedPassword))
    {
        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider.GetRequiredService<IAdministratorServices>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var normalized = AdministratorServices.NormalizeEmail(seedEmail);
        if (!await db.Administrators.AnyAsync(a => a.Email == normalized))
        {
            await services.RegisterAsync(
                new Administrator { Email = normalized, Profile = Profile.Admin },
                seedPassword);
        }
    }
}

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapGet("/", () => Results.Json(new Home())).AllowAnonymous().WithTags("Home");

// Saúde da aplicação e do banco, sem vazar detalhes internos.
app.MapGet("/health", async (AppDbContext db, CancellationToken cancellationToken) =>
{
    try
    {
        var bancoOk = await db.Database.CanConnectAsync(cancellationToken);
        return bancoOk
            ? Results.Ok(new { status = "ok" })
            : Results.Json(new { status = "unhealthy" }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    catch (Exception)
    {
        return Results.Json(new { status = "unhealthy" }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}).AllowAnonymous().WithTags("Home");
app.MapAuthEndpoints();
app.MapAdministradoresEndpoints();
app.MapVeiculosEndpoints();

// Vitrine da API somente em Development: Scalar sobre o documento OpenAPI
// gerado pelo Swashbuckle (substitui o Swagger UI).
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.MapScalarApiReference(options =>
    {
        options
            .WithTitle("Frota API")
            .WithTheme(ScalarTheme.BluePlanet)
            .WithOpenApiRoutePattern("../swagger/{documentName}/swagger.json");
        options.ShowDeveloperTools = DeveloperToolsVisibility.Never;
    });
}

app.UseAuthentication();
app.UseAuthorization();

app.Run();

public partial class Program { }
