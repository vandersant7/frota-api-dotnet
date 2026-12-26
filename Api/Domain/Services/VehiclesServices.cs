using AutoTrackMinimalApi.Domain.Entity;
using AutoTrackMinimalApi.Domain.Interfaces;
using AutoTrackMinimalApi.Infrastructure.Database;

namespace AutoTrackMinimalApi.Domain.Services
{
    public class VehiclesServices : IVehiclesServices
    {
        private readonly AppDbContext _context;

        public VehiclesServices(AppDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public void AddVehicle(Vehicle vehicle)
        {
            ArgumentNullException.ThrowIfNull(vehicle);
            _context.Vehicles.Add(vehicle);
            _context.SaveChanges();
        }

        public void DeleteVehicle(Vehicle vehicle)
        {
            ArgumentNullException.ThrowIfNull(vehicle);
            _context.Vehicles.Remove(vehicle);
            _context.SaveChanges();
        }

        public List<Vehicle> GetAllVehicles(int? page = 1, string? name = null, string? model = null)
        {
            var vehicles = _context.Vehicles.OrderBy(v => v.Id).AsQueryable();
            if (!string.IsNullOrEmpty(name))
            {
                vehicles = vehicles.Where(v => v.Name == name);
            }
            if (!string.IsNullOrEmpty(model))
            {
                vehicles = vehicles.Where(v => v.Model == model);
            }
            const int itensPerPage = 10;
            if (page is > 0)
            {
                vehicles = vehicles.Skip((page.Value - 1) * itensPerPage).Take(itensPerPage);
            }
            return vehicles.ToList();
        }

        public Vehicle? GetVehicleById(int id)
        {
            return _context.Vehicles.FirstOrDefault(v => v.Id == id);
        }

        public void UpdateVehicle(Vehicle vehicle)
        {
            ArgumentNullException.ThrowIfNull(vehicle);
            _context.Vehicles.Update(vehicle);
            _context.SaveChanges();
        }
    }
}
