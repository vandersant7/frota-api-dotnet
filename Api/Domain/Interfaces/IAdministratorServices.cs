using FrotaApi.Domain.DTOs;
using FrotaApi.Domain.Entity;

namespace FrotaApi.Domain.Interfaces
{
    public interface IAdministratorServices
    {
        Task<Administrator?> LoginAsync(LoginDto loginDto, CancellationToken cancellationToken = default);

        // Recebe a senha em texto puro apenas para gerar o hash; ela nunca é persistida.
        Task<Administrator> RegisterAsync(Administrator administrator, string password, CancellationToken cancellationToken = default);

        Task<PaginaResultado<Administrator>> GetAllAdminsAsync(int pagina, int tamanhoPagina, CancellationToken cancellationToken = default);

        Task<Administrator?> GetAdminByIdAsync(int id, CancellationToken cancellationToken = default);
    }
}
