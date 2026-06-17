using System;
using Fundo.Applications.WebApi.Domain.Loans;

namespace Fundo.Applications.WebApi.Features.Loans.Shared
{
    /// <summary>
    /// API representation of a loan inside a paged list.
    /// </summary>
    public readonly record struct LoanListItem(
        Guid Id,
        string ApplicantName,
        decimal Amount,
        decimal CurrentBalance,
        LoanStatus Status)
    {
        public static LoanListItem From(Loan loan) =>
            new(loan.Id, loan.ApplicantName, loan.Amount, loan.CurrentBalance, loan.Status);
    }
}
