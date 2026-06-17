using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Fundo.Abstractions.Exceptions
{
    /// <summary>
    /// Raised by the validation pipeline behavior when request input fails validation (HTTP 400).
    /// </summary>
    public sealed class RequestValidationException : AppException
    {
        public override int StatusCode => 400;

        private RequestValidationException(IReadOnlyList<string> errors)
            : base(errors)
        {
        }

        public static void RaiseErrorIf([DoesNotReturnIf(true)] bool isInvalid, params string[] errors)
        {
            if (isInvalid)
            {
                throw new RequestValidationException(errors);
            }
        }
    }
}
