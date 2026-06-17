using Fundo.Abstractions.Messaging;

namespace Fundo.Abstractions.Cqrs
{
    /// <summary>
    /// Handles a <see cref="IQuery{TResponse}"/>. Query handlers must read only.
    /// </summary>
    public interface IQueryHandler<TQuery, TResponse> : IRequestHandler<TQuery, TResponse>
        where TQuery : IQuery<TResponse>
        where TResponse : struct
    {
    }
}
