using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Fundo.Abstractions.Cqrs;
using Fundo.Applications.WebApi.Domain.Loans;
using Fundo.Applications.WebApi.Features.Loans.Shared;
using Fundo.Applications.WebApi.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fundo.Applications.WebApi.Features.Loans.ListLoans
{
    /// <summary>
    /// Builds a page of loans with whitelisted sorting and optional status filtering.
    /// </summary>
    public sealed class ListLoansHandler : IQueryHandler<ListLoansQuery, PagedResult<LoanListItem>>
    {
        private const int MinimumPage = 1;
        private const int MinimumPageSize = 1;
        private const int MaximumPageSize = 100;

        private readonly IReadDbContext _readDbContext;

        public ListLoansHandler(IReadDbContext readDbContext)
        {
            _readDbContext = readDbContext;
        }

        public async Task<PagedResult<LoanListItem>> Handle(ListLoansQuery request, CancellationToken cancellationToken)
        {
            var page = Math.Max(MinimumPage, request.Page);
            var pageSize = Math.Clamp(request.PageSize, MinimumPageSize, MaximumPageSize);

            var query = _readDbContext.Loans.AsNoTracking();

            if (request.Status is not null)
            {
                query = query.Where(loan => loan.Status == request.Status.Value);
            }

            var totalCount = await query.CountAsync(cancellationToken);

            query = ApplyOrdering(query, request.SortBy, request.SortDir);

            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(loan => new LoanListItem(
                    loan.Id,
                    loan.ApplicantName,
                    loan.Amount,
                    loan.CurrentBalance,
                    loan.Status))
                .ToListAsync(cancellationToken);

            return new PagedResult<LoanListItem>(items, page, pageSize, totalCount);
        }

        private static IQueryable<Loan> ApplyOrdering(IQueryable<Loan> query, string? sortBy, string? sortDir)
        {
            var descending = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
            var key = sortBy?.ToLowerInvariant();

            return (key, descending) switch
            {
                ("applicantname", false) => query.OrderBy(loan => loan.ApplicantName),
                ("applicantname", true) => query.OrderByDescending(loan => loan.ApplicantName),
                ("amount", false) => query.OrderBy(loan => loan.Amount),
                ("amount", true) => query.OrderByDescending(loan => loan.Amount),
                ("currentbalance", false) => query.OrderBy(loan => loan.CurrentBalance),
                ("currentbalance", true) => query.OrderByDescending(loan => loan.CurrentBalance),
                ("status", false) => query.OrderBy(loan => loan.Status),
                ("status", true) => query.OrderByDescending(loan => loan.Status),
                ("id", false) => query.OrderBy(loan => loan.Id),
                ("id", true) => query.OrderByDescending(loan => loan.Id),
                // Stable, deterministic default ordering.
                _ => query.OrderByDescending(loan => loan.Id)
            };
        }
    }
}
