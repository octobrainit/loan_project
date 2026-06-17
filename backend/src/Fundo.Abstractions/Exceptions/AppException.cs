using System;
using System.Collections.Generic;

namespace Fundo.Abstractions.Exceptions
{
    /// <summary>
    /// Base class for application errors that map to an HTTP status code and a set of messages.
    /// </summary>
    public abstract class AppException : Exception
    {
        public IReadOnlyList<string> Errors { get; }

        public abstract int StatusCode { get; }

        protected AppException(IReadOnlyList<string> errors)
            : base(string.Join(" | ", errors))
        {
            Errors = errors;
        }
    }
}
