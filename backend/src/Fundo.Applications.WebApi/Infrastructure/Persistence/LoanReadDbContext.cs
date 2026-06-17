using System.Linq;
using Fundo.Applications.WebApi.Domain.Loans;
using Fundo.Applications.WebApi.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace Fundo.Applications.WebApi.Infrastructure.Persistence
{
    /// <summary>
    /// Non-tracking <see cref="DbContext"/> dedicated to read/query operations.
    /// </summary>
    public sealed class LoanReadDbContext : DbContext, IReadDbContext
    {
        public LoanReadDbContext(DbContextOptions<LoanReadDbContext> options)
            : base(options)
        {
            ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        }

        IQueryable<Loan> IReadDbContext.Loans => Set<Loan>().AsNoTracking();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfiguration(new LoanConfiguration());
        }
    }
}
