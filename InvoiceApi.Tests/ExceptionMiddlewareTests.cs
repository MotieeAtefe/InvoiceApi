using InvoiceApi.Exceptions;
using InvoiceApi.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;
namespace InvoiceApi.Tests
{
    public class ExceptionMiddlewareTests
    {
        [Fact]
        public async Task Invoke_WhenBadRequestException_Returns400ProblemDetails()
        {
            //arrange
            var context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();
            context.TraceIdentifier = "trace-1";

            RequestDelegate next = _ => throw new BadRequestException("bad input");
            var logger = NullLogger<ExceptionMiddleware>.Instance;
            var middlaware = new ExceptionMiddleware(next, logger);

            //act
            await middlaware.Invoke(context);

            //assert

            context.Response.Body.Seek(0, SeekOrigin.Begin);
            var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
            using var doc = JsonDocument.Parse(body);

            Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
            Assert.Equal("application/problem+json", context.Response.ContentType);
            Assert.Equal(400, doc.RootElement.GetProperty("status").GetInt32());
            Assert.Equal("Bad Request", doc.RootElement.GetProperty("title").GetString());
            Assert.Equal("bad input", doc.RootElement.GetProperty("detail").GetString());
            Assert.Equal("trace-1", doc.RootElement.GetProperty("traceId").GetString());
        }

        [Fact]
        public async Task Invoke_WhenUnauthorizedException_Returns401ProblemDetails()
        {
            //arrange
            var context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();
            context.TraceIdentifier = "trace-2";

            RequestDelegate next = _ => throw new UnauthorizedException("wrong access");
            var logger = NullLogger<ExceptionMiddleware>.Instance;
            var middlaware = new ExceptionMiddleware(next, logger);

            //act
            await middlaware.Invoke(context);

            //assert

            context.Response.Body.Seek(0, SeekOrigin.Begin);
            var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
            using var doc = JsonDocument.Parse(body);

            Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
            Assert.Equal("application/problem+json", context.Response.ContentType);
            Assert.Equal(401, doc.RootElement.GetProperty("status").GetInt32());
            Assert.Equal("Unauthorized", doc.RootElement.GetProperty("title").GetString());
            Assert.Equal("wrong access", doc.RootElement.GetProperty("detail").GetString());
            Assert.Equal("trace-2", doc.RootElement.GetProperty("traceId").GetString());
        }

        [Fact]
        public async Task Invoke_WhenConflictException_Returns409ProblemDetails()
        {
            //arrange
            var context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();
            context.TraceIdentifier = "trace-3";

            RequestDelegate next = _ => throw new ConflictException("Conflict");
            var logger = NullLogger<ExceptionMiddleware>.Instance;
            var middlaware = new ExceptionMiddleware(next, logger);

            //act
            await middlaware.Invoke(context);

            //assert

            context.Response.Body.Seek(0, SeekOrigin.Begin);
            var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
            using var doc = JsonDocument.Parse(body);

            Assert.Equal(StatusCodes.Status409Conflict, context.Response.StatusCode);
            Assert.Equal("application/problem+json", context.Response.ContentType);
            Assert.Equal(409, doc.RootElement.GetProperty("status").GetInt32());
            Assert.Equal("Conflict", doc.RootElement.GetProperty("title").GetString());
            Assert.Equal("Conflict", doc.RootElement.GetProperty("detail").GetString());
            Assert.Equal("trace-3", doc.RootElement.GetProperty("traceId").GetString());
        }

        [Fact]
        public async Task Invoke_WhenNotFoundException_Returns404ProblemDetails()
        {
            //arrange
            var context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();
            context.TraceIdentifier = "trace-4";

            RequestDelegate next = _ => throw new NotFoundException("Not Found");
            var logger = NullLogger<ExceptionMiddleware>.Instance;
            var middlaware = new ExceptionMiddleware(next, logger);

            //act
            await middlaware.Invoke(context);

            //assert

            context.Response.Body.Seek(0, SeekOrigin.Begin);
            var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
            using var doc = JsonDocument.Parse(body);

            Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
            Assert.Equal("application/problem+json", context.Response.ContentType);
            Assert.Equal(404, doc.RootElement.GetProperty("status").GetInt32());
            Assert.Equal("Not Found", doc.RootElement.GetProperty("title").GetString());
            Assert.Equal("Not Found", doc.RootElement.GetProperty("detail").GetString());
            Assert.Equal("trace-4", doc.RootElement.GetProperty("traceId").GetString());
        }
        [Fact]
        public async Task Invoke_WhenInternalServerError_Returns500ProblemDetails()
        {
            //arrange
            var context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();
            context.TraceIdentifier = "trace-5";

            RequestDelegate next = _ => throw new Exception("db password leaked");
            var logger = NullLogger<ExceptionMiddleware>.Instance;
            var middlaware = new ExceptionMiddleware(next, logger);

            //act
            await middlaware.Invoke(context);

            //assert

            context.Response.Body.Seek(0, SeekOrigin.Begin);
            var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
            using var doc = JsonDocument.Parse(body);

            Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
            Assert.Equal("application/problem+json", context.Response.ContentType);
            Assert.Equal(500, doc.RootElement.GetProperty("status").GetInt32());
            Assert.Equal("Internal Server Error", doc.RootElement.GetProperty("title").GetString());
            Assert.Equal(
                "An unexpected error occurred. Please contact the system administrator.",
                doc.RootElement.GetProperty("detail").GetString());
            Assert.Equal("trace-5", doc.RootElement.GetProperty("traceId").GetString());
        }
    }

}
