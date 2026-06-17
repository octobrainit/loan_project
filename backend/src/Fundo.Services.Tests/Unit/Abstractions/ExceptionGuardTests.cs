using System;
using FluentAssertions;
using Fundo.Abstractions.Exceptions;
using Xunit;

namespace Fundo.Services.Tests.Unit.Abstractions
{
    public class ExceptionGuardTests
    {
        [Fact]
        public void DomainValidationException_RaiseError_AlwaysThrows()
        {
            var act = () => DomainValidationException.RaiseError("bad");

            act.Should().Throw<DomainValidationException>()
                .Which.Errors.Should().ContainSingle().Which.Should().Be("bad");
        }

        [Fact]
        public void DomainValidationException_RaiseErrorIf_DoesNotThrowWhenFalse()
        {
            var act = () => DomainValidationException.RaiseErrorIf(false, "bad");

            act.Should().NotThrow();
        }

        [Fact]
        public void BusinessRuleException_RaiseError_AlwaysThrows()
        {
            var act = () => BusinessRuleException.RaiseError("conflict");

            act.Should().Throw<BusinessRuleException>()
                .Which.StatusCode.Should().Be(409);
        }

        [Fact]
        public void BusinessRuleException_RaiseErrorIf_DoesNotThrowWhenFalse()
        {
            var act = () => BusinessRuleException.RaiseErrorIf(false, "conflict");

            act.Should().NotThrow();
        }

        [Fact]
        public void NotFoundException_BuildsExpectedMessage()
        {
            var id = Guid.NewGuid();

            var act = () => NotFoundException.RaiseErrorIf(true, "Loan", id);

            act.Should().Throw<NotFoundException>()
                .Which.Errors.Should().ContainSingle()
                .Which.Should().Be($"Loan '{id}' was not found.");
        }

        [Fact]
        public void NotFoundException_RaiseErrorIf_DoesNotThrowWhenFound()
        {
            var act = () => NotFoundException.RaiseErrorIf(false, "Loan", Guid.NewGuid());

            act.Should().NotThrow();
        }

        [Fact]
        public void RequestValidationException_CarriesAllMessages()
        {
            var act = () => RequestValidationException.RaiseErrorIf(true, "one", "two");

            act.Should().Throw<RequestValidationException>()
                .Which.Errors.Should().BeEquivalentTo("one", "two");
        }

        [Fact]
        public void RequestValidationException_RaiseErrorIf_DoesNotThrowWhenValid()
        {
            var act = () => RequestValidationException.RaiseErrorIf(false, "one");

            act.Should().NotThrow();
        }

        [Fact]
        public void AppException_Message_JoinsErrors()
        {
            RequestValidationException? captured = null;
            try
            {
                RequestValidationException.RaiseErrorIf(true, "alpha", "beta");
            }
            catch (RequestValidationException exception)
            {
                captured = exception;
            }

            captured!.Message.Should().Be("alpha | beta");
        }
    }
}
