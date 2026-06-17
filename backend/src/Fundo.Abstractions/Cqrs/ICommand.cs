using Fundo.Abstractions.Messaging;

namespace Fundo.Abstractions.Cqrs
{
    /// <summary>
    /// A state-changing request that returns a value-type response.
    /// </summary>
    public interface ICommand<TResponse> : IRequest<TResponse>
        where TResponse : struct
    {
    }
}
