using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Fundo.Applications.WebApi.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Fundo.Applications.WebApi.Infrastructure.Persistence
{
    /// <summary>
    /// Brings the database schema up to date at startup and seeds initial data.
    /// </summary>
    public static class DatabaseInitializer
    {
        public static async Task InitializeAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
        {
            using var scope = serviceProvider.CreateScope();
            var writeContext = scope.ServiceProvider.GetRequiredService<LoanWriteDbContext>();

            var hasMigrations = writeContext.Database.GetMigrations().Any();
            if (hasMigrations)
            {
                await writeContext.Database.MigrateAsync(cancellationToken);
            }
            else
            {
                await writeContext.Database.EnsureCreatedAsync(cancellationToken);
            }

            await LoanDataSeeder.SeedAsync(writeContext, cancellationToken);
        }
    }
}
