using System.Collections.Generic;

namespace Fundo.Applications.WebApi.Features.Loans.Shared
{
    /// <summary>
    /// A single page of results together with paging metadata.
    /// </summary>
    public readonly record struct PagedResult<TItem>(
        IReadOnlyList<TItem> Items,
        int Page,
        int PageSize,
        int TotalCount);
}
