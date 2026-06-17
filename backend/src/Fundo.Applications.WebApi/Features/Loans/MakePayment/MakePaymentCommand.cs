using System;
using Fundo.Abstractions.Cqrs;
using Fundo.Applications.WebApi.Features.Loans.Shared;

namespace Fundo.Applications.WebApi.Features.Loans.MakePayment
{
    /// <summary>
    /// Registers a payment of <see cref="Amount"/> against the loan identified by <see cref="LoanId"/>.
    /// </summary>
    public sealed record MakePaymentCommand(Guid LoanId, decimal Amount) : ICommand<LoanResponse>;
}
