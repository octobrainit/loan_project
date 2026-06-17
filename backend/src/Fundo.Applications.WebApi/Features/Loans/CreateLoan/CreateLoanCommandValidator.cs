using FluentValidation;

namespace Fundo.Applications.WebApi.Features.Loans.CreateLoan
{
    /// <summary>
    /// Request-level validation for <see cref="CreateLoanCommand"/>.
    /// </summary>
    public sealed class CreateLoanCommandValidator : AbstractValidator<CreateLoanCommand>
    {
        public CreateLoanCommandValidator()
        {
            RuleFor(command => command.ApplicantName)
                .NotEmpty().WithMessage("Applicant name is required.")
                .MaximumLength(200).WithMessage("Applicant name must be 200 characters or fewer.");

            RuleFor(command => command.Amount)
                .GreaterThan(0).WithMessage("Amount must be greater than zero.");
        }
    }
}
