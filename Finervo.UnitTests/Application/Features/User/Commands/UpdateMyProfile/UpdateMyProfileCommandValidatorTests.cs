using Finervo.Application.Features.User.Commands.UpdateMyProfile;

namespace Finervo.UnitTests.Application.Features.User.Commands.UpdateMyProfile;

public sealed class UpdateMyProfileCommandValidatorTests
{
    private readonly UpdateMyProfileCommandValidator _validator = new();

    private static UpdateMyProfileCommand CreateCommand(
        Guid? id = null,
        string firstName = "John",
        string lastName = "Smith",
        string userName = "john.smith",
        string email = "john.smith@example.com")
    {
        return new UpdateMyProfileCommand(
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
                error.PropertyName ==
                    nameof(UpdateMyProfileCommand.Id) &&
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
                    nameof(UpdateMyProfileCommand.FirstName));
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
                    nameof(UpdateMyProfileCommand.FirstName) &&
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
                    nameof(UpdateMyProfileCommand.LastName));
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
                    nameof(UpdateMyProfileCommand.LastName) &&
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
                    nameof(UpdateMyProfileCommand.UserName));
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
                    nameof(UpdateMyProfileCommand.UserName) &&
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
                    nameof(UpdateMyProfileCommand.Email));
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
                error.PropertyName ==
                    nameof(UpdateMyProfileCommand.Email) &&
                error.ErrorMessage ==
                    "Email address cannot exceed 256 characters");
    }

    [Fact]
    public void Validate_ShouldReturnAllErrors_WhenAllFieldsAreInvalid()
    {
        var result = _validator.Validate(
            new UpdateMyProfileCommand(
                Guid.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty));

        Assert.False(result.IsValid);

        Assert.Contains(
            result.Errors,
            error => error.PropertyName ==
                nameof(UpdateMyProfileCommand.Id));

        Assert.Contains(
            result.Errors,
            error => error.PropertyName ==
                nameof(UpdateMyProfileCommand.FirstName));

        Assert.Contains(
            result.Errors,
            error => error.PropertyName ==
                nameof(UpdateMyProfileCommand.LastName));

        Assert.Contains(
            result.Errors,
            error => error.PropertyName ==
                nameof(UpdateMyProfileCommand.UserName));

        Assert.Contains(
            result.Errors,
            error => error.PropertyName ==
                nameof(UpdateMyProfileCommand.Email));
    }
}