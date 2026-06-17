using System;
using Fundo.Applications.WebApi.Domain.Loans;

namespace Fundo.Applications.WebApi.Features.Loans.Shared
{
    /// <summary>
    /// API representation of a single loan. The status is serialized as a string by the host's JSON options.
    /// </summary>
    public readonly record struct LoanResponse(
        Guid Id,
        string ApplicantName,
        decimal Amount,
        decimal CurrentBalance,
        LoanStatus Status)
    {
        public static LoanResponse From(Loan loan) =>
            new(loan.Id, loan.ApplicantName, loan.Amount, loan.CurrentBalance, loan.Status);
    }
}
