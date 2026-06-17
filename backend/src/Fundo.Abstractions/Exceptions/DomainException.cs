using System.Collections.Generic;

namespace Fundo.Abstractions.Exceptions
{
    /// <summary>
    /// Base class for errors raised by the domain model when an invariant is broken.
    /// </summary>
    public abstract class DomainException : AppException
    {
        protected DomainException(IReadOnlyList<string> errors)
            : base(errors)
        {
        }
    }
}
