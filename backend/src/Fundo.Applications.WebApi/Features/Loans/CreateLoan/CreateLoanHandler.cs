using System.Threading;
using System.Threading.Tasks;
using Fundo.Abstractions.Cqrs;
using Fundo.Applications.WebApi.Domain.Loans;
using Fundo.Applications.WebApi.Features.Loans.Shared;
using Fundo.Applications.WebApi.Infrastructure.Persistence;

namespace Fundo.Applications.WebApi.Features.Loans.CreateLoan
{
    /// <summary>
    /// Persists a new loan and returns its API representation.
    /// </summary>
    public sealed class CreateLoanHandler : ICommandHandler<CreateLoanCommand, LoanResponse>
    {
        private readonly IWriteDbContext _writeDbContext;

        public CreateLoanHandler(IWriteDbContext writeDbContext)
        {
            _writeDbContext = writeDbContext;
        }

        public async Task<LoanResponse> Handle(CreateLoanCommand request, CancellationToken cancellationToken)
        {
            var loan = Loan.Create(request.ApplicantName, request.Amount);

            _writeDbContext.Loans.Add(loan);
            await _writeDbContext.SaveChangesAsync(cancellationToken);

            return LoanResponse.From(loan);
        }
    }
}
