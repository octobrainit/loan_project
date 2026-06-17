using Fundo.Abstractions.Messaging;

namespace Fundo.Abstractions.Cqrs
{
    /// <summary>
    /// A read-only request that returns a value-type response.
    /// </summary>
    public interface IQuery<TResponse> : IRequest<TResponse>
        where TResponse : struct
    {
    }
}
