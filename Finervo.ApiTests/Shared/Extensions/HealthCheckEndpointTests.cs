using Finervo.API.Shared.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using System.Net;
using System.Text.Json;

namespace Finervo.ApiTests.Shared.Extensions;

public sealed class HealthCheckEndpointTests
{
    [Fact]
    public async Task Health_ShouldReturnOk()
    {
        await using var testApplication = await CreateApplicationAsync();

        using var response = await testApplication.Client.GetAsync(
            "/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(
            "application/json",
            response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Health_ShouldReturnLivenessStatus()
    {
        await using var testApplication = await CreateApplicationAsync();

        using var response = await testApplication.Client.GetAsync(
            "/health");

        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);

        Assert.Equal(
            "Healthy",
            document.RootElement
                .GetProperty("status")
                .GetString());

        Assert.Empty(
            document.RootElement
                .GetProperty("checks")
                .EnumerateArray());
    }

    [Fact]
    public async Task HealthReady_ShouldReturnOk_WhenChecksAreHealthy()
    {
        await using var testApplication = await CreateApplicationAsync(
            services =>
            {
                services.AddHealthChecks()
                    .AddCheck(
                        "test",
                        () => HealthCheckResult.Healthy());
            });

        using var response = await testApplication.Client.GetAsync(
            "/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);

        Assert.Equal(
            "Healthy",
            document.RootElement
                .GetProperty("status")
                .GetString());

        Assert.Contains(
            document.RootElement
                .GetProperty("checks")
                .EnumerateArray(),
            check =>
                check.GetProperty("name").GetString() == "test");
    }

    [Fact]
    public async Task HealthDb_ShouldReturnOk_WhenDatabaseCheckIsHealthy()
    {
        await using var testApplication = await CreateApplicationAsync(
            services =>
            {
                services.AddHealthChecks()
                    .AddCheck(
                        "postgres",
                        () => HealthCheckResult.Healthy(),
                        tags: ["db"]);
            });

        using var response = await testApplication.Client.GetAsync(
            "/health/db");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);

        Assert.Contains(
            document.RootElement
                .GetProperty("checks")
                .EnumerateArray(),
            check =>
                check.GetProperty("name").GetString() == "postgres");
    }

    [Fact]
    public async Task HealthReady_ShouldReturnUnhealthy_WhenCheckFails()
    {
        await using var testApplication = await CreateApplicationAsync(
            services =>
            {
                services.AddHealthChecks()
                    .AddCheck(
                        "failing-check",
                        () => HealthCheckResult.Unhealthy(
                            "Dependency unavailable"));
            });

        using var response = await testApplication.Client.GetAsync(
            "/health/ready");

        // ASP.NET Core returns 503 when the health report is unhealthy.
        Assert.Equal(
            HttpStatusCode.ServiceUnavailable,
            response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);

        Assert.Equal(
            "Unhealthy",
            document.RootElement
                .GetProperty("status")
                .GetString());

        var check = Assert.Single(
            document.RootElement
                .GetProperty("checks")
                .EnumerateArray());

        Assert.Equal(
            "Unhealthy",
            check.GetProperty("status").GetString());

        Assert.True(
            check.GetProperty("error").ValueKind ==
            JsonValueKind.Null);
    }

    private static async Task<TestApplication> CreateApplicationAsync(
        Action<IServiceCollection>? configureServices = null)
    {
        var builder = WebApplication.CreateBuilder();

        builder.WebHost.UseTestServer();

        builder.Services.AddHealthChecks();
        configureServices?.Invoke(builder.Services);

        var app = builder.Build();

        app.UseFinervoHealthChecks();

        await app.StartAsync();

        return new TestApplication(
            app,
            app.GetTestClient());
    }

    private sealed class TestApplication(
        WebApplication application,
        HttpClient client) : IAsyncDisposable
    {
        public HttpClient Client { get; } = client;

        public async ValueTask DisposeAsync()
        {
            await application.StopAsync();
            await application.DisposeAsync();
            Client.Dispose();
        }
    }
}