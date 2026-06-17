namespace Fundo.Abstractions.Messaging
{
    /// <summary>
    /// Marker interface for a request that produces a response of type <typeparamref name="TResponse"/>.
    /// </summary>
    public interface IRequest<out TResponse>
    {
    }
}
