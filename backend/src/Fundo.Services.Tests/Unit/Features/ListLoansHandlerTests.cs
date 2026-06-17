using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Fundo.Applications.WebApi.Domain.Loans;
using Fundo.Applications.WebApi.Features.Loans.ListLoans;
using Xunit;

namespace Fundo.Services.Tests.Unit.Features
{
    public class ListLoansHandlerTests
    {
        private static async Task<string> SeedAsync()
        {
            var databaseName = TestDbContextFactory.NewDatabaseName();
            await using var context = TestDbContextFactory.CreateWriteContext(databaseName);

            var zoe = Loan.Create("Zoe", 100m);
            var amy = Loan.Create("Amy", 900m);
            var bob = Loan.Create("Bob", 500m);
            bob.RegisterPayment(500m); // Bob becomes Paid.

            context.Loans.Add(zoe);
            context.Loans.Add(amy);
            context.Loans.Add(bob);
            await context.SaveChangesAsync(CancellationToken.None);

            return databaseName;
        }

        [Fact]
        public async Task Handle_DefaultPaging_ReturnsAllItemsWithMetadata()
        {
            var databaseName = await SeedAsync();
            await using var readContext = TestDbContextFactory.CreateReadContext(databaseName);
            var handler = new ListLoansHandler(readContext);

            var result = await handler.Handle(
                new ListLoansQuery(1, 10, null, null, null),
                CancellationToken.None);

            result.TotalCount.Should().Be(3);
            result.Page.Should().Be(1);
            result.PageSize.Should().Be(10);
            result.Items.Should().HaveCount(3);
        }

        [Fact]
        public async Task Handle_SortByApplicantNameAscending_OrdersAlphabetically()
        {
            var databaseName = await SeedAsync();
            await using var readContext = TestDbContextFactory.CreateReadContext(databaseName);
            var handler = new ListLoansHandler(readContext);

            var result = await handler.Handle(
                new ListLoansQuery(1, 10, "applicantName", "asc", null),
                CancellationToken.None);

            result.Items.Select(item => item.ApplicantName)
                .Should().ContainInOrder("Amy", "Bob", "Zoe");
        }

        [Fact]
        public async Task Handle_SortByAmountDescending_OrdersByAmount()
        {
            var databaseName = await SeedAsync();
            await using var readContext = TestDbContextFactory.CreateReadContext(databaseName);
            var handler = new ListLoansHandler(readContext);

            var result = await handler.Handle(
                new ListLoansQuery(1, 10, "amount", "desc", null),
                CancellationToken.None);

            result.Items.Select(item => item.Amount)
                .Should().ContainInOrder(900m, 500m, 100m);
        }

        [Fact]
        public async Task Handle_FilterByStatus_ReturnsOnlyMatchingLoans()
        {
            var databaseName = await SeedAsync();
            await using var readContext = TestDbContextFactory.CreateReadContext(databaseName);
            var handler = new ListLoansHandler(readContext);

            var result = await handler.Handle(
                new ListLoansQuery(1, 10, null, null, LoanStatus.Paid),
                CancellationToken.None);

            result.TotalCount.Should().Be(1);
            result.Items.Should().ContainSingle()
                .Which.ApplicantName.Should().Be("Bob");
        }

        [Fact]
        public async Task Handle_SecondPage_ReturnsRemainingItems()
        {
            var databaseName = await SeedAsync();
            await using var readContext = TestDbContextFactory.CreateReadContext(databaseName);
            var handler = new ListLoansHandler(readContext);

            var result = await handler.Handle(
                new ListLoansQuery(2, 2, "applicantName", "asc", null),
                CancellationToken.None);

            result.Page.Should().Be(2);
            result.PageSize.Should().Be(2);
            result.TotalCount.Should().Be(3);
            result.Items.Should().ContainSingle()
                .Which.ApplicantName.Should().Be("Zoe");
        }

        [Fact]
        public async Task Handle_OutOfRangePagingValues_AreClamped()
        {
            var databaseName = await SeedAsync();
            await using var readContext = TestDbContextFactory.CreateReadContext(databaseName);
            var handler = new ListLoansHandler(readContext);

            var result = await handler.Handle(
                new ListLoansQuery(0, 5000, null, null, null),
                CancellationToken.None);

            result.Page.Should().Be(1);
            result.PageSize.Should().Be(100);
        }
    }
}
