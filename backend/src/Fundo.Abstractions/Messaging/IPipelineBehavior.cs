using System.Threading;
using System.Threading.Tasks;

namespace Fundo.Abstractions.Messaging
{
    /// <summary>
    /// Wraps request handling to add cross-cutting behavior such as validation or logging.
    /// </summary>
    public interface IPipelineBehavior<TRequest, TResponse>
    {
        Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken);
    }
}
