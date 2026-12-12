using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Text.Json;
using System.Threading.Tasks;
using InvoiceApi.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceApi.Middleware
{
    // You may need to install the Microsoft.AspNetCore.Http.Abstractions package into your project
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionMiddleware> _logger;


        public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
        {
            _next = next;
            _logger = logger;

        }

        public async Task Invoke(HttpContext httpContext)
        {
            try
            {
                await _next(httpContext);
            }
            catch (Exception ex)
            {
                var statusCode = GetStatusCode(ex);
                _logger.LogError(
                    ex,
                    "An exception occurred. Message: {Message}. StatusCode: {StatusCode}. TraceId: {TraceId}",
                    ex.Message,
                    statusCode,
                    httpContext.TraceIdentifier);

                if (httpContext.Response.HasStarted)
                {
                    throw;
                }

                await WriteProblemDetailsAsync(httpContext, ex, statusCode);

            }
        }
        private int GetStatusCode(Exception exception)
        {
            switch (exception)
            {
                case BadRequestException _:
                    return 400;
                case UnauthorizedException _:
                    return 401;
                case NotFoundException _:
                    return 404;
                case ConflictException _:
                    return 409;
                default:
                    return 500;


            }
        }
        private string GetTitle(int statusCode)
        {
            switch (statusCode)
            {
                case 400:
                    return "Bad Request";
                case 401:
                    return "Unauthorized";
                case 404:
                    return "Not Found";
                case 409:
                    return "Conflict";
                default:
                    return "Internal Server Error";
            }
        }

        private async Task WriteProblemDetailsAsync(
                HttpContext httpContext,
                Exception exception,
                int statusCode)
        {
            var problemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = GetTitle(statusCode),
                Detail = exception is AppException
                    ? exception.Message
                    : "An unexpected error occurred. Please contact the system administrator.",
                Instance = httpContext.Request.Path
            };

            problemDetails.Extensions["traceId"] =
                httpContext.TraceIdentifier;

            httpContext.Response.ContentType = "application/problem+json";
            httpContext.Response.StatusCode = statusCode;

            var json = JsonSerializer.Serialize(
                problemDetails,
                new JsonSerializerOptions(JsonSerializerDefaults.Web));

            await httpContext.Response.WriteAsync(json);
        }

    }


    // Extension method used to add the middleware to the HTTP request pipeline.
    public static class ExceptionMiddlewareExtensions
    {
        public static IApplicationBuilder UseExceptionMiddleware(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<ExceptionMiddleware>();
        }
    }
}
