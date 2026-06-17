using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Fundo.Abstractions.DependencyInjection;
using Fundo.Abstractions.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Fundo.Services.Tests.Unit.Abstractions
{
    public class MediatorTests
    {
        public readonly record struct Echo(string Text) : IRequest<EchoResult>;

        public readonly record struct EchoResult(string Value);

        public sealed class EchoHandler : IRequestHandler<Echo, EchoResult>
        {
            public Task<EchoResult> Handle(Echo request, CancellationToken cancellationToken) =>
                Task.FromResult(new EchoResult(request.Text));
        }

        public sealed class RecordingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        {
            private readonly List<string> _log;
            private readonly string _name;

            public RecordingBehavior(List<string> log, string name)
            {
                _log = log;
                _name = name;
            }

            public async Task<TResponse> Handle(
                TRequest request,
                RequestHandlerDelegate<TResponse> next,
                CancellationToken cancellationToken)
            {
                _log.Add($"{_name}:before");
                var response = await next();
                _log.Add($"{_name}:after");
                return response;
            }
        }

        [Fact]
        public async Task Send_ResolvesHandlerAndReturnsResponse()
        {
            var services = new ServiceCollection();
            services.AddMediator(typeof(MediatorTests).Assembly);

            var provider = services.BuildServiceProvider();
            var sender = provider.GetRequiredService<ISender>();

            var result = await sender.Send(new Echo("hello"), CancellationToken.None);

            result.Value.Should().Be("hello");
        }

        [Fact]
        public async Task Send_InvokesBehaviorsInRegistrationOrderAroundHandler()
        {
            var log = new List<string>();

            var services = new ServiceCollection();
            services.AddScoped<ISender, Mediator>();
            services.AddTransient<IRequestHandler<Echo, EchoResult>, EchoHandler>();
            services.AddTransient<IPipelineBehavior<Echo, EchoResult>>(_ => new RecordingBehavior<Echo, EchoResult>(log, "first"));
            services.AddTransient<IPipelineBehavior<Echo, EchoResult>>(_ => new RecordingBehavior<Echo, EchoResult>(log, "second"));

            var provider = services.BuildServiceProvider();
            var sender = provider.GetRequiredService<ISender>();

            await sender.Send(new Echo("ordering"), CancellationToken.None);

            log.Should().ContainInOrder("first:before", "second:before", "second:after", "first:after");
        }

        [Fact]
        public async Task Send_WithNullRequest_Throws()
        {
            var services = new ServiceCollection();
            services.AddMediator(typeof(MediatorTests).Assembly);
            var provider = services.BuildServiceProvider();
            var sender = provider.GetRequiredService<ISender>();

            Func<Task> act = async () => await sender.Send<EchoResult>(null!, CancellationToken.None);

            await act.Should().ThrowAsync<System.ArgumentNullException>();
        }
    }
}
