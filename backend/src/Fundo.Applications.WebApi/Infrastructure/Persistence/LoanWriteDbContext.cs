using Fundo.Applications.WebApi.Domain.Loans;
using Fundo.Applications.WebApi.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace Fundo.Applications.WebApi.Infrastructure.Persistence
{
    /// <summary>
    /// Tracking <see cref="DbContext"/> used for all write operations.
    /// </summary>
    public sealed class LoanWriteDbContext : DbContext, IWriteDbContext
    {
        public LoanWriteDbContext(DbContextOptions<LoanWriteDbContext> options)
            : base(options)
        {
        }

        public DbSet<Loan> Loans => Set<Loan>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfiguration(new LoanConfiguration());
        }
    }
}
