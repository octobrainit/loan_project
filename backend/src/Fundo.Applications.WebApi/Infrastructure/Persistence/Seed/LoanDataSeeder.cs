using System.Threading;
using System.Threading.Tasks;
using Fundo.Applications.WebApi.Domain.Loans;
using Microsoft.EntityFrameworkCore;

namespace Fundo.Applications.WebApi.Infrastructure.Persistence.Seed
{
    /// <summary>
    /// Seeds a small, realistic set of loans through the domain model so invariants always hold.
    /// Idempotent: it does nothing when loans already exist.
    /// </summary>
    public static class LoanDataSeeder
    {
        public static async Task SeedAsync(IWriteDbContext context, CancellationToken cancellationToken)
        {
            if (await context.Loans.AnyAsync(cancellationToken))
            {
                return;
            }

            var firstActive = Loan.Create("Ada Lovelace", 10000m);

            var partiallyPaid = Loan.Create("Alan Turing", 5000m);
            partiallyPaid.RegisterPayment(2000m);

            var secondActive = Loan.Create("Grace Hopper", 7500m);

            var fullyPaid = Loan.Create("Katherine Johnson", 3000m);
            fullyPaid.RegisterPayment(3000m);

            var anotherActive = Loan.Create("Margaret Hamilton", 12000m);

            context.Loans.Add(firstActive);
            context.Loans.Add(partiallyPaid);
            context.Loans.Add(secondActive);
            context.Loans.Add(fullyPaid);
            context.Loans.Add(anotherActive);

            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
