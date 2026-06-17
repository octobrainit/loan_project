using System.Threading;
using System.Threading.Tasks;

namespace Fundo.Abstractions.Messaging
{
    /// <summary>
    /// Handles a request of type <typeparamref name="TRequest"/> and returns a <typeparamref name="TResponse"/>.
    /// </summary>
    public interface IRequestHandler<in TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
    }
}
