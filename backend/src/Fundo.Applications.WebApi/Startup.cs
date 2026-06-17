using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO.Compression;
using System.Linq;
using System.Text.Json.Serialization;
using FluentValidation;
using Fundo.Abstractions.DependencyInjection;
using Fundo.Abstractions.Messaging;
using Fundo.Applications.WebApi.Common.Behaviors;
using Fundo.Applications.WebApi.Common.ErrorHandling;
using Fundo.Applications.WebApi.Common.Logging;
using Fundo.Applications.WebApi.Infrastructure.Authentication;
using Fundo.Applications.WebApi.Infrastructure.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi.Models;
using Serilog;

namespace Fundo.Applications.WebApi
{
    [ExcludeFromCodeCoverage]
    public class Startup
    {
        private const string CorsPolicyName = "FrontendCorsPolicy";
        private const string FrontendOrigin = "http://localhost:4200";

        private readonly IConfiguration _configuration;

        public Startup(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public void ConfigureServices(IServiceCollection services)
        {
            services
                .AddControllers()
                .AddJsonOptions(options =>
                    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

            services.AddEndpointsApiExplorer();
            AddSwagger(services);

            AddPersistence(services);

            services.AddMediator(typeof(Startup).Assembly);
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));

            services.AddValidatorsFromAssembly(typeof(Startup).Assembly, includeInternalTypes: true);

            services.AddKeycloakJwtAuthentication(_configuration);
            services.AddAuthorization();

            services.AddCors(options => options.AddPolicy(
                CorsPolicyName,
                policy => policy
                    .WithOrigins(FrontendOrigin)
                    .AllowAnyHeader()
                    .AllowAnyMethod()));

            AddResponseCompression(services);
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            app.UseSerilogRequestLogging();
            app.UseResponseCompression();

            app.UseSwagger();
            app.UseSwaggerUI();

            app.UseMiddleware<CorrelationIdMiddleware>();
            app.UseMiddleware<ExceptionHandlingMiddleware>();

            app.UseRouting();
            app.UseCors(CorsPolicyName);
            app.UseAuthentication();
            app.UseAuthorization();
            app.UseEndpoints(endpoints => endpoints.MapControllers());
        }

        private void AddPersistence(IServiceCollection services)
        {
            var connectionString = _configuration.GetConnectionString("LoansDatabase");

            // Scoped DbContext (one per request). We deliberately avoid AddDbContextPool here:
            // pooling registers the options as a singleton, which conflicts with the per-request
            // (scoped) in-memory contexts the integration tests swap in. A scoped context is the
            // standard, safe default; pooling can be reintroduced behind a test-aware registration.
            services.AddDbContext<LoanWriteDbContext>(options =>
                options.UseSqlServer(connectionString));
            services.AddDbContext<LoanReadDbContext>(options =>
                options.UseSqlServer(connectionString));

            services.AddScoped<IWriteDbContext>(provider => provider.GetRequiredService<LoanWriteDbContext>());
            services.AddScoped<IReadDbContext>(provider => provider.GetRequiredService<LoanReadDbContext>());
        }

        private static void AddSwagger(IServiceCollection services)
        {
            services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "Fundo Loans API",
                    Version = "v1"
                });

                var jwtScheme = new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Enter a Keycloak-issued JWT bearer token."
                };

                options.AddSecurityDefinition("Bearer", jwtScheme);

                // Swashbuckle 6.x / Microsoft.OpenApi 1.x: the requirement references the named
                // scheme via an OpenApiReference with ReferenceType.SecurityScheme.
                options.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    }] = new List<string>()
                });
            });
        }

        private static void AddResponseCompression(IServiceCollection services)
        {
            services.AddResponseCompression(options =>
            {
                options.EnableForHttps = true;
                options.Providers.Add<BrotliCompressionProvider>();
                options.Providers.Add<GzipCompressionProvider>();
                options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(new[] { "application/json" });
            });

            services.Configure<BrotliCompressionProviderOptions>(options => options.Level = CompressionLevel.Fastest);
            services.Configure<GzipCompressionProviderOptions>(options => options.Level = CompressionLevel.Fastest);
        }
    }
}
