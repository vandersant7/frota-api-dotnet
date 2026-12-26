using FrotaApi.Domain.DTOs;
using FrotaApi.Domain.Entity;
using FrotaApi.Domain.Exceptions;
using FrotaApi.Domain.Interfaces;
using FrotaApi.Infrastructure.Database;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FrotaApi.Domain.Services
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

        public async Task<Administrator?> GetAdminByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _context.Administrators
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);
        }

        public async Task<PaginaResultado<Administrator>> GetAllAdminsAsync(
            int pagina, int tamanhoPagina, CancellationToken cancellationToken = default)
        {
            var query = _context.Administrators.AsNoTracking().OrderBy(a => a.Id);
            var total = await query.CountAsync(cancellationToken);
            var itens = await query
                .Skip((pagina - 1) * tamanhoPagina)
                .Take(tamanhoPagina)
                .ToListAsync(cancellationToken);

            return new PaginaResultado<Administrator>
            {
                Itens = itens,
                Pagina = pagina,
                TamanhoPagina = tamanhoPagina,
                Total = total
            };
        }

        public async Task<Administrator?> LoginAsync(LoginDto loginDto, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(loginDto.Email) || string.IsNullOrEmpty(loginDto.Senha))
                return null;

            var email = NormalizeEmail(loginDto.Email);
            var admin = await _context.Administrators
                .FirstOrDefaultAsync(a => a.Email == email, cancellationToken);
            if (admin is null)
                return null;

            var result = _passwordHasher.VerifyHashedPassword(admin, admin.PasswordHash, loginDto.Senha);
            if (result == PasswordVerificationResult.Failed)
                return null;

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                admin.PasswordHash = _passwordHasher.HashPassword(admin, loginDto.Senha);
                await _context.SaveChangesAsync(cancellationToken);
            }

            return admin;
        }

        public async Task<Administrator> RegisterAsync(
            Administrator administrator, string password, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(administrator.Email))
                throw new ArgumentException("E-mail não pode ser vazio.", nameof(administrator));
            if (string.IsNullOrEmpty(password) || password.Length < 8)
                throw new ArgumentException("Senha deve ter no mínimo 8 caracteres.", nameof(password));

            administrator.Email = NormalizeEmail(administrator.Email);

            if (await _context.Administrators.AnyAsync(a => a.Email == administrator.Email, cancellationToken))
                throw new ConflitoException("Já existe um administrador com este e-mail.");

            administrator.PasswordHash = _passwordHasher.HashPassword(administrator, password);
            _context.Administrators.Add(administrator);

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // Índice único de e-mail: corrida entre a checagem e a gravação.
                throw new ConflitoException("Já existe um administrador com este e-mail.");
            }

            return administrator;
        }

        public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
    }
}
