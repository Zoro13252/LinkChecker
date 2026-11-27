using Microsoft.EntityFrameworkCore;
using System.Security.Principal;
using RestAPI.Models;
namespace RestAPI.DataBase
{
    public class DataBaseContext : DbContext
    {
        private readonly IConfiguration configuration;

        public DataBaseContext(IConfiguration configuration)
        {
            this.configuration = configuration;
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseNpgsql(this.configuration.GetConnectionString("DataBase"));
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
        }

        public DbSet<LinksModel> Links { get; set; }
    }
}
