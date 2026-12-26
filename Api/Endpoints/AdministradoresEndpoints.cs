using FluentValidation;
using FrotaApi.Domain.DTOs;
using FrotaApi.Domain.DTOs.Enuns;
using FrotaApi.Domain.Entity;
using FrotaApi.Domain.Exceptions;
using FrotaApi.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FrotaApi.Endpoints
{
    public static class AdministradoresEndpoints
    {
        public static IEndpointRouteBuilder MapAdministradoresEndpoints(this IEndpointRouteBuilder app)
        {
            var grupo = app.MapGroup("/administradores")
                .WithTags("Administradores")
                .RequireAuthorization("Admin");

            grupo.MapGet("/", async (
                [FromQuery(Name = "pagina")] int? paginaInformada,
                [FromQuery(Name = "tamanhoPagina")] int? tamanhoInformado,
                IAdministratorServices services,
                CancellationToken cancellationToken) =>
            {
                var pagina = paginaInformada ?? 1;
                var tamanhoPagina = tamanhoInformado ?? 10;
                if (!Problemas.PaginacaoValida(pagina, tamanhoPagina))
                    return Problemas.PaginacaoInvalida();

                var resultado = await services.GetAllAdminsAsync(pagina, tamanhoPagina, cancellationToken);
                return Results.Ok(new PaginaResultado<AdministratorDTO>
                {
                    Itens = resultado.Itens.Select(ParaDto).ToList(),
                    Pagina = resultado.Pagina,
                    TamanhoPagina = resultado.TamanhoPagina,
                    Total = resultado.Total
                });
            })
            .WithSummary("Listar administradores (somente Admin)")
            .Produces<PaginaResultado<AdministratorDTO>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);

            grupo.MapGet("/{id:int}", async (
                int id,
                IAdministratorServices services,
                CancellationToken cancellationToken) =>
            {
                var administrator = await services.GetAdminByIdAsync(id, cancellationToken);
                return administrator is null
                    ? Problemas.NaoEncontrado("Administrador não encontrado.")
                    : Results.Ok(ParaDto(administrator));
            })
            .WithSummary("Consultar administrador por id (somente Admin)")
            .Produces<AdministratorDTO>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

            grupo.MapPost("/", async (
                [FromBody] AdministratorCreateDTO dto,
                IValidator<AdministratorCreateDTO> validator,
                IAdministratorServices services,
                CancellationToken cancellationToken) =>
            {
                var validacao = await validator.ValidateAsync(dto, cancellationToken);
                if (!validacao.IsValid)
                    return Problemas.Validacao(validacao);

                var administrator = new Administrator
                {
                    Email = dto.Email,
                    Profile = dto.Profile ?? Profile.Editor
                };

                try
                {
                    await services.RegisterAsync(administrator, dto.Password, cancellationToken);
                }
                catch (ConflitoException ex)
                {
                    return Problemas.Conflito(ex.Message);
                }

                return Results.Created($"/administradores/{administrator.Id}", ParaDto(administrator));
            })
            .WithSummary("Criar administrador (somente Admin)")
            .Produces<AdministratorDTO>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

            return app;
        }

        private static AdministratorDTO ParaDto(Administrator administrator) => new()
        {
            Id = administrator.Id,
            Email = administrator.Email,
            Profile = administrator.Profile
        };
    }
}
