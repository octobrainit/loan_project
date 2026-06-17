using Fundo.Abstractions.Messaging;

namespace Fundo.Abstractions.Cqrs
{
    /// <summary>
    /// Handles a <see cref="ICommand{TResponse}"/>.
    /// </summary>
    public interface ICommandHandler<TCommand, TResponse> : IRequestHandler<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
        where TResponse : struct
    {
    }
}
