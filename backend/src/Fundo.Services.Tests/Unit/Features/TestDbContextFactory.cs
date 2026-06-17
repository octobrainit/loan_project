using System;
using Fundo.Applications.WebApi.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Fundo.Services.Tests.Unit.Features
{
    /// <summary>
    /// Creates write/read EF Core contexts backed by a shared in-memory database so a test can
    /// arrange data through the write side and assert through the read side. The write and read
    /// contexts are different types, so they only observe each other's data when they share BOTH
    /// the database name AND a single <see cref="InMemoryDatabaseRoot"/>.
    /// </summary>
    internal static class TestDbContextFactory
    {
        private static readonly InMemoryDatabaseRoot DatabaseRoot = new();

        public static LoanWriteDbContext CreateWriteContext(string databaseName)
        {
            var options = new DbContextOptionsBuilder<LoanWriteDbContext>()
                .UseInMemoryDatabase(databaseName, DatabaseRoot)
                .EnableSensitiveDataLogging()
                .Options;

            return new LoanWriteDbContext(options);
        }

        public static LoanReadDbContext CreateReadContext(string databaseName)
        {
            var options = new DbContextOptionsBuilder<LoanReadDbContext>()
                .UseInMemoryDatabase(databaseName, DatabaseRoot)
                .Options;

            return new LoanReadDbContext(options);
        }

        public static string NewDatabaseName() => Guid.NewGuid().ToString();
    }
}
