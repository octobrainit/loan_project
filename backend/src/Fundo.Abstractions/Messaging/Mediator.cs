using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;

namespace Fundo.Abstractions.Messaging
{
    /// <summary>
    /// Default <see cref="ISender"/> implementation. Resolves the request handler from the
    /// container, wraps it with the registered pipeline behaviors (in registration order, with the
    /// handler as the innermost call), and invokes the composed pipeline.
    /// </summary>
    public sealed class Mediator : ISender
    {
        private readonly IServiceProvider _serviceProvider;

        // Caches the strongly-typed invoker per concrete request type so reflection happens only once.
        private static readonly ConcurrentDictionary<Type, MethodInfo> InvokerCache = new();

        private static readonly MethodInfo SendImplementationMethod = typeof(Mediator)
            .GetMethod(nameof(SendImplementation), BindingFlags.Instance | BindingFlags.NonPublic)!;

        public Mediator(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken)
        {
            if (request is null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            var requestType = request.GetType();

            // Bind the private generic helper to (concreteRequestType, TResponse) once and cache it.
            var invoker = InvokerCache.GetOrAdd(
                requestType,
                static (type, responseType) => SendImplementationMethod.MakeGenericMethod(type, responseType),
                typeof(TResponse));

            return (Task<TResponse>)invoker.Invoke(this, new object[] { request, cancellationToken })!;
        }

        // Invoked via reflection with concrete generic arguments, keeping TResponse strongly typed end-to-end.
        private Task<TResponse> SendImplementation<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken)
            where TRequest : IRequest<TResponse>
        {
            var handler = _serviceProvider.GetRequiredService<IRequestHandler<TRequest, TResponse>>();

            RequestHandlerDelegate<TResponse> pipeline = () => handler.Handle(request, cancellationToken);

            var behaviors = _serviceProvider.GetServices<IPipelineBehavior<TRequest, TResponse>>();

            // Wrap behaviors around the handler in reverse so the first-registered behavior runs outermost.
            var orderedBehaviors = new List<IPipelineBehavior<TRequest, TResponse>>(behaviors);
            for (var index = orderedBehaviors.Count - 1; index >= 0; index--)
            {
                var behavior = orderedBehaviors[index];
                var next = pipeline;
                pipeline = () => behavior.Handle(request, next, cancellationToken);
            }

            return pipeline();
        }
    }
}
