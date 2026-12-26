using AutoTrackMinimalApi.Domain.DTOs;
using AutoTrackMinimalApi.Domain.Entity;

namespace AutoTrackMinimalApi.Infrastructure.Interfaces
{
    public interface IAdministratorServices
    {
        Administrator? Login(LoginDto loginDto);

        // Recebe a senha em texto puro apenas para gerar o hash; ela nunca é persistida.
        Administrator Register(Administrator administrator, string password);

        List<Administrator> GetAllAdmins(int? page);

        Administrator? GetAdminById(int id);
    }
}
