using FluentValidation;

namespace Fundo.Applications.WebApi.Features.Loans.MakePayment
{
    /// <summary>
    /// Request-level validation for <see cref="MakePaymentCommand"/>.
    /// </summary>
    public sealed class MakePaymentCommandValidator : AbstractValidator<MakePaymentCommand>
    {
        public MakePaymentCommandValidator()
        {
            RuleFor(command => command.Amount)
                .GreaterThan(0).WithMessage("Payment amount must be greater than zero.");
        }
    }
}
