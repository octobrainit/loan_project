namespace Fundo.Applications.WebApi.Features.Loans.MakePayment
{
    /// <summary>
    /// HTTP body for registering a payment against a loan.
    /// </summary>
    public sealed record MakePaymentRequest(decimal Amount);
}
