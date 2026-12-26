using FrotaApi.Domain.DTOs;
using FrotaApi.Domain.Entity;
using FrotaApi.Domain.Exceptions;
using FrotaApi.Domain.Interfaces;
using FrotaApi.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace FrotaApi.Domain.Services
{
    public class VehiclesServices : IVehiclesServices
    {
        private readonly AppDbContext _context;

        public VehiclesServices(AppDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public async Task<PaginaResultado<Vehicle>> ListarAsync(
            string? busca, int pagina, int tamanhoPagina, CancellationToken cancellationToken = default)
        {
            var query = _context.Vehicles.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(busca))
            {
                // Mesmo normalizador das colunas de busca: sem acento, sem caixa.
                // Para placa, o termo também é normalizado (sem hífen, maiúsculas).
                var termo = TextoNormalizado.Normalizar(busca);
                var termoPlaca = Placa.Normalizar(busca);
                query = query.Where(v =>
                    v.NomeBusca.Contains(termo) ||
                    v.ModeloBusca.Contains(termo) ||
                    (termoPlaca.Length > 0 && v.Placa.Contains(termoPlaca)));
            }

            // Ordenação estável para a paginação não repetir nem pular itens.
            query = query.OrderBy(v => v.NomeBusca).ThenBy(v => v.Id);

            var total = await query.CountAsync(cancellationToken);
            var itens = await query
                .Skip((pagina - 1) * tamanhoPagina)
                .Take(tamanhoPagina)
                .ToListAsync(cancellationToken);

            return new PaginaResultado<Vehicle>
            {
                Itens = itens,
                Pagina = pagina,
                TamanhoPagina = tamanhoPagina,
                Total = total
            };
        }

        public async Task<Vehicle?> GetVehicleByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _context.Vehicles
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);
        }

        public async Task<Vehicle> AddVehicleAsync(VehicleDTO dto, CancellationToken cancellationToken = default)
        {
            var vehicle = new Vehicle();
            vehicle.AtualizarDados(dto.Nome!, dto.Modelo!, dto.AnoFabricacao, dto.Placa!);

            await GarantirPlacaLivreAsync(vehicle.Placa, null, cancellationToken);

            _context.Vehicles.Add(vehicle);
            await SalvarTraduzindoConflitoDePlacaAsync(cancellationToken);
            return vehicle;
        }

        public async Task<Vehicle> UpdateVehicleAsync(int id, VehicleDTO dto, CancellationToken cancellationToken = default)
        {
            var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v => v.Id == id, cancellationToken)
                ?? throw new NaoEncontradoException("Veículo não encontrado.");

            vehicle.AtualizarDados(dto.Nome!, dto.Modelo!, dto.AnoFabricacao, dto.Placa!);
            await GarantirPlacaLivreAsync(vehicle.Placa, id, cancellationToken);

            await SalvarTraduzindoConflitoDePlacaAsync(cancellationToken);
            return vehicle;
        }

        public async Task DeleteVehicleAsync(int id, CancellationToken cancellationToken = default)
        {
            var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v => v.Id == id, cancellationToken)
                ?? throw new NaoEncontradoException("Veículo não encontrado.");

            _context.Vehicles.Remove(vehicle);
            await _context.SaveChangesAsync(cancellationToken);
        }

        private async Task GarantirPlacaLivreAsync(string placa, int? idIgnorado, CancellationToken cancellationToken)
        {
            var existe = await _context.Vehicles.AnyAsync(
                v => v.Placa == placa && (idIgnorado == null || v.Id != idIgnorado.Value),
                cancellationToken);
            if (existe)
                throw new ConflitoException($"Já existe um veículo cadastrado com a placa {placa}.");
        }

        private async Task SalvarTraduzindoConflitoDePlacaAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // Índice único de placa: corrida entre a checagem e a gravação.
                throw new ConflitoException("Já existe um veículo cadastrado com esta placa.");
            }
        }
    }
}
