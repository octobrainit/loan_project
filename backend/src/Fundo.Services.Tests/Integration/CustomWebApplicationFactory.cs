using System;
using System.Collections.Generic;
using System.Linq;
using Fundo.Applications.WebApi;
using Fundo.Applications.WebApi.Domain.Loans;
using Fundo.Applications.WebApi.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Fundo.Services.Tests.Integration
{
    /// <summary>
    /// Boots the real application but swaps SQL Server for EF Core In-Memory and installs a test
    /// authentication scheme. Seeds a known data set, lazily, against the running application's
    /// own service provider so that the data is visible to request handlers.
    /// </summary>
    public sealed class CustomWebApplicationFactory : WebApplicationFactory<Startup>
    {
        private const string InMemoryDatabaseName = "FundoLoansIntegrationTests";

        // Shared so that every context instance resolves the same in-memory store.
        private readonly InMemoryDatabaseRoot _databaseRoot = new();
        private readonly object _seedLock = new();
        private bool _seeded;

        private Guid _activeLoanId;
        private Guid _paidLoanId;

        public Guid ActiveLoanId
        {
            get
            {
                EnsureSeeded();
                return _activeLoanId;
            }
        }

        public Guid PaidLoanId
        {
            get
            {
                EnsureSeeded();
                return _paidLoanId;
            }
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["SkipDatabaseInitialization"] = "true",
                    ["Keycloak:Authority"] = "http://localhost:8080/realms/fundo"
                });
            });

            builder.ConfigureTestServices(services =>
            {
                ReplaceDbContextWithInMemory<LoanWriteDbContext>(services);
                ReplaceDbContextWithInMemory<LoanReadDbContext>(services);

                services.AddAuthentication(options =>
                    {
                        options.DefaultAuthenticateScheme = TestAuthenticationHandler.SchemeName;
                        options.DefaultChallengeScheme = TestAuthenticationHandler.SchemeName;
                        options.DefaultScheme = TestAuthenticationHandler.SchemeName;
                    })
                    .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                        TestAuthenticationHandler.SchemeName, _ => { });
            });
        }

        private void EnsureSeeded()
        {
            if (_seeded)
            {
                return;
            }

            lock (_seedLock)
            {
                if (_seeded)
                {
                    return;
                }

                using var scope = Services.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LoanWriteDbContext>();

                if (!context.Loans.Any())
                {
                    var activeLoan = Loan.Create("Seed Active", 1000m);
                    var paidLoan = Loan.Create("Seed Paid", 500m);
                    paidLoan.RegisterPayment(500m);

                    context.Loans.Add(activeLoan);
                    context.Loans.Add(paidLoan);
                    context.SaveChanges();

                    _activeLoanId = activeLoan.Id;
                    _paidLoanId = paidLoan.Id;
                }
                else
                {
                    var loans = context.Loans.ToList();
                    _activeLoanId = loans.First(loan => loan.Status == LoanStatus.Active).Id;
                    _paidLoanId = loans.First(loan => loan.Status == LoanStatus.Paid).Id;
                }

                _seeded = true;
            }
        }

        private void ReplaceDbContextWithInMemory<TContext>(IServiceCollection services)
            where TContext : DbContext
        {
            RemoveDescriptors(services, typeof(DbContextOptions<TContext>));
            RemoveDescriptors(services, typeof(DbContextOptions));
            RemoveDescriptors(services, typeof(TContext));

            services.AddDbContext<TContext>(options =>
                options.UseInMemoryDatabase(InMemoryDatabaseName, _databaseRoot));
        }

        private static void RemoveDescriptors(IServiceCollection services, Type serviceType)
        {
            var descriptors = services.Where(descriptor => descriptor.ServiceType == serviceType).ToList();
            foreach (var descriptor in descriptors)
            {
                services.Remove(descriptor);
            }
        }
    }
}
