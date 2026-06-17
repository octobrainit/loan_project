using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Fundo.Abstractions.Cqrs;
using Fundo.Abstractions.Exceptions;
using Fundo.Applications.WebApi.Domain.Loans;
using Fundo.Applications.WebApi.Features.Loans.Shared;
using Fundo.Applications.WebApi.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fundo.Applications.WebApi.Features.Loans.GetLoanById
{
    /// <summary>
    /// Reads a loan from the read store and projects it directly to a <see cref="LoanResponse"/>.
    /// </summary>
    public sealed class GetLoanByIdHandler : IQueryHandler<GetLoanByIdQuery, LoanResponse>
    {
        private readonly IReadDbContext _readDbContext;

        public GetLoanByIdHandler(IReadDbContext readDbContext)
        {
            _readDbContext = readDbContext;
        }

        public async Task<LoanResponse> Handle(GetLoanByIdQuery request, CancellationToken cancellationToken)
        {
            var response = await _readDbContext.Loans
                .AsNoTracking()
                .Where(loan => loan.Id == request.LoanId)
                .Select(loan => new LoanResponse(
                    loan.Id,
                    loan.ApplicantName,
                    loan.Amount,
                    loan.CurrentBalance,
                    loan.Status))
                .Cast<LoanResponse?>()
                .FirstOrDefaultAsync(cancellationToken);

            NotFoundException.RaiseErrorIf(response is null, nameof(Loan), request.LoanId);

            return response!.Value;
        }
    }
}
