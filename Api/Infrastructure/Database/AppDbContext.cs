using AutoTrackMinimalApi.Domain.DTOs.Enuns;
using AutoTrackMinimalApi.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace AutoTrackMinimalApi.Infrastructure.Database
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Administrator> Administrators => Set<Administrator>();
        public DbSet<Vehicle> Vehicles => Set<Vehicle>();

        protected override void OnModelCreating(ModelBuilder mb)
        {
            mb.Entity<Administrator>(entity =>
            {
                entity.Property(a => a.Profile)
                    .HasConversion(new EnumToStringConverter<Profile>())
                    .HasMaxLength(20);
                entity.HasIndex(a => a.Email).IsUnique();
            });
        }
    }
}
