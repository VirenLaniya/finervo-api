using Finervo.Application.Features.Admin.User.Commands.UpdateUser;

namespace Finervo.UnitTests.Application.Features.Admin.User.Commands.UpdateUser;

public sealed class UpdateUserCommandValidatorTests
{
    private readonly UpdateUserCommandValidator _validator = new();

    private static UpdateUserCommand CreateCommand(
        Guid? id = null,
        string firstName = "John",
        string lastName = "Smith",
        string userName = "john.smith",
        string email = "john.smith@example.com")
    {
        return new UpdateUserCommand(
            id ?? Guid.NewGuid(),
            firstName,
            lastName,
            userName,
            email);
    }

    [Fact]
    public void Validate_ShouldPass_WhenCommandIsValid()
    {
        var result = _validator.Validate(CreateCommand());

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_ShouldFail_WhenUserIdIsEmpty()
    {
        var result = _validator.Validate(
            CreateCommand(id: Guid.Empty));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(UpdateUserCommand.Id) &&
                error.ErrorMessage == "User Id is required");
    }

    [Theory]
    [InlineData("")]
    [InlineData("J")]
    [InlineData("John123")]
    [InlineData("John@")]
    public void Validate_ShouldFail_WhenFirstNameIsInvalid(
        string firstName)
    {
        var result = _validator.Validate(
            CreateCommand(firstName: firstName));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName ==
                nameof(UpdateUserCommand.FirstName));
    }

    [Fact]
    public void Validate_ShouldFail_WhenFirstNameExceeds20Characters()
    {
        var result = _validator.Validate(
            CreateCommand(firstName: new string('a', 21)));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName ==
                    nameof(UpdateUserCommand.FirstName) &&
                error.ErrorMessage ==
                    "First Name cannot exceed 20 characters");
    }

    [Theory]
    [InlineData("")]
    [InlineData("S")]
    [InlineData("Smith123")]
    [InlineData("Smith@")]
    public void Validate_ShouldFail_WhenLastNameIsInvalid(
        string lastName)
    {
        var result = _validator.Validate(
            CreateCommand(lastName: lastName));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName ==
                nameof(UpdateUserCommand.LastName));
    }

    [Fact]
    public void Validate_ShouldFail_WhenLastNameExceeds20Characters()
    {
        var result = _validator.Validate(
            CreateCommand(lastName: new string('a', 21)));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName ==
                    nameof(UpdateUserCommand.LastName) &&
                error.ErrorMessage ==
                    "Last Name cannot exceed 20 characters");
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("john-doe")]
    [InlineData("john doe")]
    [InlineData("john@doe")]
    public void Validate_ShouldFail_WhenUserNameIsInvalid(
        string userName)
    {
        var result = _validator.Validate(
            CreateCommand(userName: userName));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName ==
                nameof(UpdateUserCommand.UserName));
    }

    [Fact]
    public void Validate_ShouldFail_WhenUserNameExceeds40Characters()
    {
        var result = _validator.Validate(
            CreateCommand(userName: new string('a', 41)));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName ==
                    nameof(UpdateUserCommand.UserName) &&
                error.ErrorMessage ==
                    "Username cannot exceed 40 characters");
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid-email")]
    [InlineData("user@")]
    public void Validate_ShouldFail_WhenEmailIsInvalid(
        string email)
    {
        var result = _validator.Validate(
            CreateCommand(email: email));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName ==
                nameof(UpdateUserCommand.Email));
    }

    [Fact]
    public void Validate_ShouldFail_WhenEmailExceeds256Characters()
    {
        var email = $"{new string('a', 251)}@x.com";

        Assert.True(email.Length > 256);

        var result = _validator.Validate(
            CreateCommand(email: email));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(UpdateUserCommand.Email) &&
                error.ErrorMessage ==
                    "Email address cannot exceed 256 characters");
    }

    [Fact]
    public void Validate_ShouldReturnAllErrors_WhenAllFieldsAreInvalid()
    {
        var result = _validator.Validate(
            new UpdateUserCommand(
                Guid.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty));

        Assert.False(result.IsValid);

        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(UpdateUserCommand.Id));

        Assert.Contains(
            result.Errors,
            error => error.PropertyName ==
                nameof(UpdateUserCommand.FirstName));

        Assert.Contains(
            result.Errors,
            error => error.PropertyName ==
                nameof(UpdateUserCommand.LastName));

        Assert.Contains(
            result.Errors,
            error => error.PropertyName ==
                nameof(UpdateUserCommand.UserName));

        Assert.Contains(
            result.Errors,
            error => error.PropertyName ==
                nameof(UpdateUserCommand.Email));
    }
}