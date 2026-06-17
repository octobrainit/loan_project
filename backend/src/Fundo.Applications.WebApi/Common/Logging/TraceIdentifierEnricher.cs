using System.Diagnostics;
using Serilog.Core;
using Serilog.Events;

namespace Fundo.Applications.WebApi.Common.Logging
{
    /// <summary>
    /// Enriches log events with the current activity's trace and span identifiers when available.
    /// </summary>
    public sealed class TraceIdentifierEnricher : ILogEventEnricher
    {
        public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
        {
            var activity = Activity.Current;
            if (activity is null)
            {
                return;
            }

            logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("TraceId", activity.TraceId.ToString()));
            logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("SpanId", activity.SpanId.ToString()));
        }
    }
}
