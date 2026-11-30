using Finervo.Application.Features.Auth.Commands.ResendVerification;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.UnitTests.Application.Features.Auth.Commands.ResendVerification;

public sealed class ResendVerificationCommandValidatorTests
{
    private readonly ResendVerificationCommandValidator _validator = new();

    [Fact]
    public void Validate_ShouldPass_WhenEmailIsValid()
    {
        var command = new ResendVerificationCommand(
            "user@example.com");

        var result = _validator.Validate(command);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_ShouldFail_WhenEmailIsEmpty()
    {
        var command = new ResendVerificationCommand(string.Empty);

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(ResendVerificationCommand.Email) &&
                error.ErrorMessage == "Email is required");
    }

    [Fact]
    public void Validate_ShouldFail_WhenEmailFormatIsInvalid()
    {
        var command = new ResendVerificationCommand(
            "invalid-email");

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(ResendVerificationCommand.Email) &&
                error.ErrorMessage == "Invalid email format");
    }
}
