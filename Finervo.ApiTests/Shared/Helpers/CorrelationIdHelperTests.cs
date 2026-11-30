using Finervo.API.Shared.Helpers;
using Finervo.Shared.Constants;
using Microsoft.AspNetCore.Http;

namespace Finervo.ApiTests.Shared.Helpers;

public sealed class CorrelationIdHelperTests
{
    [Fact]
    public void GetOrGenerate_ShouldReturnHeaderValue_WhenHeaderExists()
    {
        var context = new DefaultHttpContext();

        context.Request.Headers[CustomHeaders.CorrelationId] =
            "correlation-id-123";

        var result = CorrelationIdHelper.GetOrGenerate(context);

        Assert.Equal("correlation-id-123", result);
    }

    [Fact]
    public void GetOrGenerate_ShouldGenerateId_WhenHeaderIsMissing()
    {
        var context = new DefaultHttpContext();

        var result = CorrelationIdHelper.GetOrGenerate(context);

        Assert.False(string.IsNullOrWhiteSpace(result));
        Assert.True(Guid.TryParse(result, out _));
    }

    [Fact]
    public void GetOrGenerate_ShouldGenerateId_WhenHeaderIsEmpty()
    {
        var context = new DefaultHttpContext();

        context.Request.Headers[CustomHeaders.CorrelationId] =
            string.Empty;

        var result = CorrelationIdHelper.GetOrGenerate(context);

        Assert.False(string.IsNullOrWhiteSpace(result));
        Assert.True(Guid.TryParse(result, out _));
    }

    [Fact]
    public void GetOrGenerate_ShouldGenerateId_WhenHeaderIsWhitespace()
    {
        var context = new DefaultHttpContext();

        context.Request.Headers[CustomHeaders.CorrelationId] =
            "   ";

        var result = CorrelationIdHelper.GetOrGenerate(context);

        Assert.False(string.IsNullOrWhiteSpace(result));
        Assert.True(Guid.TryParse(result, out _));
    }

    [Fact]
    public void GetOrGenerate_ShouldReturnDifferentIds_WhenHeaderIsMissing()
    {
        var firstContext = new DefaultHttpContext();
        var secondContext = new DefaultHttpContext();

        var firstId = CorrelationIdHelper.GetOrGenerate(firstContext);
        var secondId = CorrelationIdHelper.GetOrGenerate(secondContext);

        Assert.NotEqual(firstId, secondId);
    }
}