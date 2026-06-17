using System.Threading;
using System.Threading.Tasks;

namespace Fundo.Abstractions.Messaging
{
    /// <summary>
    /// Sends a request to its handler through the configured pipeline.
    /// </summary>
    public interface ISender
    {
        Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken);
    }
}
