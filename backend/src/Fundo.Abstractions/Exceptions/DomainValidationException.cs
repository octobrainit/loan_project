using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Fundo.Abstractions.Exceptions
{
    /// <summary>
    /// Raised when domain input is invalid (HTTP 422). Call sites use the static guard helpers
    /// so that <c>throw</c> never appears outside this type.
    /// </summary>
    public sealed class DomainValidationException : DomainException
    {
        public override int StatusCode => 422;

        private DomainValidationException(IReadOnlyList<string> errors)
            : base(errors)
        {
        }

        public static void RaiseError(string message)
        {
            throw new DomainValidationException(new[] { message });
        }

        public static void RaiseErrorIf([DoesNotReturnIf(true)] bool isBroken, string message)
        {
            if (isBroken)
            {
                throw new DomainValidationException(new[] { message });
            }
        }
    }
}
