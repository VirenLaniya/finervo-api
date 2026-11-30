using Finervo.Infrastructure.Persistence.Repositories;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.IntegrationTests.Infrastructure.Persistence.Repositories;

public sealed class RoleRepositoryTests : RepositoryTestBase
{
    private readonly RoleRepository _repository;

    public RoleRepositoryTests()
    {
        _repository = new RoleRepository(Context);
    }

    [Fact]
    public async Task GetByNameAsync_ShouldReturnMatchingRole()
    {
        var role = CreateRole("Administrator", "Administrator role");

        Context.Roles.Add(role);
        await Context.SaveChangesAsync();

        var result = await _repository.GetByNameAsync("Administrator");

        Assert.NotNull(result);
        Assert.Equal(role.Id, result.Id);
        Assert.Equal("Administrator", result.Name);
    }

    [Fact]
    public async Task GetByNameAsync_ShouldReturnNullForUnknownName()
    {
        var result = await _repository.GetByNameAsync("Missing");

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByNameAsync_ShouldBeCaseSensitiveWithInMemoryProvider()
    {
        var role = CreateRole("Administrator", "Administrator role");

        Context.Roles.Add(role);
        await Context.SaveChangesAsync();

        var result = await _repository.GetByNameAsync("administrator");

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByNameAsync_ShouldRespectCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => _repository.GetByNameAsync("Admin", cts.Token));
    }

    [Fact]
    public async Task ExistsByNameAsync_ShouldReturnTrueForExistingRole()
    {
        var role = CreateRole("Administrator", "Administrator role");

        Context.Roles.Add(role);
        await Context.SaveChangesAsync();

        var result = await _repository.ExistsByNameAsync("Administrator");

        Assert.True(result);
    }

    [Fact]
    public async Task ExistsByNameAsync_ShouldReturnFalseForUnknownRole()
    {
        var result = await _repository.ExistsByNameAsync("Missing");

        Assert.False(result);
    }

    [Fact]
    public async Task ExistsByNameAsync_ShouldReturnFalseForExcludedRole()
    {
        var role = CreateRole("Administrator", "Administrator role");

        Context.Roles.Add(role);
        await Context.SaveChangesAsync();

        var result = await _repository.ExistsByNameAsync(
            "Administrator",
            excludedRoleId: role.Id);

        Assert.False(result);
    }

    [Fact]
    public async Task ExistsByNameAsync_ShouldReturnTrueWhenAnotherRoleHasTheName()
    {
        var firstRole = CreateRole("Administrator", "First role");
        var secondRole = CreateRole("Administrator", "Second role");

        Context.Roles.AddRange(firstRole, secondRole);
        await Context.SaveChangesAsync();

        var result = await _repository.ExistsByNameAsync(
            "Administrator",
            excludedRoleId: firstRole.Id);

        Assert.True(result);
    }

    [Fact]
    public async Task ExistsByNameAsync_ShouldRespectCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => _repository.ExistsByNameAsync("Admin", null, cts.Token));
    }

    [Fact]
    public async Task InheritedGetAllAsync_ShouldReturnAllRoles()
    {
        var userRole = CreateRole("User", "User role");
        var adminRole = CreateRole("Admin", "Administrator role");

        Context.Roles.AddRange(userRole, adminRole);
        await Context.SaveChangesAsync();

        var result = await _repository.GetAllAsync(CancellationToken.None);

        Assert.Equal(2, result.Count());
    }

    [Fact]
    public async Task InheritedGetByIdAsync_ShouldReturnRole()
    {
        var role = CreateRole();

        Context.Roles.Add(role);
        await Context.SaveChangesAsync();

        var result = await _repository.GetByIdAsync(role.Id);

        Assert.NotNull(result);
        Assert.Equal(role.Id, result.Id);
    }

    [Fact]
    public async Task InheritedAddUpdateAndDelete_ShouldPersistChanges()
    {
        var role = CreateRole();

        _repository.Add(role);
        await Context.SaveChangesAsync();

        role.Description = "Updated role";
        _repository.Update(role);
        await Context.SaveChangesAsync();

        var updated = await _repository.GetByIdAsync(role.Id);

        Assert.NotNull(updated);
        Assert.Equal("Updated role", updated.Description);

        _repository.Delete(role);
        await Context.SaveChangesAsync();

        var deleted = await _repository.GetByIdAsync(role.Id);

        Assert.Null(deleted);
    }
}
