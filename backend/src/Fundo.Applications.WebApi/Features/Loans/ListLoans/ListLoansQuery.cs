using Fundo.Abstractions.Cqrs;
using Fundo.Applications.WebApi.Domain.Loans;
using Fundo.Applications.WebApi.Features.Loans.Shared;

namespace Fundo.Applications.WebApi.Features.Loans.ListLoans
{
    /// <summary>
    /// Retrieves a sorted, optionally filtered page of loans.
    /// </summary>
    public sealed record ListLoansQuery(
        int Page,
        int PageSize,
        string? SortBy,
        string? SortDir,
        LoanStatus? Status) : IQuery<PagedResult<LoanListItem>>;
}
