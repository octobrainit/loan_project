namespace Fundo.Abstractions.Messaging
{
    /// <summary>
    /// Represents a void response for requests that produce no meaningful value.
    /// </summary>
    public readonly record struct Unit
    {
        public static readonly Unit Value = new();
    }
}
