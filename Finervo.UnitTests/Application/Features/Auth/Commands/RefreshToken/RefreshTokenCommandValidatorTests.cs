using Finervo.Application.Features.Auth.Commands.RefreshToken;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.UnitTests.Application.Features.Auth.Commands.RefreshToken;

public sealed class RefreshTokenCommandValidatorTests
{
    private readonly RefreshTokenCommandValidator _validator = new();

    [Fact]
    public void Validate_ShouldFail_WhenUserIdIsEmpty()
    {
        var command = new RefreshTokenCommand(
            Guid.Empty,
            "refresh-token");

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(RefreshTokenCommand.UserId) &&
                error.ErrorMessage == "User Id is required");
    }

    [Fact]
    public void Validate_ShouldFail_WhenRefreshTokenIsEmpty()
    {
        var command = new RefreshTokenCommand(
            Guid.NewGuid(),
            string.Empty);

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(RefreshTokenCommand.RefreshToken) &&
                error.ErrorMessage == "Refresh Token is required");
    }

    [Fact]
    public void Validate_ShouldFail_WhenUserIdAndRefreshTokenAreEmpty()
    {
        var command = new RefreshTokenCommand(
            Guid.Empty,
            string.Empty);

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Equal(2, result.Errors.Count);

        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(RefreshTokenCommand.UserId));

        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(RefreshTokenCommand.RefreshToken));
    }

    [Fact]
    public void Validate_ShouldPass_WhenCommandIsValid()
    {
        var command = new RefreshTokenCommand(
            Guid.NewGuid(),
            "refresh-token");

        var result = _validator.Validate(command);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }
}
