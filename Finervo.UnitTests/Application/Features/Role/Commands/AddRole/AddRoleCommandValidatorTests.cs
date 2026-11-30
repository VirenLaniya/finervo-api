using Finervo.Application.Features.Role.Commands.AddRole;

namespace Finervo.UnitTests.Application.Features.Role.Commands.AddRole;

public sealed class AddRoleCommandValidatorTests
{
    private readonly AddRoleCommandValidator _validator = new();

    [Fact]
    public void Validate_ShouldPass_WhenCommandIsValid()
    {
        var command = new AddRoleCommand(
            "Auditor",
            "Can view audit information");

        var result = _validator.Validate(command);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_ShouldFail_WhenNameIsEmpty()
    {
        var command = new AddRoleCommand(
            string.Empty,
            "Audit role");

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(AddRoleCommand.Name) &&
                error.ErrorMessage == "Role name is required");
    }

    [Fact]
    public void Validate_ShouldFail_WhenNameIsTooShort()
    {
        var command = new AddRoleCommand(
            "A",
            "Audit role");

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(AddRoleCommand.Name) &&
                error.ErrorMessage == "Role name must be atleast 2 characters");
    }

    [Fact]
    public void Validate_ShouldFail_WhenNameContainsSpecialCharacters()
    {
        var command = new AddRoleCommand(
            "Audit Role",
            "Audit role");

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(AddRoleCommand.Name) &&
                error.ErrorMessage ==
                    "Role name can only contain letters and digits. Spaces and special characters are not allowed.");
    }

    [Fact]
    public void Validate_ShouldFail_WhenDescriptionIsEmpty()
    {
        var command = new AddRoleCommand(
            "Auditor",
            string.Empty);

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(AddRoleCommand.Description) &&
                error.ErrorMessage == "Description is required");
    }

    [Fact]
    public void Validate_ShouldFail_WhenDescriptionExceeds250Characters()
    {
        var command = new AddRoleCommand(
            "Auditor",
            new string('a', 251));

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(AddRoleCommand.Description) &&
                error.ErrorMessage ==
                    "Description cannot exceed 250 characters");
    }
}