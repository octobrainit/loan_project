using System.Threading;
using System.Threading.Tasks;
using Fundo.Abstractions.Cqrs;
using Fundo.Abstractions.Exceptions;
using Fundo.Applications.WebApi.Domain.Loans;
using Fundo.Applications.WebApi.Features.Loans.Shared;
using Fundo.Applications.WebApi.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fundo.Applications.WebApi.Features.Loans.MakePayment
{
    /// <summary>
    /// Loads the tracked loan, applies the payment through the domain model, and persists the change.
    /// </summary>
    public sealed class MakePaymentHandler : ICommandHandler<MakePaymentCommand, LoanResponse>
    {
        private readonly IWriteDbContext _writeDbContext;

        public MakePaymentHandler(IWriteDbContext writeDbContext)
        {
            _writeDbContext = writeDbContext;
        }

        public async Task<LoanResponse> Handle(MakePaymentCommand request, CancellationToken cancellationToken)
        {
            var loan = await _writeDbContext.Loans
                .FirstOrDefaultAsync(candidate => candidate.Id == request.LoanId, cancellationToken);

            NotFoundException.RaiseErrorIf(loan is null, nameof(Loan), request.LoanId);

            loan!.RegisterPayment(request.Amount);
            await _writeDbContext.SaveChangesAsync(cancellationToken);

            return LoanResponse.From(loan);
        }
    }
}
