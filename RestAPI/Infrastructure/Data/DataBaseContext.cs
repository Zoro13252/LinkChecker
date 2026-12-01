using Microsoft.EntityFrameworkCore;
using RestAPI.Models;

namespace RestAPI.Infrastructure.Data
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

            modelBuilder.Entity<LinksModel>(entity =>
            {
                entity.Property(x => x.Link).IsRequired();

                // Значения по умолчанию нужны для уже существующих строк при миграции
                entity.Property(x => x.IsActive).HasDefaultValue(true);
                entity.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
            });
        }

        public DbSet<LinksModel> Links { get; set; }
    }
}
