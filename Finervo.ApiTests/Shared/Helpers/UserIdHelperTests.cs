using System.Security.Claims;
using Finervo.API.Shared.Helpers;
using Microsoft.AspNetCore.Http;

namespace Finervo.ApiTests.Shared.Helpers;

public sealed class UserIdHelperTests
{
    [Fact]
    public void GetOrDefault_ShouldReturnUserId_WhenNameIdentifierClaimExists()
    {
        var userId = Guid.NewGuid().ToString();
        var context = CreateContext(
            new Claim(
                ClaimTypes.NameIdentifier,
                userId));

        var result = UserIdHelper.GetOrDefault(context);

        Assert.Equal(userId, result);
    }

    [Fact]
    public void GetOrDefault_ShouldReturnAnonymous_WhenClaimIsMissing()
    {
        var context = CreateContext(
            new Claim(
                ClaimTypes.Email,
                "user@example.com"));

        var result = UserIdHelper.GetOrDefault(context);

        Assert.Equal("anonymous", result);
    }

    [Fact]
    public void GetOrDefault_ShouldReturnAnonymous_WhenUserIsUnauthenticated()
    {
        var context = new DefaultHttpContext();

        var result = UserIdHelper.GetOrDefault(context);

        Assert.Equal("anonymous", result);
    }

    [Fact]
    public void GetOrDefault_ShouldReturnFirstNameIdentifier_WhenMultipleExist()
    {
        var firstUserId = Guid.NewGuid().ToString();
        var secondUserId = Guid.NewGuid().ToString();

        var context = CreateContext(
            new Claim(ClaimTypes.NameIdentifier, firstUserId),
            new Claim(ClaimTypes.NameIdentifier, secondUserId));

        var result = UserIdHelper.GetOrDefault(context);

        Assert.Equal(firstUserId, result);
    }

    private static DefaultHttpContext CreateContext(
        params Claim[] claims)
    {
        var context = new DefaultHttpContext();

        context.User = new ClaimsPrincipal(
            new ClaimsIdentity(
                claims,
                authenticationType: "Test"));

        return context;
    }
}