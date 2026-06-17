using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Fundo.Abstractions.Exceptions;
using Fundo.Applications.WebApi.Domain.Loans;
using Fundo.Applications.WebApi.Features.Loans.MakePayment;
using Xunit;

namespace Fundo.Services.Tests.Unit.Features
{
    public class MakePaymentHandlerTests
    {
        [Fact]
        public async Task Handle_AppliesPaymentAndPersistsBalance()
        {
            var databaseName = TestDbContextFactory.NewDatabaseName();
            var loan = Loan.Create("Alan Turing", 1000m);

            await using (var seedContext = TestDbContextFactory.CreateWriteContext(databaseName))
            {
                seedContext.Loans.Add(loan);
                await seedContext.SaveChangesAsync(CancellationToken.None);
            }

            await using var writeContext = TestDbContextFactory.CreateWriteContext(databaseName);
            var handler = new MakePaymentHandler(writeContext);

            var response = await handler.Handle(new MakePaymentCommand(loan.Id, 400m), CancellationToken.None);

            response.CurrentBalance.Should().Be(600m);
            response.Status.Should().Be(LoanStatus.Active);

            await using var assertContext = TestDbContextFactory.CreateWriteContext(databaseName);
            assertContext.Loans.Single().CurrentBalance.Should().Be(600m);
        }

        [Fact]
        public async Task Handle_FullPayment_FlipsStatusToPaid()
        {
            var databaseName = TestDbContextFactory.NewDatabaseName();
            var loan = Loan.Create("Alan Turing", 1000m);

            await using (var seedContext = TestDbContextFactory.CreateWriteContext(databaseName))
            {
                seedContext.Loans.Add(loan);
                await seedContext.SaveChangesAsync(CancellationToken.None);
            }

            await using var writeContext = TestDbContextFactory.CreateWriteContext(databaseName);
            var handler = new MakePaymentHandler(writeContext);

            var response = await handler.Handle(new MakePaymentCommand(loan.Id, 1000m), CancellationToken.None);

            response.CurrentBalance.Should().Be(0m);
            response.Status.Should().Be(LoanStatus.Paid);
        }

        [Fact]
        public async Task Handle_WhenLoanMissing_RaisesNotFoundException()
        {
            var databaseName = TestDbContextFactory.NewDatabaseName();
            await using var writeContext = TestDbContextFactory.CreateWriteContext(databaseName);
            var handler = new MakePaymentHandler(writeContext);

            var act = () => handler.Handle(new MakePaymentCommand(Guid.NewGuid(), 100m), CancellationToken.None);

            await act.Should().ThrowAsync<NotFoundException>()
                .Where(exception => exception.StatusCode == 404);
        }

        [Fact]
        public async Task Handle_WhenPaymentExceedsBalance_RaisesBusinessRuleException()
        {
            var databaseName = TestDbContextFactory.NewDatabaseName();
            var loan = Loan.Create("Alan Turing", 1000m);

            await using (var seedContext = TestDbContextFactory.CreateWriteContext(databaseName))
            {
                seedContext.Loans.Add(loan);
                await seedContext.SaveChangesAsync(CancellationToken.None);
            }

            await using var writeContext = TestDbContextFactory.CreateWriteContext(databaseName);
            var handler = new MakePaymentHandler(writeContext);

            var act = () => handler.Handle(new MakePaymentCommand(loan.Id, 5000m), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleException>()
                .Where(exception => exception.StatusCode == 409);
        }
    }
}
