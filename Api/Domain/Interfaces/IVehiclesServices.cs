using FrotaApi.Domain.DTOs;
using FrotaApi.Domain.Entity;

namespace FrotaApi.Domain.Interfaces
{
    public interface IVehiclesServices
    {
        Task<PaginaResultado<Vehicle>> ListarAsync(string? busca, int pagina, int tamanhoPagina, CancellationToken cancellationToken = default);

        Task<Vehicle?> GetVehicleByIdAsync(int id, CancellationToken cancellationToken = default);

        Task<Vehicle> AddVehicleAsync(VehicleDTO dto, CancellationToken cancellationToken = default);

        Task<Vehicle> UpdateVehicleAsync(int id, VehicleDTO dto, CancellationToken cancellationToken = default);

        Task DeleteVehicleAsync(int id, CancellationToken cancellationToken = default);
    }
}
