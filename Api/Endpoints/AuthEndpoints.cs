using FluentValidation;
using FrotaApi.Domain.DTOs;
using FrotaApi.Domain.Interfaces;
using FrotaApi.Domain.ModelViews;
using FrotaApi.Infrastructure.Auth;
using Microsoft.AspNetCore.Mvc;

namespace FrotaApi.Endpoints
{
    public static class AuthEndpoints
    {
        public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
        {
            app.MapPost("/auth/login", async (
                [FromBody] LoginDto loginDto,
                IValidator<LoginDto> validator,
                IAdministratorServices administratorServices,
                JwtTokenService tokenService,
                CancellationToken cancellationToken) =>
            {
                var validacao = await validator.ValidateAsync(loginDto, cancellationToken);
                if (!validacao.IsValid)
                    return Problemas.Validacao(validacao);

                var adm = await administratorServices.LoginAsync(loginDto, cancellationToken);
                if (adm is null)
                    return Problemas.CredenciaisInvalidas();

                return Results.Ok(new AdmLoggedInDto
                {
                    Email = adm.Email,
                    Profile = adm.Profile,
                    Token = tokenService.GerarToken(adm)
                });
            })
            .AllowAnonymous()
            .WithTags("Autenticação")
            .WithSummary("Login de administrador (retorna JWT de 30 minutos)")
            .Produces<AdmLoggedInDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

            return app;
        }
    }
}
