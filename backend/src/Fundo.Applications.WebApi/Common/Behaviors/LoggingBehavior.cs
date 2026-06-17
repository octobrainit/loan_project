using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Fundo.Abstractions.Messaging;
using Microsoft.Extensions.Logging;

namespace Fundo.Applications.WebApi.Common.Behaviors
{
    /// <summary>
    /// Logs the start and completion of each request together with the elapsed time.
    /// </summary>
    public sealed class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    {
        private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

        public LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
        {
            _logger = logger;
        }

        public async Task<TResponse> Handle(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken cancellationToken)
        {
            var requestName = typeof(TRequest).Name;
            var startedAt = Stopwatch.GetTimestamp();

            _logger.LogInformation("Handling {RequestName}", requestName);

            var response = await next();

            var elapsedTicks = Stopwatch.GetTimestamp() - startedAt;
            var elapsedMilliseconds = elapsedTicks * 1000d / Stopwatch.Frequency;
            _logger.LogInformation(
                "Handled {RequestName} in {ElapsedMilliseconds} ms",
                requestName,
                elapsedMilliseconds);

            return response;
        }
    }
}
