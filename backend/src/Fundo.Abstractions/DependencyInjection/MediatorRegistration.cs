using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Fundo.Abstractions.Messaging;
using Microsoft.Extensions.DependencyInjection;

namespace Fundo.Abstractions.DependencyInjection
{
    /// <summary>
    /// Registers the in-process mediator and scans assemblies for request handlers and pipeline behaviors.
    /// </summary>
    public static class MediatorRegistration
    {
        public static IServiceCollection AddMediator(this IServiceCollection services, params Assembly[] assemblies)
        {
            services.AddScoped<ISender, Mediator>();

            foreach (var assembly in assemblies)
            {
                RegisterImplementations(services, assembly, typeof(IRequestHandler<,>));
                RegisterImplementations(services, assembly, typeof(IPipelineBehavior<,>));
            }

            return services;
        }

        private static void RegisterImplementations(IServiceCollection services, Assembly assembly, Type openInterface)
        {
            // Concrete, closed types only. Open generic behaviors are registered explicitly by the host.
            var implementations = assembly.GetTypes()
                .Where(type => type is { IsAbstract: false, IsInterface: false }
                               && !type.ContainsGenericParameters);

            foreach (var implementation in implementations)
            {
                var matchingServices = implementation.GetInterfaces()
                    .Where(serviceInterface => serviceInterface.IsGenericType
                                               && serviceInterface.GetGenericTypeDefinition() == openInterface);

                foreach (var serviceInterface in matchingServices)
                {
                    services.AddTransient(serviceInterface, implementation);
                }
            }
        }
    }
}
