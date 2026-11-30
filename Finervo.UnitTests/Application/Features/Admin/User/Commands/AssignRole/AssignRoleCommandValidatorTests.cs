using Finervo.Application.Features.Admin.User.Commands.AssignRole;

namespace Finervo.UnitTests.Application.Features.Admin.User.Commands.AssignRole;

public sealed class AssignRoleCommandValidatorTests
{
    private readonly AssignRoleCommandValidator _validator = new();

    [Fact]
    public void Validate_ShouldPass_WhenCommandIsValid()
    {
        var command = new AssignRoleCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid());

        var result = _validator.Validate(command);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_ShouldFail_WhenUserIdIsEmpty()
    {
        var command = new AssignRoleCommand(
            Guid.Empty,
            Guid.NewGuid(),
            Guid.NewGuid());

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(AssignRoleCommand.UserId) &&
                error.ErrorMessage == "User id is required");
    }

    [Fact]
    public void Validate_ShouldFail_WhenRoleIdIsEmpty()
    {
        var command = new AssignRoleCommand(
            Guid.NewGuid(),
            Guid.Empty,
            Guid.NewGuid());

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(AssignRoleCommand.RoleId) &&
                error.ErrorMessage == "Role id is required");
    }

    [Fact]
    public void Validate_ShouldFail_WhenAssignedByIsEmpty()
    {
        var command = new AssignRoleCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.Empty);

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(AssignRoleCommand.AssignedBy) &&
                error.ErrorMessage == "Assigned by is required");
    }

    [Fact]
    public void Validate_ShouldFail_WhenUserAssignsRoleToThemself()
    {
        var userId = Guid.NewGuid();

        var command = new AssignRoleCommand(
            userId,
            Guid.NewGuid(),
            userId);

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(AssignRoleCommand.AssignedBy) &&
                error.ErrorMessage ==
                    "You cannot assign a role to yourself");
    }

    [Fact]
    public void Validate_ShouldPass_WhenAssignedByDiffersFromUserId()
    {
        var command = new AssignRoleCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid());

        var result = _validator.Validate(command);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_ShouldReturnAllErrors_WhenAllFieldsAreEmpty()
    {
        var command = new AssignRoleCommand(
            Guid.Empty,
            Guid.Empty,
            Guid.Empty);

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Equal(4, result.Errors.Count);

        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(AssignRoleCommand.UserId) &&
                error.ErrorMessage == "User id is required");

        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(AssignRoleCommand.RoleId) &&
                error.ErrorMessage == "Role id is required");

        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(AssignRoleCommand.AssignedBy) &&
                error.ErrorMessage == "Assigned by is required");

        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(AssignRoleCommand.AssignedBy) &&
                error.ErrorMessage ==
                    "You cannot assign a role to yourself");
    }
}