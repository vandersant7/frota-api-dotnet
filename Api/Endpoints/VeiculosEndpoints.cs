using FluentValidation;
using FrotaApi.Domain.DTOs;
using FrotaApi.Domain.Entity;
using FrotaApi.Domain.Exceptions;
using FrotaApi.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FrotaApi.Endpoints
{
    public static class VeiculosEndpoints
    {
        public static IEndpointRouteBuilder MapVeiculosEndpoints(this IEndpointRouteBuilder app)
        {
            var grupo = app.MapGroup("/veiculos")
                .WithTags("Veículos")
                .RequireAuthorization();

            grupo.MapGet("/", async (
                [FromQuery] string? busca,
                [FromQuery(Name = "pagina")] int? paginaInformada,
                [FromQuery(Name = "tamanhoPagina")] int? tamanhoInformado,
                IVehiclesServices services,
                CancellationToken cancellationToken) =>
            {
                var pagina = paginaInformada ?? 1;
                var tamanhoPagina = tamanhoInformado ?? 10;
                if (!Problemas.PaginacaoValida(pagina, tamanhoPagina))
                    return Problemas.PaginacaoInvalida();

                var resultado = await services.ListarAsync(busca, pagina, tamanhoPagina, cancellationToken);
                return Results.Ok(new PaginaResultado<VeiculoDTO>
                {
                    Itens = resultado.Itens.Select(ParaDto).ToList(),
                    Pagina = resultado.Pagina,
                    TamanhoPagina = resultado.TamanhoPagina,
                    Total = resultado.Total
                });
            })
            .WithSummary("Listar veículos com busca sem acento e paginação")
            .Produces<PaginaResultado<VeiculoDTO>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);

            grupo.MapGet("/{id:int}", async (
                int id,
                IVehiclesServices services,
                CancellationToken cancellationToken) =>
            {
                var vehicle = await services.GetVehicleByIdAsync(id, cancellationToken);
                return vehicle is null
                    ? Problemas.NaoEncontrado("Veículo não encontrado.")
                    : Results.Ok(ParaDto(vehicle));
            })
            .WithSummary("Consultar veículo por id")
            .Produces<VeiculoDTO>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

            grupo.MapPost("/", async (
                [FromBody] VehicleDTO dto,
                IValidator<VehicleDTO> validator,
                IVehiclesServices services,
                CancellationToken cancellationToken) =>
            {
                var validacao = await validator.ValidateAsync(dto, cancellationToken);
                if (!validacao.IsValid)
                    return Problemas.Validacao(validacao);

                try
                {
                    var vehicle = await services.AddVehicleAsync(dto, cancellationToken);
                    return Results.Created($"/veiculos/{vehicle.Id}", ParaDto(vehicle));
                }
                catch (ConflitoException ex)
                {
                    return Problemas.Conflito(ex.Message);
                }
            }).RequireAuthorization("Admin")
            .WithSummary("Cadastrar veículo com placa única (somente Admin)")
            .Produces<VeiculoDTO>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

            grupo.MapPut("/{id:int}", async (
                int id,
                [FromBody] VehicleDTO dto,
                IValidator<VehicleDTO> validator,
                IVehiclesServices services,
                CancellationToken cancellationToken) =>
            {
                var validacao = await validator.ValidateAsync(dto, cancellationToken);
                if (!validacao.IsValid)
                    return Problemas.Validacao(validacao);

                try
                {
                    var vehicle = await services.UpdateVehicleAsync(id, dto, cancellationToken);
                    return Results.Ok(ParaDto(vehicle));
                }
                catch (NaoEncontradoException ex)
                {
                    return Problemas.NaoEncontrado(ex.Message);
                }
                catch (ConflitoException ex)
                {
                    return Problemas.Conflito(ex.Message);
                }
            }).RequireAuthorization("AdminOuEditor")
            .WithSummary("Atualizar veículo (Admin ou Editor)")
            .Produces<VeiculoDTO>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

            grupo.MapDelete("/{id:int}", async (
                int id,
                IVehiclesServices services,
                CancellationToken cancellationToken) =>
            {
                try
                {
                    await services.DeleteVehicleAsync(id, cancellationToken);
                    return Results.NoContent();
                }
                catch (NaoEncontradoException ex)
                {
                    return Problemas.NaoEncontrado(ex.Message);
                }
            }).RequireAuthorization("Admin")
            .WithSummary("Excluir veículo (somente Admin)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

            return app;
        }

        private static VeiculoDTO ParaDto(Vehicle vehicle) => new()
        {
            Id = vehicle.Id,
            Nome = vehicle.Name,
            Modelo = vehicle.Model,
            AnoFabricacao = vehicle.YearFabrication,
            Placa = vehicle.Placa
        };
    }
}
