using System;
using Fundo.Abstractions.Cqrs;
using Fundo.Applications.WebApi.Features.Loans.Shared;

namespace Fundo.Applications.WebApi.Features.Loans.GetLoanById
{
    /// <summary>
    /// Retrieves a single loan by its identifier.
    /// </summary>
    public sealed record GetLoanByIdQuery(Guid LoanId) : IQuery<LoanResponse>;
}
