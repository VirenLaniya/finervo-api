using Finervo.Core.Entities;
using Finervo.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.IntegrationTests.Infrastructure.Persistence.Repositories;

public sealed class GenericRepositoryTests : RepositoryTestBase
{
    private readonly GenericRepository<Role> _repository;

    public GenericRepositoryTests()
    {
        _repository = new GenericRepository<Role>(Context);
    }

    [Fact]
    public void Add_ShouldTrackEntityAsAdded()
    {
        var role = CreateRole();

        _repository.Add(role);

        Assert.Equal(EntityState.Added, Context.Entry(role).State);
    }

    [Fact]
    public async Task Add_ShouldPersistEntityAfterSaveChanges()
    {
        var role = CreateRole();

        _repository.Add(role);
        await Context.SaveChangesAsync();

        var result = await Context.Roles.FindAsync(role.Id);

        Assert.NotNull(result);
        Assert.Equal(role.Id, result.Id);
    }

    [Fact]
    public async Task Add_ShouldNotPersistEntityBeforeSaveChanges()
    {
        var role = CreateRole();

        _repository.Add(role);

        Context.ChangeTracker.Clear();

        var result = await Context.Roles.FindAsync(role.Id);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnEmptyCollectionWhenNoEntitiesExist()
    {
        var result = await _repository.GetAllAsync(CancellationToken.None);

        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllEntities()
    {
        var firstRole = CreateRole("User", "User role");
        var secondRole = CreateRole("Admin", "Administrator role");

        Context.Roles.AddRange(firstRole, secondRole);
        await Context.SaveChangesAsync();

        var result = await _repository.GetAllAsync(CancellationToken.None);

        Assert.Equal(2, result.Count());
        Assert.Contains(result, role => role.Id == firstRole.Id);
        Assert.Contains(result, role => role.Id == secondRole.Id);
    }

    [Fact]
    public async Task GetAllAsync_ShouldRespectCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => _repository.GetAllAsync(cts.Token));
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnMatchingEntity()
    {
        var role = CreateRole();

        Context.Roles.Add(role);
        await Context.SaveChangesAsync();

        var result = await _repository.GetByIdAsync(role.Id);

        Assert.NotNull(result);
        Assert.Equal(role.Id, result.Id);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNullWhenEntityDoesNotExist()
    {
        var result = await _repository.GetByIdAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldRespectCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => _repository.GetByIdAsync(Guid.NewGuid(), cts.Token));
    }

    [Fact]
    public async Task Update_ShouldTrackEntityAsModified()
    {
        var role = CreateRole();

        Context.Roles.Add(role);
        await Context.SaveChangesAsync();

        Context.ChangeTracker.Clear();

        role.Description = "Updated description";

        _repository.Update(role);

        Assert.Equal(EntityState.Modified, Context.Entry(role).State);
    }

    [Fact]
    public async Task Update_ShouldPersistChanges()
    {
        var role = CreateRole();

        Context.Roles.Add(role);
        await Context.SaveChangesAsync();

        Context.ChangeTracker.Clear();

        role.Description = "Updated description";

        _repository.Update(role);
        await Context.SaveChangesAsync();

        Context.ChangeTracker.Clear();

        var result = await Context.Roles.FindAsync(role.Id);

        Assert.NotNull(result);
        Assert.Equal("Updated description", result.Description);
    }

    [Fact]
    public async Task Delete_ShouldTrackEntityAsDeleted()
    {
        var role = CreateRole();

        Context.Roles.Add(role);
        await Context.SaveChangesAsync();

        _repository.Delete(role);

        Assert.Equal(EntityState.Deleted, Context.Entry(role).State);
    }

    [Fact]
    public async Task Delete_ShouldRemoveEntityAfterSaveChanges()
    {
        var role = CreateRole();

        Context.Roles.Add(role);
        await Context.SaveChangesAsync();

        _repository.Delete(role);
        await Context.SaveChangesAsync();

        var result = await Context.Roles.FindAsync(role.Id);

        Assert.Null(result);
    }
}
