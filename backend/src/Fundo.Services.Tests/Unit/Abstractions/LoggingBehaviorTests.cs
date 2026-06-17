using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Fundo.Abstractions.Messaging;
using Fundo.Applications.WebApi.Common.Behaviors;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Fundo.Services.Tests.Unit.Abstractions
{
    public class LoggingBehaviorTests
    {
        public readonly record struct Ping : IRequest<Pong>;

        public readonly record struct Pong(bool Reached);

        [Fact]
        public async Task Handle_PassesThroughResponse()
        {
            var behavior = new LoggingBehavior<Ping, Pong>(
                NullLogger<LoggingBehavior<Ping, Pong>>.Instance);

            RequestHandlerDelegate<Pong> next = () => Task.FromResult(new Pong(true));

            var result = await behavior.Handle(new Ping(), next, CancellationToken.None);

            result.Reached.Should().BeTrue();
        }
    }
}
