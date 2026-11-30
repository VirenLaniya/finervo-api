using Finervo.API.Shared.Middlewares;
using Finervo.Application.Common.Interfaces;
using Finervo.Shared.Constants;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using System.Text;
using System.Text.Json;

namespace Finervo.ApiTests.Shared.Middlewares;

public sealed class ExceptionHandlingMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_ShouldContinue_WhenNextMiddlewareSucceeds()
    {
        var requestContext = Substitute.For<IRequestContext>();
        var context = new DefaultHttpContext();
        var nextCalled = false;

        RequestDelegate next = httpContext =>
        {
            nextCalled = true;
            httpContext.Response.StatusCode = StatusCodes.Status204NoContent;
            return Task.CompletedTask;
        };

        var middleware = new ExceptionHandlingMiddleware(
            next,
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context, requestContext);

        Assert.True(nextCalled);
        Assert.Equal(
            StatusCodes.Status204NoContent,
            context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_ShouldReturn500_WhenUnhandledExceptionOccurs()
    {
        var requestContext = Substitute.For<IRequestContext>();
        var context = CreateHttpContext();

        RequestDelegate next = _ =>
            throw new InvalidOperationException(
                "Sensitive internal exception");

        var middleware = new ExceptionHandlingMiddleware(
            next,
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context, requestContext);

        Assert.Equal(
            StatusCodes.Status500InternalServerError,
            context.Response.StatusCode);

        Assert.Contains(
            "application/json",
            context.Response.ContentType);

        var body = await ReadResponseBodyAsync(context);

        Assert.DoesNotContain(
            "Sensitive internal exception",
            body);
    }

    [Fact]
    public async Task InvokeAsync_ShouldReturn400_WhenValidationExceptionOccurs()
    {
        var requestContext = Substitute.For<IRequestContext>();
        var context = CreateHttpContext();

        var validationException = new ValidationException(
        [
            new ValidationFailure(
            "FirstName",
            "First name is required"),
        new ValidationFailure(
            "FirstName",
            "First name is invalid"),
        new ValidationFailure(
            "Email",
            "Email is invalid")
        ]);

        RequestDelegate next = _ =>
            throw validationException;

        var middleware = new ExceptionHandlingMiddleware(
            next,
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context, requestContext);

        Assert.Equal(
            StatusCodes.Status400BadRequest,
            context.Response.StatusCode);

        Assert.Contains(
            "application/json",
            context.Response.ContentType);

        var body = await ReadResponseBodyAsync(context);

        using var document = JsonDocument.Parse(body);

        var validationErrors = document.RootElement
            .GetProperty("validationErrors");

        var firstNameErrors = validationErrors
            .GetProperty("firstName")
            .EnumerateArray()
            .Select(error => error.GetString())
            .ToArray();

        Assert.Equal(
            [
                "First name is required",
            "First name is invalid"
            ],
            firstNameErrors);

        Assert.Equal(
            "Email is invalid",
            validationErrors
                .GetProperty("email")[0]
                .GetString());
    }

    [Fact]
    public async Task InvokeAsync_ShouldInitializeRequestContext()
    {
        var requestContext = Substitute.For<IRequestContext>();
        var context = new DefaultHttpContext();

        context.Request.Headers[CustomHeaders.CorrelationId] =
            "correlation-id";

        RequestDelegate next = _ =>
            throw new InvalidOperationException();

        var middleware = new ExceptionHandlingMiddleware(
            next,
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context, requestContext);

        requestContext.Received(1).Initialize(
            "correlation-id",
            "anonymous");
    }

    [Fact]
    public async Task HandleExceptionAsync_ShouldReturnGenericServerError()
    {
        var context = new DefaultHttpContext();

        await ExceptionHandlingMiddleware.HandleExceptionAsync(context);

        Assert.Equal(
            StatusCodes.Status500InternalServerError,
            context.Response.StatusCode);

        Assert.Contains(
            "application/json",
            context.Response.ContentType);

        var body = await ReadResponseBodyAsync(context);

        Assert.DoesNotContain(
            "System.Exception",
            body);
    }

    [Fact]
    public async Task HandleValidationExceptionAsync_ShouldGroupErrorsByCamelCaseProperty()
    {
        var context = new DefaultHttpContext
        {
            Response =
        {
            Body = new MemoryStream()
        }
        };

        var exception = new ValidationException(
        [
            new ValidationFailure(
            "UserName",
            "Username is required"),
        new ValidationFailure(
            "UserName",
            "Username is invalid")
        ]);

        await ExceptionHandlingMiddleware
            .HandleValidationExceptionAsync(context, exception);

        Assert.Equal(
            StatusCodes.Status400BadRequest,
            context.Response.StatusCode);

        Assert.Contains(
            "application/json",
            context.Response.ContentType);

        var body = await ReadResponseBodyAsync(context);

        using var document = JsonDocument.Parse(body);

        var errors = document.RootElement
            .GetProperty("validationErrors")
            .GetProperty("userName")
            .EnumerateArray()
            .Select(error => error.GetString())
            .ToArray();

        Assert.Equal(
            [
                "Username is required",
            "Username is invalid"
            ],
            errors);
    }

    private static async Task<string> ReadResponseBodyAsync(
        HttpContext context)
    {
        context.Response.Body.Position = 0;

        using var reader = new StreamReader(
            context.Response.Body,
            Encoding.UTF8,
            leaveOpen: true);

        return await reader.ReadToEndAsync();
    }

    private static DefaultHttpContext CreateHttpContext()
    {
        return new DefaultHttpContext
        {
            Response =
        {
            Body = new MemoryStream()
        }
        };
    }
}