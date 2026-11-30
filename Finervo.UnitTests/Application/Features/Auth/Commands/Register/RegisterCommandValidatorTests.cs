using Finervo.Application.Features.Auth.Commands.Register;
using System;
using System.Collections.Generic;
using System.Text;


namespace Finervo.UnitTests.Application.Features.Auth.Commands.Register;

public sealed class RegisterCommandValidatorTests
{
    private readonly RegisterCommandValidator _validator = new();

    [Fact]
    public void Validate_ShouldPass_WhenCommandIsValid()
    {
        var command = new RegisterCommand(
            "John",
            "Doe",
            "john.doe@example.com",
            "Password1!",
            "Password1!");

        var result = _validator.Validate(command);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_ShouldFail_WhenPasswordConfirmationDoesNotMatch()
    {
        var command = new RegisterCommand(
            "John",
            "Doe",
            "john.doe@example.com",
            "Password1!",
            "DifferentPassword1!");

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(RegisterCommand.ConfirmPassword));
    }

    [Fact]
    public void Validate_ShouldFail_WhenPasswordIsWeak()
    {
        var command = new RegisterCommand(
            "John",
            "Doe",
            "john.doe@example.com",
            "password",
            "password");

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(RegisterCommand.Password));
    }

    [Fact]
    public void Validate_ShouldFail_WhenEmailIsInvalid()
    {
        var command = new RegisterCommand(
            "John",
            "Doe",
            "invalid-email",
            "Password1!",
            "Password1!");

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(RegisterCommand.Email));
    }
}
