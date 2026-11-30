using Finervo.Application.Features.Role.Commands.UpdateRole;

namespace Finervo.UnitTests.Application.Features.Role.Commands.UpdateRole;

public sealed class UpdateRoleCommandValidatorTests
{
    private readonly UpdateRoleCommandValidator _validator = new();

    [Fact]
    public void Validate_ShouldPass_WhenCommandIsValidAndRoleIsActive()
    {
        var command = new UpdateRoleCommand(
            Guid.NewGuid(),
            "Updated role description",
            IsActive: true);

        var result = _validator.Validate(command);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_ShouldPass_WhenCommandIsValidAndRoleIsInactive()
    {
        var command = new UpdateRoleCommand(
            Guid.NewGuid(),
            "Updated role description",
            IsActive: false);

        var result = _validator.Validate(command);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_ShouldFail_WhenRoleIdIsEmpty()
    {
        var command = new UpdateRoleCommand(
            Guid.Empty,
            "Updated role description",
            true);

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(UpdateRoleCommand.Id) &&
                error.ErrorMessage == "Role Id is required");
    }

    [Fact]
    public void Validate_ShouldFail_WhenDescriptionIsEmpty()
    {
        var command = new UpdateRoleCommand(
            Guid.NewGuid(),
            string.Empty,
            true);

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(UpdateRoleCommand.Description) &&
                error.ErrorMessage == "Description is required");
    }

    [Fact]
    public void Validate_ShouldFail_WhenDescriptionExceeds250Characters()
    {
        var command = new UpdateRoleCommand(
            Guid.NewGuid(),
            new string('a', 251),
            true);

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(UpdateRoleCommand.Description) &&
                error.ErrorMessage ==
                    "Description cannot exceed 250 characters");
    }

    [Fact]
    public void Validate_ShouldPass_WhenDescriptionHasExactly250Characters()
    {
        var command = new UpdateRoleCommand(
            Guid.NewGuid(),
            new string('a', 250),
            true);

        var result = _validator.Validate(command);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_ShouldFail_WhenRoleIdAndDescriptionAreEmpty()
    {
        var command = new UpdateRoleCommand(
            Guid.Empty,
            string.Empty,
            true);

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Equal(2, result.Errors.Count);

        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(UpdateRoleCommand.Id));

        Assert.Contains(
            result.Errors,
            error =>
                error.PropertyName == nameof(UpdateRoleCommand.Description));
    }
}