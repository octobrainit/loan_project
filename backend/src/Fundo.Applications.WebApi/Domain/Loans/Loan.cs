using System;
using Fundo.Abstractions.Exceptions;

namespace Fundo.Applications.WebApi.Domain.Loans
{
    /// <summary>
    /// Loan aggregate root. All state changes go through behavior methods that protect invariants.
    /// </summary>
    public sealed class Loan
    {
        public Guid Id { get; private set; }

        public string ApplicantName { get; private set; } = string.Empty;

        public decimal Amount { get; private set; }

        public decimal CurrentBalance { get; private set; }

        public LoanStatus Status { get; private set; }

        // Required by EF Core to materialize the entity; populates the private setters.
        private Loan()
        {
        }

        public static Loan Create(string applicantName, decimal amount)
        {
            DomainValidationException.RaiseErrorIf(string.IsNullOrWhiteSpace(applicantName), "Applicant name is required.");
            DomainValidationException.RaiseErrorIf(amount <= 0, "Amount must be greater than zero.");

            return new Loan
            {
                Id = Guid.NewGuid(),
                ApplicantName = applicantName,
                Amount = amount,
                CurrentBalance = amount,
                Status = LoanStatus.Active
            };
        }

        public void RegisterPayment(decimal amount)
        {
            DomainValidationException.RaiseErrorIf(amount <= 0, "Payment amount must be greater than zero.");
            BusinessRuleException.RaiseErrorIf(Status == LoanStatus.Paid, "Loan is already paid.");
            BusinessRuleException.RaiseErrorIf(amount > CurrentBalance, "Payment exceeds the current balance.");

            CurrentBalance -= amount;

            if (CurrentBalance == 0)
            {
                Status = LoanStatus.Paid;
            }
        }
    }
}
