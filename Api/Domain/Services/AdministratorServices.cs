using AutoTrackMinimalApi.Domain.DTOs;
using AutoTrackMinimalApi.Domain.Entity;
using AutoTrackMinimalApi.Infrastructure.Database;
using AutoTrackMinimalApi.Infrastructure.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AutoTrackMinimalApi.Domain.Services
{
    public class AdministratorServices : IAdministratorServices
    {
        private readonly AppDbContext _context;
        private readonly IPasswordHasher<Administrator> _passwordHasher;

        public AdministratorServices(AppDbContext context, IPasswordHasher<Administrator> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        public Administrator? GetAdminById(int id)
        {
            return _context.Administrators.FirstOrDefault(v => v.Id == id);
        }

        public List<Administrator> GetAllAdmins(int? page)
        {
            var query = _context.Administrators.OrderBy(a => a.Id).AsQueryable();
            const int itensPerPage = 10;

            if (page is > 0)
            {
                query = query.Skip((page.Value - 1) * itensPerPage).Take(itensPerPage);
            }

            return query.ToList();
        }

        public Administrator? Login(LoginDto loginDto)
        {
            if (string.IsNullOrWhiteSpace(loginDto.Email) || string.IsNullOrEmpty(loginDto.Senha))
                return null;

            var email = NormalizeEmail(loginDto.Email);
            var admin = _context.Administrators.FirstOrDefault(a => a.Email == email);
            if (admin is null)
                return null;

            var result = _passwordHasher.VerifyHashedPassword(admin, admin.PasswordHash, loginDto.Senha);
            if (result == PasswordVerificationResult.Failed)
                return null;

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                admin.PasswordHash = _passwordHasher.HashPassword(admin, loginDto.Senha);
                _context.SaveChanges();
            }

            return admin;
        }

        public Administrator Register(Administrator administrator, string password)
        {
            if (string.IsNullOrWhiteSpace(administrator.Email))
                throw new ArgumentException("E-mail não pode ser vazio.", nameof(administrator));
            if (string.IsNullOrEmpty(password) || password.Length < 8)
                throw new ArgumentException("Senha deve ter no mínimo 8 caracteres.", nameof(password));

            administrator.Email = NormalizeEmail(administrator.Email);

            if (_context.Administrators.Any(a => a.Email == administrator.Email))
                throw new InvalidOperationException("Já existe um administrador com este e-mail.");

            administrator.PasswordHash = _passwordHasher.HashPassword(administrator, password);
            _context.Administrators.Add(administrator);

            try
            {
                _context.SaveChanges();
            }
            catch (DbUpdateException)
            {
                // Índice único de e-mail: corrida entre a checagem e a gravação.
                throw new InvalidOperationException("Já existe um administrador com este e-mail.");
            }

            return administrator;
        }

        public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
    }
}
