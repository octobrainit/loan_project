using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Fundo.Abstractions.Exceptions;
using Fundo.Applications.WebApi.Domain.Loans;
using Fundo.Applications.WebApi.Features.Loans.GetLoanById;
using Xunit;

namespace Fundo.Services.Tests.Unit.Features
{
    public class GetLoanByIdHandlerTests
    {
        [Fact]
        public async Task Handle_WhenLoanExists_ReturnsResponse()
        {
            var databaseName = TestDbContextFactory.NewDatabaseName();
            var loan = Loan.Create("Margaret Hamilton", 4200m);

            await using (var seedContext = TestDbContextFactory.CreateWriteContext(databaseName))
            {
                seedContext.Loans.Add(loan);
                await seedContext.SaveChangesAsync(CancellationToken.None);
            }

            await using var readContext = TestDbContextFactory.CreateReadContext(databaseName);
            var handler = new GetLoanByIdHandler(readContext);

            var response = await handler.Handle(new GetLoanByIdQuery(loan.Id), CancellationToken.None);

            response.Id.Should().Be(loan.Id);
            response.ApplicantName.Should().Be("Margaret Hamilton");
            response.Amount.Should().Be(4200m);
            response.Status.Should().Be(LoanStatus.Active);
        }

        [Fact]
        public async Task Handle_WhenLoanMissing_RaisesNotFoundException()
        {
            var databaseName = TestDbContextFactory.NewDatabaseName();
            await using var readContext = TestDbContextFactory.CreateReadContext(databaseName);
            var handler = new GetLoanByIdHandler(readContext);

            var act = () => handler.Handle(new GetLoanByIdQuery(Guid.NewGuid()), CancellationToken.None);

            await act.Should().ThrowAsync<NotFoundException>()
                .Where(exception => exception.StatusCode == 404);
        }
    }
}
