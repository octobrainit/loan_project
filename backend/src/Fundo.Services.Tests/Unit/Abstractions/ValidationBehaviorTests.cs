using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FluentValidation;
using Fundo.Abstractions.Exceptions;
using Fundo.Abstractions.Messaging;
using Fundo.Applications.WebApi.Common.Behaviors;
using Xunit;

namespace Fundo.Services.Tests.Unit.Abstractions
{
    public class ValidationBehaviorTests
    {
        public sealed record SampleRequest(string Name) : IRequest<SampleResult>;

        public readonly record struct SampleResult(bool Reached);

        private sealed class SampleValidator : AbstractValidator<SampleRequest>
        {
            public SampleValidator()
            {
                RuleFor(request => request.Name).NotEmpty().WithMessage("Name is required.");
            }
        }

        [Fact]
        public async Task Handle_WhenInvalid_RaisesRequestValidationException()
        {
            var behavior = new ValidationBehavior<SampleRequest, SampleResult>(
                new IValidator<SampleRequest>[] { new SampleValidator() });

            RequestHandlerDelegate<SampleResult> next = () => Task.FromResult(new SampleResult(true));

            var act = () => behavior.Handle(new SampleRequest(string.Empty), next, CancellationToken.None);

            (await act.Should().ThrowAsync<RequestValidationException>())
                .Where(exception => exception.StatusCode == 400)
                .Which.Errors.Should().Contain("Name is required.");
        }

        [Fact]
        public async Task Handle_WhenValid_CallsNext()
        {
            var behavior = new ValidationBehavior<SampleRequest, SampleResult>(
                new IValidator<SampleRequest>[] { new SampleValidator() });

            RequestHandlerDelegate<SampleResult> next = () => Task.FromResult(new SampleResult(true));

            var result = await behavior.Handle(new SampleRequest("valid"), next, CancellationToken.None);

            result.Reached.Should().BeTrue();
        }

        [Fact]
        public async Task Handle_WithNoValidators_CallsNext()
        {
            var behavior = new ValidationBehavior<SampleRequest, SampleResult>(
                new List<IValidator<SampleRequest>>());

            RequestHandlerDelegate<SampleResult> next = () => Task.FromResult(new SampleResult(true));

            var result = await behavior.Handle(new SampleRequest(string.Empty), next, CancellationToken.None);

            result.Reached.Should().BeTrue();
        }
    }
}
