using System.Threading;
using System.Threading.Tasks;
using Fundo.Applications.WebApi.Domain.Loans;
using Microsoft.EntityFrameworkCore;

namespace Fundo.Applications.WebApi.Infrastructure.Persistence
{
    /// <summary>
    /// Write-side data access with change tracking and persistence.
    /// </summary>
    public interface IWriteDbContext
    {
        DbSet<Loan> Loans { get; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    }
}
