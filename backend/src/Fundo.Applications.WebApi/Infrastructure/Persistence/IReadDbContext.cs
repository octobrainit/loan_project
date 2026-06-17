using System.Linq;
using Fundo.Applications.WebApi.Domain.Loans;

namespace Fundo.Applications.WebApi.Infrastructure.Persistence
{
    /// <summary>
    /// Read-only data access. Exposes queryable sets without change tracking.
    /// </summary>
    public interface IReadDbContext
    {
        IQueryable<Loan> Loans { get; }
    }
}
