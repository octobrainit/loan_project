using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Fundo.Abstractions.Exceptions;
using Fundo.Applications.WebApi.Domain.Loans;
using Fundo.Applications.WebApi.Features.Loans.CreateLoan;
using Xunit;

namespace Fundo.Services.Tests.Unit.Features
{
    public class CreateLoanHandlerTests
    {
        [Fact]
        public async Task Handle_PersistsLoanAndReturnsResponse()
        {
            var databaseName = TestDbContextFactory.NewDatabaseName();
            await using var writeContext = TestDbContextFactory.CreateWriteContext(databaseName);
            var handler = new CreateLoanHandler(writeContext);

            var response = await handler.Handle(new CreateLoanCommand("Grace Hopper", 2500m), CancellationToken.None);

            response.ApplicantName.Should().Be("Grace Hopper");
            response.Amount.Should().Be(2500m);
            response.CurrentBalance.Should().Be(2500m);
            response.Status.Should().Be(LoanStatus.Active);

            await using var assertContext = TestDbContextFactory.CreateWriteContext(databaseName);
            var stored = assertContext.Loans.Single();
            stored.Id.Should().Be(response.Id);
            stored.ApplicantName.Should().Be("Grace Hopper");
        }

        [Fact]
        public async Task Handle_WithInvalidAmount_RaisesDomainValidationException()
        {
            var databaseName = TestDbContextFactory.NewDatabaseName();
            await using var writeContext = TestDbContextFactory.CreateWriteContext(databaseName);
            var handler = new CreateLoanHandler(writeContext);

            var act = () => handler.Handle(new CreateLoanCommand("Grace Hopper", 0m), CancellationToken.None);

            await act.Should().ThrowAsync<DomainValidationException>();
        }
    }
}
