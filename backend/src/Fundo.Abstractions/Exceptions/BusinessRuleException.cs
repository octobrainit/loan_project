using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Fundo.Abstractions.Exceptions
{
    /// <summary>
    /// Raised when a business rule is violated against otherwise valid input (HTTP 409).
    /// </summary>
    public sealed class BusinessRuleException : DomainException
    {
        public override int StatusCode => 409;

        private BusinessRuleException(IReadOnlyList<string> errors)
            : base(errors)
        {
        }

        public static void RaiseError(string message)
        {
            throw new BusinessRuleException(new[] { message });
        }

        public static void RaiseErrorIf([DoesNotReturnIf(true)] bool isBroken, string message)
        {
            if (isBroken)
            {
                throw new BusinessRuleException(new[] { message });
            }
        }
    }
}
