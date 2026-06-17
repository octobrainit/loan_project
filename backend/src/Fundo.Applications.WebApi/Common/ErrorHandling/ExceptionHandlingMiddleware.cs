using System;
using System.Threading.Tasks;
using Fundo.Abstractions.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;

namespace Fundo.Applications.WebApi.Common.ErrorHandling
{
    /// <summary>
    /// Translates application and unexpected exceptions into RFC 7807 problem responses.
    /// </summary>
    public sealed class ExceptionHandlingMiddleware
    {
        private const string ProblemJsonContentType = "application/problem+json";

        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;

        public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (AppException appException)
            {
                _logger.LogWarning(
                    appException,
                    "Handled application exception with status {StatusCode}",
                    appException.StatusCode);

                await WriteProblemAsync(
                    context,
                    appException.StatusCode,
                    ReasonPhrases.GetReasonPhrase(appException.StatusCode),
                    appException.Errors);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "An unexpected error occurred while processing the request");

                await WriteProblemAsync(
                    context,
                    StatusCodes.Status500InternalServerError,
                    ReasonPhrases.GetReasonPhrase(StatusCodes.Status500InternalServerError),
                    new[] { "An unexpected error occurred." });
            }
        }

        private static async Task WriteProblemAsync(
            HttpContext context,
            int statusCode,
            string title,
            System.Collections.Generic.IReadOnlyList<string> errors)
        {
            var problem = new ProblemDetails
            {
                Status = statusCode,
                Title = title
            };
            problem.Extensions["errors"] = errors;

            context.Response.Clear();
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = ProblemJsonContentType;

            await context.Response.WriteAsJsonAsync(problem, problem.GetType(), options: null, ProblemJsonContentType);
        }
    }
}
