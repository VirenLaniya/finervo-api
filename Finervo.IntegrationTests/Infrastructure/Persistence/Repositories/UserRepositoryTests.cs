using Finervo.Core.Entities;
using Finervo.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.IntegrationTests.Infrastructure.Persistence.Repositories;

public sealed class UserRepositoryTests : RepositoryTestBase
{
    private readonly UserRepository _repository;

    public UserRepositoryTests()
    {
        _repository = new UserRepository(Context);
    }

    [Fact]
    public async Task GetUserByEmailAsync_ShouldReturnMatchingUser()
    {
        var user = CreateUser();

        Context.Users.Add(user);
        await Context.SaveChangesAsync();

        var result = await _repository.GetUserByEmailAsync(user.Email);

        Assert.NotNull(result);
        Assert.Equal(user.Id, result.Id);
        Assert.Equal(user.Email, result.Email);
    }

    [Fact]
    public async Task GetUserByEmailAsync_ShouldReturnNullForUnknownEmail()
    {
        var result = await _repository.GetUserByEmailAsync("missing@example.com");

        Assert.Null(result);
    }

    [Fact]
    public async Task GetUserByEmailAsync_ShouldBeCaseSensitiveWithInMemoryProvider()
    {
        var user = CreateUser(email: "user@example.com");

        Context.Users.Add(user);
        await Context.SaveChangesAsync();

        var result = await _repository.GetUserByEmailAsync("USER@EXAMPLE.COM");

        Assert.Null(result);
    }

    [Fact]
    public async Task GetUserByEmailAsync_ShouldLoadUserRolesAndRole()
    {
        var user = CreateUser();
        var role = CreateRole("Admin", "Administrator role");
        var userRole = UserRole.Create(user.Id, role.Id, Guid.NewGuid());

        Context.Users.Add(user);
        Context.Roles.Add(role);
        Context.UserRoles.Add(userRole);
        await Context.SaveChangesAsync();

        Context.ChangeTracker.Clear();

        var result = await _repository.GetUserByEmailAsync(user.Email);

        Assert.NotNull(result);
        Assert.Single(result.UserRoles);
        Assert.Equal(role.Id, result.UserRoles[0].RoleId);
        Assert.NotNull(result.UserRoles[0].Role);
        Assert.Equal(role.Name, result.UserRoles[0].Role!.Name);
    }

    [Fact]
    public async Task GetUserByEmailAsync_ShouldRespectCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => _repository.GetUserByEmailAsync("user@example.com", cts.Token));
    }

    [Fact]
    public async Task GetUserByUserNameAsync_ShouldReturnMatchingUser()
    {
        var user = CreateUser(username: "jane.doe");

        Context.Users.Add(user);
        await Context.SaveChangesAsync();

        var result = await _repository.GetUserByUserNameAsync("jane.doe");

        Assert.NotNull(result);
        Assert.Equal(user.Id, result.Id);
    }

    [Fact]
    public async Task GetUserByUserNameAsync_ShouldReturnNullForUnknownUsername()
    {
        var result = await _repository.GetUserByUserNameAsync("missing-user");

        Assert.Null(result);
    }

    [Fact]
    public async Task GetUserByUserNameAsync_ShouldUseNoTracking()
    {
        var user = CreateUser();

        Context.Users.Add(user);
        await Context.SaveChangesAsync();

        Context.ChangeTracker.Clear();

        var result = await _repository.GetUserByUserNameAsync(user.UserName);

        Assert.NotNull(result);
        Assert.Equal(EntityState.Detached, Context.Entry(result).State);
    }

    [Fact]
    public async Task GetUserByUserNameAsync_ShouldRespectCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => _repository.GetUserByUserNameAsync("user", cts.Token));
    }

    [Fact]
    public async Task ExistsByUsernameAsync_ShouldReturnTrueForExistingUsername()
    {
        var user = CreateUser(username: "existing-user");

        Context.Users.Add(user);
        await Context.SaveChangesAsync();

        var result = await _repository.ExistsByUsernameAsync("existing-user");

        Assert.True(result);
    }

    [Fact]
    public async Task ExistsByUsernameAsync_ShouldReturnFalseForMissingUsername()
    {
        var result = await _repository.ExistsByUsernameAsync("missing-user");

        Assert.False(result);
    }

    [Fact]
    public async Task ExistsByUsernameAsync_ShouldReturnFalseForExcludedUser()
    {
        var user = CreateUser(username: "existing-user");

        Context.Users.Add(user);
        await Context.SaveChangesAsync();

        var result = await _repository.ExistsByUsernameAsync(
            "existing-user",
            excludedUserId: user.Id);

        Assert.False(result);
    }

    [Fact]
    public async Task ExistsByUsernameAsync_ShouldReturnTrueWhenAnotherUserHasTheUsername()
    {
        var firstUser = CreateUser(
            email: "first@example.com",
            username: "same-user");

        var secondUser = CreateUser(
            email: "second@example.com",
            username: "same-user");

        Context.Users.AddRange(firstUser, secondUser);
        await Context.SaveChangesAsync();

        var result = await _repository.ExistsByUsernameAsync(
            "same-user",
            excludedUserId: firstUser.Id);

        Assert.True(result);
    }

    [Fact]
    public async Task ExistsByUsernameAsync_ShouldRespectCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => _repository.ExistsByUsernameAsync("user", null, cts.Token));
    }

    [Fact]
    public async Task ExistsByEmailAsync_ShouldReturnTrueForExistingEmail()
    {
        var user = CreateUser(email: "existing@example.com");

        Context.Users.Add(user);
        await Context.SaveChangesAsync();

        var result = await _repository.ExistsByEmailAsync("existing@example.com");

        Assert.True(result);
    }

    [Fact]
    public async Task ExistsByEmailAsync_ShouldReturnFalseForMissingEmail()
    {
        var result = await _repository.ExistsByEmailAsync("missing@example.com");

        Assert.False(result);
    }

    [Fact]
    public async Task ExistsByEmailAsync_ShouldReturnFalseForExcludedUser()
    {
        var user = CreateUser(email: "existing@example.com");

        Context.Users.Add(user);
        await Context.SaveChangesAsync();

        var result = await _repository.ExistsByEmailAsync(
            "existing@example.com",
            excludedUserId: user.Id);

        Assert.False(result);
    }

    [Fact]
    public async Task ExistsByEmailAsync_ShouldReturnTrueWhenAnotherUserHasTheEmail()
    {
        var firstUser = CreateUser(
            email: "same@example.com",
            username: "first-user");

        var secondUser = CreateUser(
            email: "same@example.com",
            username: "second-user");

        Context.Users.AddRange(firstUser, secondUser);
        await Context.SaveChangesAsync();

        var result = await _repository.ExistsByEmailAsync(
            "same@example.com",
            excludedUserId: firstUser.Id);

        Assert.True(result);
    }

    [Fact]
    public async Task ExistsByEmailAsync_ShouldRespectCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => _repository.ExistsByEmailAsync("user@example.com", null, cts.Token));
    }

    [Fact]
    public async Task GetByIdWithRolesAsync_ShouldReturnUserWithRoles()
    {
        var user = CreateUser();
        var role = CreateRole();
        var userRole = UserRole.Create(user.Id, role.Id, Guid.NewGuid());

        Context.Users.Add(user);
        Context.Roles.Add(role);
        Context.UserRoles.Add(userRole);
        await Context.SaveChangesAsync();

        Context.ChangeTracker.Clear();

        var result = await _repository.GetByIdWithRolesAsync(user.Id);

        Assert.NotNull(result);
        Assert.Equal(user.Id, result.Id);
        Assert.Single(result.UserRoles);
        Assert.Equal(role.Id, result.UserRoles[0].RoleId);
        Assert.NotNull(result.UserRoles[0].Role);
    }

    [Fact]
    public async Task GetByIdWithRolesAsync_ShouldReturnUserWithEmptyRoles()
    {
        var user = CreateUser();

        Context.Users.Add(user);
        await Context.SaveChangesAsync();

        Context.ChangeTracker.Clear();

        var result = await _repository.GetByIdWithRolesAsync(user.Id);

        Assert.NotNull(result);
        Assert.Empty(result.UserRoles);
    }

    [Fact]
    public async Task GetByIdWithRolesAsync_ShouldReturnNullForUnknownUser()
    {
        var result = await _repository.GetByIdWithRolesAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByIdWithRolesAsync_ShouldRespectCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => _repository.GetByIdWithRolesAsync(Guid.NewGuid(), cts.Token));
    }
}
