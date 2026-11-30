using Finervo.API.Shared.Middlewares;
using Finervo.Application.Common.Interfaces;
using Finervo.Shared.Constants;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using System.Net;
using System.Security.Claims;

namespace Finervo.ApiTests.Shared.Middlewares;

public sealed class RequestContextMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_ShouldUseProvidedCorrelationId()
    {
        var requestContext = Substitute.For<IRequestContext>();
        var nextCalled = false;

        var builder = WebApplication.CreateBuilder();

        builder.WebHost.UseTestServer();

        builder.Services.AddSingleton<IRequestContext>(
            requestContext);

        var app = builder.Build();

        app.UseMiddleware<RequestContextMiddleware>();

        app.MapGet(
            "/test",
            () =>
            {
                nextCalled = true;
                return Results.Ok();
            });

        await app.StartAsync();

        try
        {
            using var client = app.GetTestClient();

            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                "/test");

            request.Headers.Add(
                CustomHeaders.CorrelationId,
                "provided-correlation-id");

            using var response = await client.SendAsync(request);

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            Assert.True(nextCalled);

            requestContext.Received(1).Initialize(
                "provided-correlation-id",
                "anonymous");

            Assert.True(
                response.Headers.TryGetValues(
                    CustomHeaders.CorrelationId,
                    out var values));

            Assert.Equal(
                "provided-correlation-id",
                Assert.Single(values));
        }
        finally
        {
            await app.StopAsync();
            await app.DisposeAsync();
        }
    }

    [Fact]
    public async Task InvokeAsync_ShouldGenerateCorrelationId_WhenHeaderIsMissing()
    {
        var requestContext = Substitute.For<IRequestContext>();

        string? initializedCorrelationId = null;
        string? initializedUserId = null;

        requestContext
            .When(x => x.Initialize(
                Arg.Any<string>(),
                Arg.Any<string>()))
            .Do(callInfo =>
            {
                initializedCorrelationId =
                    callInfo.ArgAt<string>(0);

                initializedUserId =
                    callInfo.ArgAt<string>(1);
            });

        var builder = WebApplication.CreateBuilder();

        builder.WebHost.UseTestServer();

        builder.Services.AddSingleton<IRequestContext>(
            requestContext);

        var app = builder.Build();

        app.UseMiddleware<RequestContextMiddleware>();

        app.MapGet(
            "/test",
            () => Results.Ok());

        await app.StartAsync();

        try
        {
            using var client = app.GetTestClient();

            using var response = await client.GetAsync("/test");

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            Assert.False(
                string.IsNullOrWhiteSpace(
                    initializedCorrelationId));

            Assert.True(
                Guid.TryParse(
                    initializedCorrelationId,
                    out _));

            Assert.Equal(
                "anonymous",
                initializedUserId);

            Assert.True(
                response.Headers.TryGetValues(
                    CustomHeaders.CorrelationId,
                    out var values));

            Assert.Equal(
                initializedCorrelationId,
                Assert.Single(values));
        }
        finally
        {
            await app.StopAsync();
            await app.DisposeAsync();
        }
    }

    [Fact]
    public async Task InvokeAsync_ShouldUseAuthenticatedUserId()
    {
        var requestContext = Substitute.For<IRequestContext>();
        var context = new DefaultHttpContext();
        var userId = Guid.NewGuid().ToString();

        context.User = new ClaimsPrincipal(
            new ClaimsIdentity(
            [
                new Claim(
                    ClaimTypes.NameIdentifier,
                    userId)
            ],
            authenticationType: "Test"));

        RequestDelegate next = async httpContext =>
        {
            await httpContext.Response.StartAsync();
        };

        var middleware = new RequestContextMiddleware(next);

        await middleware.InvokeAsync(context, requestContext);

        requestContext.Received(1).Initialize(
            Arg.Any<string>(),
            userId);
    }

    [Fact]
    public async Task InvokeAsync_ShouldUseAnonymous_WhenUserIdClaimIsMissing()
    {
        var requestContext = Substitute.For<IRequestContext>();
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(
                new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.Email, "user@example.com")
                ],
                authenticationType: "Test"))
        };

        RequestDelegate next = async httpContext =>
        {
            await httpContext.Response.StartAsync();
        };

        var middleware = new RequestContextMiddleware(next);

        await middleware.InvokeAsync(context, requestContext);

        requestContext.Received(1).Initialize(
            Arg.Any<string>(),
            "anonymous");
    }

    [Fact]
    public async Task InvokeAsync_ShouldCallNextMiddleware()
    {
        var requestContext = Substitute.For<IRequestContext>();
        var context = new DefaultHttpContext();
        var nextCalled = false;

        RequestDelegate next = httpContext =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = new RequestContextMiddleware(next);

        await middleware.InvokeAsync(context, requestContext);

        Assert.True(nextCalled);
    }

    [Fact]
    public async Task InvokeAsync_ShouldAddCorrelationIdToResponseHeaders()
    {
        var requestContext = Substitute.For<IRequestContext>();

        var builder = WebApplication.CreateBuilder();

        builder.WebHost.UseTestServer();

        builder.Services.AddSingleton<IRequestContext>(
            requestContext);

        var app = builder.Build();

        app.UseMiddleware<RequestContextMiddleware>();

        app.MapGet(
            "/test",
            () => Results.Ok());

        await app.StartAsync();

        try
        {
            using var client = app.GetTestClient();

            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                "/test");

            request.Headers.Add(
                CustomHeaders.CorrelationId,
                "request-correlation-id");

            using var response = await client.SendAsync(request);

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            Assert.True(
                response.Headers.TryGetValues(
                    CustomHeaders.CorrelationId,
                    out var values));

            Assert.Equal(
                "request-correlation-id",
                Assert.Single(values));

            requestContext.Received(1).Initialize(
                "request-correlation-id",
                "anonymous");
        }
        finally
        {
            await app.StopAsync();
            await app.DisposeAsync();
        }
    }
}