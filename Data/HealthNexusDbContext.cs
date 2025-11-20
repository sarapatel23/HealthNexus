using Microsoft.EntityFrameworkCore;
using HealthNexus.Models;

namespace HealthNexus.Data
{
    public class HealthNexusDbContext : DbContext
    {
        public HealthNexusDbContext(DbContextOptions<HealthNexusDbContext> options)
            : base(options)
        {
        }

        public DbSet<Role> Roles { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Patient> Patients { get; set; }
    }
}
