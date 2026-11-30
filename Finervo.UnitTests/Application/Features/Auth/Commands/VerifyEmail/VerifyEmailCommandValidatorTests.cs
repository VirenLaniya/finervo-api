using Finervo.Application.Features.Auth.Commands.VerifyEmail;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.UnitTests.Application.Features.Auth.Commands.VerifyEmail;

public sealed class VerifyEmailCommandValidatorTests
{
    private readonly VerifyEmailCommandValidator _validator = new();

    [Fact]
    public void Validate_ShouldPass_WhenCommandIsValid()
    {
        var command = new VerifyEmailCommand(
            Guid.NewGuid(),
            "verification-token");

        var result = _validator.Validate(command);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_ShouldFail_WhenUserIdIsEmpty()
    {
        var command = new VerifyEmailCommand(
            Guid.Empty,
            "verification-token");

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(VerifyEmailCommand.UserId) &&
                error.ErrorMessage == "User id is required");
    }

    [Fact]
    public void Validate_ShouldFail_WhenTokenIsEmpty()
    {
        var command = new VerifyEmailCommand(
            Guid.NewGuid(),
            string.Empty);

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(VerifyEmailCommand.Token) &&
                error.ErrorMessage == "Verification token is required");
    }

    [Fact]
    public void Validate_ShouldFail_WhenUserIdAndTokenAreEmpty()
    {
        var command = new VerifyEmailCommand(
            Guid.Empty,
            string.Empty);

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Equal(2, result.Errors.Count);

        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(VerifyEmailCommand.UserId));

        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(VerifyEmailCommand.Token));
    }
}
