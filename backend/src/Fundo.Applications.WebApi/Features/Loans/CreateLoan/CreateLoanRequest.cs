namespace Fundo.Applications.WebApi.Features.Loans.CreateLoan
{
    /// <summary>
    /// HTTP body for creating a loan.
    /// </summary>
    public sealed record CreateLoanRequest(string ApplicantName, decimal Amount);
}
