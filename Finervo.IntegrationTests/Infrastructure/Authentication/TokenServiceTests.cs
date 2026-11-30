using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Finervo.Core.Entities;
using Finervo.Infrastructure.Authentication;
using Microsoft.Extensions.Options;

namespace Finervo.IntegrationTests.Infrastructure.Authentication;

public sealed class TokenServiceTests
{
    [Fact]
    public void GenerateAccessToken_ShouldCreateReadableJwt()
    {
        var options = CreateJwtOptions();
        var service = CreateTokenService(options);
        var user = CreateVerifiedUser();

        var tokenString = service.GenerateAccessToken(
            user,
            ["User", "Admin"]);

        var token = new JwtSecurityTokenHandler()
            .ReadJwtToken(tokenString);

        Assert.NotNull(token);
        Assert.NotEmpty(tokenString);
    }

    [Fact]
    public void GenerateAccessToken_ShouldSetIssuerAndAudience()
    {
        var options = CreateJwtOptions();
        var service = CreateTokenService(options);
        var user = CreateVerifiedUser();

        var tokenString = service.GenerateAccessToken(
            user,
            ["User"]);

        var token = new JwtSecurityTokenHandler()
            .ReadJwtToken(tokenString);

        Assert.Equal(options.Issuer, token.Issuer);
        Assert.Contains(options.Audience, token.Audiences);
    }

    [Fact]
    public void GenerateAccessToken_ShouldIncludeUserClaims()
    {
        var options = CreateJwtOptions();
        var service = CreateTokenService(options);
        var user = CreateVerifiedUser();

        var tokenString = service.GenerateAccessToken(
            user,
            ["User"]);

        var token = new JwtSecurityTokenHandler()
            .ReadJwtToken(tokenString);

        Assert.Contains(
            token.Claims,
            claim => claim.Type == JwtRegisteredClaimNames.Sub
                      && claim.Value == user.Id.ToString());

        Assert.Contains(
            token.Claims,
            claim => claim.Type == JwtRegisteredClaimNames.Email
                      && claim.Value == user.Email);

        Assert.Contains(
            token.Claims,
            claim => claim.Type == ClaimTypes.NameIdentifier
                      && claim.Value == user.Id.ToString());

        Assert.Contains(
            token.Claims,
            claim => claim.Type == ClaimTypes.Name
                      && claim.Value == user.UserName);
    }

    [Fact]
    public void GenerateAccessToken_ShouldIncludeRoleClaims()
    {
        var options = CreateJwtOptions();
        var service = CreateTokenService(options);
        var user = CreateVerifiedUser();

        var tokenString = service.GenerateAccessToken(
            user,
            ["User", "Admin"]);

        var token = new JwtSecurityTokenHandler()
            .ReadJwtToken(tokenString);

        var roleClaims = token.Claims
            .Where(claim => claim.Type == ClaimTypes.Role)
            .Select(claim => claim.Value)
            .ToArray();

        Assert.Contains("User", roleClaims);
        Assert.Contains("Admin", roleClaims);
    }

    [Fact]
    public void GenerateAccessToken_ShouldSetConfiguredExpiration()
    {
        var options = CreateJwtOptions();
        var service = CreateTokenService(options);
        var user = CreateVerifiedUser();

        var beforeGeneration = DateTime.UtcNow;

        var tokenString = service.GenerateAccessToken(
            user,
            ["User"]);

        var afterGeneration = DateTime.UtcNow;

        var token = new JwtSecurityTokenHandler()
            .ReadJwtToken(tokenString);

        var expectedLowerBound =
            beforeGeneration.AddMinutes(options.ExpiryMinutes).AddSeconds(-2);

        var expectedUpperBound =
            afterGeneration.AddMinutes(options.ExpiryMinutes).AddSeconds(2);

        Assert.InRange(
            token.ValidTo,
            expectedLowerBound,
            expectedUpperBound);
    }

    [Fact]
    public void GenerateAccessToken_ShouldIncludeUniqueJwtId()
    {
        var options = CreateJwtOptions();
        var service = CreateTokenService(options);
        var user = CreateVerifiedUser();

        var tokenString = service.GenerateAccessToken(
            user,
            ["User"]);

        var token = new JwtSecurityTokenHandler()
            .ReadJwtToken(tokenString);

        var jwtId = token.Claims
            .Single(claim => claim.Type == JwtRegisteredClaimNames.Jti)
            .Value;

        Assert.False(string.IsNullOrWhiteSpace(jwtId));
        Assert.True(Guid.TryParse(jwtId, out _));
    }

    [Fact]
    public void GenerateRefreshToken_ShouldReturnNonEmptyToken()
    {
        var service = CreateTokenService();

        var refreshToken = service.GenerateRefreshToken();

        Assert.False(string.IsNullOrWhiteSpace(refreshToken));
    }

    [Fact]
    public void GenerateRefreshToken_ShouldReturnValidBase64Token()
    {
        var service = CreateTokenService();

        var refreshToken = service.GenerateRefreshToken();

        var decodedBytes = Convert.FromBase64String(refreshToken);

        Assert.Equal(64, decodedBytes.Length);
    }

    [Fact]
    public void GenerateRefreshToken_ShouldGenerateDifferentTokens()
    {
        var service = CreateTokenService();

        var firstToken = service.GenerateRefreshToken();
        var secondToken = service.GenerateRefreshToken();

        Assert.NotEqual(firstToken, secondToken);
    }

    private static TokenService CreateTokenService(
        JwtOptions? options = null)
    {
        return new TokenService(
            Options.Create(options ?? CreateJwtOptions()));
    }

    private static JwtOptions CreateJwtOptions()
    {
        return new JwtOptions
        {
            Issuer = "Finervo.Tests",
            Audience = "Finervo.Tests.Api",
            SecretKey =
                "test-secret-key-with-at-least-32-characters-long",
            ExpiryMinutes = 60,
            RefreshTokenExpiryDays = 7
        };
    }

    private static User CreateVerifiedUser()
    {
        var result = User.Create(
            firstName: "Jane",
            lastName: "Doe",
            email: "jane@example.com",
            userName: "janedoe",
            passwordHash: "hashed-password",
            emailVerificationRequired: false);

        return Assert.IsType<User>(result.Data);
    }
}