using Finervo.Application.Features.Admin.User.Commands.AddUser;

namespace Finervo.UnitTests.Application.Features.Admin.User.Commands.AddUser;

public sealed class AddUserCommandValidatorTests
{
    private readonly AddUserCommandValidator _validator = new();

    private static AddUserCommand CreateCommand(
        string firstName = "John",
        string lastName = "Doe",
        string userName = "john.doe",
        string email = "john.doe@example.com",
        string password = "Password1!",
        string confirmPassword = "Password1!",
        Guid? roleId = null,
        Guid? assignedBy = null)
    {
        return new AddUserCommand(
            firstName,
            lastName,
            userName,
            email,
            password,
            confirmPassword,
            roleId ?? Guid.NewGuid(),
            assignedBy ?? Guid.NewGuid());
    }

    [Fact]
    public void Validate_ShouldPass_WhenCommandIsValid()
    {
        var result = _validator.Validate(CreateCommand());

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Theory]
    [InlineData("")]
    [InlineData("J")]
    [InlineData("John123")]
    [InlineData("John@")]
    public void Validate_ShouldFail_WhenFirstNameIsInvalid(string firstName)
    {
        var result = _validator.Validate(
            CreateCommand(firstName: firstName));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(AddUserCommand.FirstName));
    }

    [Theory]
    [InlineData("")]
    [InlineData("D")]
    [InlineData("Doe123")]
    [InlineData("Doe@")]
    public void Validate_ShouldFail_WhenLastNameIsInvalid(string lastName)
    {
        var result = _validator.Validate(
            CreateCommand(lastName: lastName));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(AddUserCommand.LastName));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("john-doe")]
    [InlineData("john doe")]
    public void Validate_ShouldFail_WhenUserNameIsInvalid(string userName)
    {
        var result = _validator.Validate(
            CreateCommand(userName: userName));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(AddUserCommand.UserName));
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid-email")]
    [InlineData("user@")]
    public void Validate_ShouldFail_WhenEmailIsInvalid(string email)
    {
        var result = _validator.Validate(
            CreateCommand(email: email));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(AddUserCommand.Email));
    }

    [Fact]
    public void Validate_ShouldFail_WhenPasswordIsEmpty()
    {
        var result = _validator.Validate(
            CreateCommand(
                password: string.Empty,
                confirmPassword: string.Empty));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(AddUserCommand.Password));
    }

    [Theory]
    [InlineData("password1!")]
    [InlineData("PASSWORD1!")]
    [InlineData("Password!")]
    [InlineData("Password1")]
    public void Validate_ShouldFail_WhenPasswordMissesRequiredCharacter(
        string password)
    {
        var result = _validator.Validate(
            CreateCommand(
                password: password,
                confirmPassword: password));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(AddUserCommand.Password));
    }

    [Fact]
    public void Validate_ShouldFail_WhenConfirmPasswordIsEmpty()
    {
        var result = _validator.Validate(
            CreateCommand(confirmPassword: string.Empty));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName ==
                nameof(AddUserCommand.ConfirmPassword));
    }

    [Fact]
    public void Validate_ShouldFail_WhenPasswordsDoNotMatch()
    {
        var result = _validator.Validate(
            CreateCommand(confirmPassword: "Different1!"));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName ==
                nameof(AddUserCommand.ConfirmPassword) &&
                error.ErrorMessage == "Passwords do not match");
    }

    [Fact]
    public void Validate_ShouldFail_WhenRoleIdIsEmpty()
    {
        var result = _validator.Validate(
            CreateCommand(roleId: Guid.Empty));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(AddUserCommand.RoleId) &&
                error.ErrorMessage == "Role id is required");
    }

    [Fact]
    public void Validate_ShouldFail_WhenAssignedByIsEmpty()
    {
        var result = _validator.Validate(
            CreateCommand(assignedBy: Guid.Empty));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(AddUserCommand.AssignedBy) &&
                error.ErrorMessage == "Assigned by is required");
    }

    [Fact]
    public void Validate_ShouldFail_WhenAllRequiredFieldsAreEmpty()
    {
        var result = _validator.Validate(
            new AddUserCommand(
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                Guid.Empty,
                Guid.Empty));

        Assert.False(result.IsValid);

        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(AddUserCommand.FirstName));

        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(AddUserCommand.LastName));

        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(AddUserCommand.UserName));

        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(AddUserCommand.Email));

        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(AddUserCommand.Password));

        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(AddUserCommand.ConfirmPassword));

        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(AddUserCommand.RoleId));

        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(AddUserCommand.AssignedBy));
    }
}