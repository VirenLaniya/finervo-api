using Finervo.Application.Features.Auth.Commands.Login;
using FluentValidation.TestHelper;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.UnitTests.Application.Features.Auth.Commands.Login;

public sealed class LoginCommandValidatorTests
{
    private readonly LoginCommandValidator _validator = new();

    [Fact]
    public void ShouldFail_WhenEmailIsEmpty()
    {
        var command = new LoginCommand("", "Password1!");

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void ShouldFail_WhenEmailIsInvalid()
    {
        var command = new LoginCommand("invalid-email", "Password1!");

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void ShouldFail_WhenPasswordIsEmpty()
    {
        var command = new LoginCommand("user@example.com", "");

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void ShouldPass_WhenEmailAndPasswordAreValid()
    {
        var command = new LoginCommand(
            "user@example.com",
            "Password1!");

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }
}
