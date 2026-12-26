using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AutoTrackMinimalApi.Domain.DTOs;
using AutoTrackMinimalApi.Domain.DTOs.Enuns;
using AutoTrackMinimalApi.Domain.Entity;
using AutoTrackMinimalApi.Domain.Interfaces;
using AutoTrackMinimalApi.Domain.ModelViews;
using AutoTrackMinimalApi.Domain.Services;
using AutoTrackMinimalApi.Infrastructure.Database;
using AutoTrackMinimalApi.Infrastructure.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

#region Builder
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
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "frota-api";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "frota-api-clientes";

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
        ValidIssuer = jwtIssuer,
        ValidateAudience = true,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
});

builder.Services.AddAuthorization();
builder.Services.AddScoped<IPasswordHasher<Administrator>, PasswordHasher<Administrator>>();
builder.Services.AddScoped<IAdministratorServices, AdministratorServices>();
builder.Services.AddScoped<IVehiclesServices, VehiclesServices>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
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

// Banco de dados: PostgreSQL fora dos testes; EF InMemory no ambiente Testing.
if (builder.Environment.IsEnvironment("Testing"))
{
    var inMemoryDbName = builder.Configuration["InMemoryDatabase:Name"] ?? "TestDb";
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseInMemoryDatabase(inMemoryDbName));
}
else
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "Configuração obrigatória ausente: defina ConnectionStrings:DefaultConnection " +
            "(ex.: variável de ambiente ConnectionStrings__DefaultConnection).");
    }
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(connectionString));
}

var app = builder.Build();
#endregion

#region Seed de desenvolvimento
// Somente em Development e somente com e-mail e senha vindos da configuração
// (Seed__AdminEmail / Seed__AdminPassword). Sem valores padrão no código.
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
        if (!db.Administrators.Any(a => a.Email == normalized))
        {
            services.Register(
                new Administrator { Email = normalized, Profile = Profile.Admin },
                seedPassword);
        }
    }
}
#endregion

#region Home
app.MapGet("/", () => Results.Json(new Home())).AllowAnonymous().WithTags("Home");
#endregion

#region Administrator
string TokenGenerator(Administrator administrator)
{
    var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
    var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

    var claims = new List<Claim>
    {
        new Claim("Email", administrator.Email),
        new Claim("Profile", administrator.Profile.ToString()),
        new Claim(ClaimTypes.Role, administrator.Profile.ToString())
    };

    var token = new JwtSecurityToken(
        issuer: jwtIssuer,
        audience: jwtAudience,
        claims: claims,
        expires: DateTime.UtcNow.AddMinutes(30),
        signingCredentials: credentials
    );

    return new JwtSecurityTokenHandler().WriteToken(token);
}

app.MapPost("administrator/login", ([FromBody] LoginDto loginDto, IAdministratorServices administratorServices) =>
{
    var adm = administratorServices.Login(loginDto);

    if (adm is not null)
    {
        return Results.Ok(new AdmLoggedInDto
        {
            Email = adm.Email,
            Profile = adm.Profile,
            Token = TokenGenerator(adm)
        });
    }
    return Results.Unauthorized();
})
.AllowAnonymous()
.WithTags("Administrator");

app.MapGet("/administrators", ([FromQuery] int? page, IAdministratorServices administratorServices) =>
{
    var admins = administratorServices.GetAllAdmins(page)
        .Select(admin => new AdministratorDTO
        {
            Id = admin.Id,
            Email = admin.Email,
            Profile = admin.Profile
        }).ToList();

    return Results.Ok(admins);
})
.RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" })
.WithTags("Administrator");

app.MapGet("/administrator/{id}", ([FromRoute] int id, IAdministratorServices administratorServices) =>
{
    var administrator = administratorServices.GetAdminById(id);
    if (administrator is null)
        return Results.NotFound();

    var result = new AdministratorDTO
    {
        Id = administrator.Id,
        Email = administrator.Email,
        Profile = administrator.Profile
    };

    return Results.Ok(result);
})
.RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" })
.WithTags("Administrator");

app.MapPost("/administrator", ([FromBody] AdministratorCreateDTO administratorDto, IAdministratorServices administratorServices) =>
{
    var validators = new ErrosValidatorsMessage();

    if (string.IsNullOrWhiteSpace(administratorDto.Email))
        validators.Messages.Add("E-mail não pode ser vazio");

    if (string.IsNullOrEmpty(administratorDto.Password) || administratorDto.Password.Length < 8)
        validators.Messages.Add("Senha deve ter no mínimo 8 caracteres");

    if (administratorDto.Profile == null)
        validators.Messages.Add("Perfil não pode ser vazio");

    if (validators.Messages.Count > 0)
        return Results.BadRequest(validators);

    var administrator = new Administrator
    {
        Email = administratorDto.Email,
        Profile = administratorDto.Profile ?? Profile.Editor
    };

    try
    {
        administratorServices.Register(administrator, administratorDto.Password);
    }
    catch (InvalidOperationException ex)
    {
        return Results.Conflict(new ErrosValidatorsMessage { Messages = { ex.Message } });
    }

    var result = new AdministratorDTO
    {
        Id = administrator.Id,
        Email = administrator.Email,
        Profile = administrator.Profile
    };

    return Results.Created($"/administrator/{administrator.Id}", result);
})
.RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" })
.WithTags("Administrator");
#endregion

#region Vehicle
ErrosValidatorsMessage ValidatorDTO(VehicleDTO vehicleDto)
{
    var validators = new ErrosValidatorsMessage();

    if (string.IsNullOrWhiteSpace(vehicleDto.Name))
        validators.Messages.Add("Nome não pode ser vazio");

    if (string.IsNullOrWhiteSpace(vehicleDto.Model))
        validators.Messages.Add("Modelo não pode ser vazio");

    if (vehicleDto.YearFabrication < 1950)
        validators.Messages.Add("Veículo muito antigo para ser cadastrado");

    if (vehicleDto.YearFabrication > DateTime.Now.Year)
        validators.Messages.Add("Ano não pode ser maior que o ano atual");

    return validators;
}

app.MapPost("/veiculos", ([FromBody] VehicleDTO vehicleDto, IVehiclesServices vehiclesServices) =>
{
    var validators = ValidatorDTO(vehicleDto);
    if (validators.Messages.Count > 0)
        return Results.BadRequest(validators);

    var vehicle = new Vehicle
    {
        Name = vehicleDto.Name!,
        Model = vehicleDto.Model!,
        YearFabrication = vehicleDto.YearFabrication
    };

    vehiclesServices.AddVehicle(vehicle);

    return Results.Created($"/veiculos/{vehicle.Id}", vehicle);
})
.RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" })
.WithTags("Vehicles");

app.MapGet("/veiculos", ([FromQuery] int? page, IVehiclesServices vehiclesServices) =>
{
    var vehicles = vehiclesServices.GetAllVehicles(page);
    return Results.Ok(vehicles);
}).RequireAuthorization().WithTags("Vehicles");

app.MapGet("/veiculos/{id}", ([FromRoute] int id, IVehiclesServices vehiclesServices) =>
{
    var vehicle = vehiclesServices.GetVehicleById(id);
    if (vehicle is null) return Results.NotFound();

    return Results.Ok(vehicle);
}).RequireAuthorization().WithTags("Vehicles");

app.MapPut("/veiculos/{id}", ([FromRoute] int id, [FromBody] VehicleDTO vehicleDto, IVehiclesServices vehiclesServices) =>
{
    var vehicle = vehiclesServices.GetVehicleById(id);
    if (vehicle is null) return Results.NotFound();

    var validators = ValidatorDTO(vehicleDto);
    if (validators.Messages.Count > 0)
        return Results.BadRequest(validators);

    vehicle.Name = vehicleDto.Name!;
    vehicle.Model = vehicleDto.Model!;
    vehicle.YearFabrication = vehicleDto.YearFabrication;

    vehiclesServices.UpdateVehicle(vehicle);
    return Results.Ok(vehicle);
}).RequireAuthorization(new AuthorizeAttribute { Roles = "Admin, Editor" })
.WithTags("Vehicles");

app.MapDelete("/veiculos/{id}", ([FromRoute] int id, IVehiclesServices vehiclesServices) =>
{
    var vehicle = vehiclesServices.GetVehicleById(id);
    if (vehicle is null) return Results.NotFound();

    vehiclesServices.DeleteVehicle(vehicle);
    return Results.NoContent();
})
.RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" })
.WithTags("Vehicles");
#endregion

#region Application
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.Run();
#endregion

public partial class Program { }
