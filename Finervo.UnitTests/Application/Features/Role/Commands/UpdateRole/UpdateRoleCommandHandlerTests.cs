using Finervo.Application.Common.Caching;
using Finervo.Application.Common.Interfaces;
using Finervo.Application.Features.Role.Commands.UpdateRole;
using Finervo.Core.Errors;
using Finervo.Core.Interfaces.Persistence;
using Finervo.Core.Interfaces.Repositories;
using NSubstitute;
using Role = Finervo.Core.Entities.Role;

namespace Finervo.UnitTests.Application.Features.Role.Commands.UpdateRole;

public sealed class UpdateRoleCommandHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenRoleDoesNotExist()
    {
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var cache = Substitute.For<ICacheService>();
        var roleId = Guid.NewGuid();

        roles.GetByIdAsync(roleId, Arg.Any<CancellationToken>())
            .Returns((Finervo.Core.Entities.Role?)null);

        var handler = CreateHandler(roles, unitOfWork, cache);

        var result = await handler.Handle(
            new UpdateRoleCommand(roleId, "Updated description", true),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(RoleErrors.NotFound.Code, result.Error.Code);

        await roles.DidNotReceive()
            .ExistsByNameAsync(
                Arg.Any<string>(),
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>());

        roles.DidNotReceive().Update(Arg.Any<Finervo.Core.Entities.Role>());

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());

        await cache.DidNotReceive()
            .RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnAlreadyExists_WhenAnotherRoleHasTheSameName()
    {
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var cache = Substitute.For<ICacheService>();

        var role = CreateRole();

        roles.GetByIdAsync(role.Id, Arg.Any<CancellationToken>())
            .Returns(role);

        roles.ExistsByNameAsync(
                role.Name,
                role.Id,
                Arg.Any<CancellationToken>())
            .Returns(true);

        var handler = CreateHandler(roles, unitOfWork, cache);

        var result = await handler.Handle(
            new UpdateRoleCommand(role.Id, "Updated description", true),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(RoleErrors.AlreadyExists.Code, result.Error.Code);
        Assert.Equal("Original description", role.Description);
        Assert.True(role.IsActive);

        roles.DidNotReceive().Update(role);

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());

        await cache.DidNotReceive()
            .RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldUpdateDescription_WhenRoleIsActive()
    {
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var cache = Substitute.For<ICacheService>();
        var role = CreateRole();

        roles.GetByIdAsync(role.Id, Arg.Any<CancellationToken>())
            .Returns(role);

        roles.ExistsByNameAsync(
                role.Name,
                role.Id,
                Arg.Any<CancellationToken>())
            .Returns(false);

        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1);

        var handler = CreateHandler(roles, unitOfWork, cache);

        var result = await handler.Handle(
            new UpdateRoleCommand(
                role.Id,
                "Updated description",
                IsActive: true),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(result.Data);
        Assert.Equal("Updated description", role.Description);
        Assert.True(role.IsActive);

        roles.Received(1).Update(role);

        await unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());

        await cache.Received(1)
            .RemoveAsync(CacheKeys.AllRoles, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldDeactivateRole_WhenIsActiveIsFalse()
    {
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var cache = Substitute.For<ICacheService>();
        var role = CreateRole();

        roles.GetByIdAsync(role.Id, Arg.Any<CancellationToken>())
            .Returns(role);

        roles.ExistsByNameAsync(
                role.Name,
                role.Id,
                Arg.Any<CancellationToken>())
            .Returns(false);

        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1);

        var handler = CreateHandler(roles, unitOfWork, cache);

        var result = await handler.Handle(
            new UpdateRoleCommand(
                role.Id,
                "Updated description",
                IsActive: false),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(result.Data);
        Assert.Equal("Updated description", role.Description);
        Assert.False(role.IsActive);

        roles.Received(1).Update(role);

        await unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());

        await cache.Received(1)
            .RemoveAsync(CacheKeys.AllRoles, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnCannotDeactivateSystemRole_WhenDeactivatingSystemRole()
    {
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var cache = Substitute.For<ICacheService>();

        var role = new Finervo.Core.Entities.Role(
            Guid.NewGuid(),
            "Admin",
            "System administrator",
            isSystem: true);

        roles.GetByIdAsync(role.Id, Arg.Any<CancellationToken>())
            .Returns(role);

        roles.ExistsByNameAsync(
                role.Name,
                role.Id,
                Arg.Any<CancellationToken>())
            .Returns(false);

        var handler = CreateHandler(roles, unitOfWork, cache);

        var result = await handler.Handle(
            new UpdateRoleCommand(
                role.Id,
                "Updated description",
                IsActive: false),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            RoleErrors.CannotDeactivateSystemRole.Code,
            result.Error.Code);

        Assert.Equal("Updated description", role.Description);
        Assert.True(role.IsActive);

        roles.DidNotReceive().Update(role);

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());

        await cache.DidNotReceive()
            .RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldKeepDescriptionUnchanged_WhenDescriptionIsWhitespace()
    {
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var cache = Substitute.For<ICacheService>();
        var role = CreateRole();

        roles.GetByIdAsync(role.Id, Arg.Any<CancellationToken>())
            .Returns(role);

        roles.ExistsByNameAsync(
                role.Name,
                role.Id,
                Arg.Any<CancellationToken>())
            .Returns(false);

        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1);

        var handler = CreateHandler(roles, unitOfWork, cache);

        var result = await handler.Handle(
            new UpdateRoleCommand(
                role.Id,
                "   ",
                IsActive: true),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Original description", role.Description);

        roles.Received(1).Update(role);

        await unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());

        await cache.Received(1)
            .RemoveAsync(CacheKeys.AllRoles, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenRoleLookupThrows()
    {
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var cache = Substitute.For<ICacheService>();

        roles.GetByIdAsync(
                Arg.Any<Guid>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromException<Finervo.Core.Entities.Role?>(
                new InvalidOperationException("Database unavailable")));

        var handler = CreateHandler(roles, unitOfWork, cache);

        var result = await handler.Handle(
            new UpdateRoleCommand(
                Guid.NewGuid(),
                "Updated description",
                true),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("Role.UnableToUpdateRole", result.Error.Code);
        Assert.Equal("Database unavailable", result.Error.Message);

        await cache.DidNotReceive()
            .RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenDuplicateNameCheckThrows()
    {
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var cache = Substitute.For<ICacheService>();
        var role = CreateRole();

        roles.GetByIdAsync(role.Id, Arg.Any<CancellationToken>())
            .Returns(role);

        roles.ExistsByNameAsync(
                role.Name,
                role.Id,
                Arg.Any<CancellationToken>())
            .Returns(Task.FromException<bool>(
                new InvalidOperationException("Database unavailable")));

        var handler = CreateHandler(roles, unitOfWork, cache);

        var result = await handler.Handle(
            new UpdateRoleCommand(
                role.Id,
                "Updated description",
                true),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("Role.UnableToUpdateRole", result.Error.Code);
        Assert.Equal("Database unavailable", result.Error.Message);

        roles.DidNotReceive().Update(role);

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());

        await cache.DidNotReceive()
            .RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenSaveChangesThrows()
    {
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var cache = Substitute.For<ICacheService>();
        var role = CreateRole();

        roles.GetByIdAsync(role.Id, Arg.Any<CancellationToken>())
            .Returns(role);

        roles.ExistsByNameAsync(
                role.Name,
                role.Id,
                Arg.Any<CancellationToken>())
            .Returns(false);

        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromException<int>(
                new InvalidOperationException("Save failed")));

        var handler = CreateHandler(roles, unitOfWork, cache);

        var result = await handler.Handle(
            new UpdateRoleCommand(
                role.Id,
                "Updated description",
                true),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("Role.UnableToUpdateRole", result.Error.Code);
        Assert.Equal("Save failed", result.Error.Message);

        roles.Received(1).Update(role);

        await cache.DidNotReceive()
            .RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    private static UpdateRoleCommandHandler CreateHandler(
        IRoleRepository roles,
        IUnitOfWork unitOfWork,
        ICacheService cache)
    {
        return new UpdateRoleCommandHandler(roles, unitOfWork, cache);
    }

    private static Finervo.Core.Entities.Role CreateRole()
    {
        return new Finervo.Core.Entities.Role(
            Guid.NewGuid(),
            "Auditor",
            "Original description",
            isSystem: false);
    }
}