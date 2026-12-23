using EventManager.Models;
using Microsoft.EntityFrameworkCore;

namespace EventManager.Data.DataAccess
{
    public class AppDbContext : DbContext
    {
        public DbSet<Event> Events { get; set; }
        public DbSet<Booking> Bookings { get; set; }
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options){  }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        }
    }
}
