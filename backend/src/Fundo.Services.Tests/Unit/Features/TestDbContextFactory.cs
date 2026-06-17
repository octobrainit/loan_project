using System;
using Fundo.Applications.WebApi.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fundo.Services.Tests.Unit.Features
{
    /// <summary>
    /// Creates write/read EF Core contexts backed by a shared in-memory database so a test can
    /// arrange data through the write side and assert through the read side.
    /// </summary>
    internal static class TestDbContextFactory
    {
        public static LoanWriteDbContext CreateWriteContext(string databaseName)
        {
            var options = new DbContextOptionsBuilder<LoanWriteDbContext>()
                .UseInMemoryDatabase(databaseName)
                .EnableSensitiveDataLogging()
                .Options;

            return new LoanWriteDbContext(options);
        }

        public static LoanReadDbContext CreateReadContext(string databaseName)
        {
            var options = new DbContextOptionsBuilder<LoanReadDbContext>()
                .UseInMemoryDatabase(databaseName)
                .Options;

            return new LoanReadDbContext(options);
        }

        public static string NewDatabaseName() => Guid.NewGuid().ToString();
    }
}
