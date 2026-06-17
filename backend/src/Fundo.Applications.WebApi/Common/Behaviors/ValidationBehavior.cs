using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation;
using Fundo.Abstractions.Exceptions;
using Fundo.Abstractions.Messaging;

namespace Fundo.Applications.WebApi.Common.Behaviors
{
    /// <summary>
    /// Runs FluentValidation validators for the request before the handler executes.
    /// </summary>
    public sealed class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    {
        private readonly IEnumerable<IValidator<TRequest>> _validators;

        public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
        {
            _validators = validators;
        }

        public async Task<TResponse> Handle(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken cancellationToken)
        {
            var context = new ValidationContext<TRequest>(request);

            var failures = new List<string>();
            foreach (var validator in _validators)
            {
                var result = await validator.ValidateAsync(context, cancellationToken);
                failures.AddRange(result.Errors
                    .Where(failure => failure is not null)
                    .Select(failure => failure.ErrorMessage));
            }

            RequestValidationException.RaiseErrorIf(failures.Count > 0, failures.ToArray());

            return await next();
        }
    }
}
