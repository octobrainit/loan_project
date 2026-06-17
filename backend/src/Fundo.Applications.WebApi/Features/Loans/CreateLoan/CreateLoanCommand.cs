using Fundo.Abstractions.Cqrs;
using Fundo.Applications.WebApi.Features.Loans.Shared;

namespace Fundo.Applications.WebApi.Features.Loans.CreateLoan
{
    /// <summary>
    /// Creates a new loan for the given applicant and amount.
    /// </summary>
    public sealed record CreateLoanCommand(string ApplicantName, decimal Amount) : ICommand<LoanResponse>;
}
