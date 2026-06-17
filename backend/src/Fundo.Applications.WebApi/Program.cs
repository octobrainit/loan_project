using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Fundo.Applications.WebApi.Common.Logging;
using Fundo.Applications.WebApi.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Formatting.Compact;

namespace Fundo.Applications.WebApi
{
    [ExcludeFromCodeCoverage]
    public static class Program
    {
        public static async Task Main(string[] args)
        {
            Log.Logger = new LoggerConfiguration()
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Application", "Fundo.Loans")
                .Enrich.With(new TraceIdentifierEnricher())
                .WriteTo.Console(new CompactJsonFormatter())
                .CreateLogger();

            try
            {
                Log.Information("Starting Fundo Loans API");

                var host = CreateHostBuilder(args).Build();

                await InitializeDatabaseAsync(host);

                await host.RunAsync();
            }
            catch (Exception exception)
            {
                Log.Fatal(exception, "Fundo Loans API terminated unexpectedly");
            }
            finally
            {
                Log.Information("Fundo Loans API shutting down");
                Log.CloseAndFlush();
            }
        }

        public static IHostBuilder CreateHostBuilder(string[] args)
        {
            return Host.CreateDefaultBuilder(args)
                .UseSerilog()
                .ConfigureWebHostDefaults(webHostBuilder => webHostBuilder.UseStartup<Startup>());
        }

        private static async Task InitializeDatabaseAsync(IHost host)
        {
            // The integration test harness sets this flag so it can provide its own in-memory store.
            var configuration = host.Services.GetRequiredService<IConfiguration>();

            if (configuration.GetValue<bool>("SkipDatabaseInitialization"))
            {
                return;
            }

            await DatabaseInitializer.InitializeAsync(host.Services, CancellationToken.None);
        }
    }
}
