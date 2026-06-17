using System;
using FluentAssertions;
using Fundo.Abstractions.Exceptions;
using Fundo.Applications.WebApi.Domain.Loans;
using Xunit;

namespace Fundo.Services.Tests.Unit.Domain
{
    public class LoanTests
    {
        [Fact]
        public void Create_WithValidInput_InitializesActiveLoan()
        {
            var loan = Loan.Create("Ada Lovelace", 1000m);

            loan.Id.Should().NotBeEmpty();
            loan.ApplicantName.Should().Be("Ada Lovelace");
            loan.Amount.Should().Be(1000m);
            loan.CurrentBalance.Should().Be(1000m);
            loan.Status.Should().Be(LoanStatus.Active);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void Create_WithMissingApplicantName_RaisesDomainValidationException(string? applicantName)
        {
            var act = () => Loan.Create(applicantName!, 1000m);

            act.Should().Throw<DomainValidationException>()
                .Where(exception => exception.StatusCode == 422)
                .Which.Errors.Should().ContainSingle()
                .Which.Should().Be("Applicant name is required.");
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-150.55)]
        public void Create_WithNonPositiveAmount_RaisesDomainValidationException(decimal amount)
        {
            var act = () => Loan.Create("Ada Lovelace", amount);

            act.Should().Throw<DomainValidationException>()
                .Where(exception => exception.StatusCode == 422)
                .Which.Errors.Should().Contain("Amount must be greater than zero.");
        }

        [Fact]
        public void RegisterPayment_WithPartialAmount_ReducesBalanceAndStaysActive()
        {
            var loan = Loan.Create("Ada Lovelace", 1000m);

            loan.RegisterPayment(400m);

            loan.CurrentBalance.Should().Be(600m);
            loan.Status.Should().Be(LoanStatus.Active);
        }

        [Fact]
        public void RegisterPayment_PayingFullBalance_FlipsStatusToPaid()
        {
            var loan = Loan.Create("Ada Lovelace", 1000m);

            loan.RegisterPayment(1000m);

            loan.CurrentBalance.Should().Be(0m);
            loan.Status.Should().Be(LoanStatus.Paid);
        }

        [Fact]
        public void RegisterPayment_ExceedingBalance_RaisesBusinessRuleException()
        {
            var loan = Loan.Create("Ada Lovelace", 1000m);

            var act = () => loan.RegisterPayment(1500m);

            act.Should().Throw<BusinessRuleException>()
                .Where(exception => exception.StatusCode == 409)
                .Which.Errors.Should().Contain("Payment exceeds the current balance.");
        }

        [Fact]
        public void RegisterPayment_OnPaidLoan_RaisesBusinessRuleException()
        {
            var loan = Loan.Create("Ada Lovelace", 1000m);
            loan.RegisterPayment(1000m);

            var act = () => loan.RegisterPayment(10m);

            act.Should().Throw<BusinessRuleException>()
                .Where(exception => exception.StatusCode == 409)
                .Which.Errors.Should().Contain("Loan is already paid.");
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-50)]
        public void RegisterPayment_WithNonPositiveAmount_RaisesDomainValidationException(decimal amount)
        {
            var loan = Loan.Create("Ada Lovelace", 1000m);

            var act = () => loan.RegisterPayment(amount);

            act.Should().Throw<DomainValidationException>()
                .Where(exception => exception.StatusCode == 422)
                .Which.Errors.Should().Contain("Payment amount must be greater than zero.");
        }
    }
}
