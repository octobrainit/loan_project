using System.Threading.Tasks;

namespace Fundo.Abstractions.Messaging
{
    /// <summary>
    /// Represents the continuation that invokes the next behavior in the pipeline, ending at the handler.
    /// </summary>
    public delegate Task<TResponse> RequestHandlerDelegate<TResponse>();
}
