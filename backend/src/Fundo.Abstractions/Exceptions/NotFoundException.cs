using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Fundo.Abstractions.Exceptions
{
    /// <summary>
    /// Raised by handlers when a requested entity does not exist (HTTP 404).
    /// </summary>
    public sealed class NotFoundException : AppException
    {
        public override int StatusCode => 404;

        private NotFoundException(IReadOnlyList<string> errors)
            : base(errors)
        {
        }

        public static void RaiseErrorIf([DoesNotReturnIf(true)] bool isMissing, string entityName, object id)
        {
            if (isMissing)
            {
                var message = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} '{1}' was not found.",
                    entityName,
                    id);
                throw new NotFoundException(new[] { message });
            }
        }
    }
}
