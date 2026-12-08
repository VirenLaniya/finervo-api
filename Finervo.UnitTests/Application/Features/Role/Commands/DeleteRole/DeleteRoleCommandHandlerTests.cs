using Finervo.Application.Common.Caching;
using Finervo.Application.Common.Interfaces;
using Finervo.Application.Features.Role.Commands.DeleteRole;
using Finervo.Core.Errors;
using Finervo.Core.Interfaces.Persistence;
using Finervo.Core.Interfaces.Repositories;
using NSubstitute;

namespace Finervo.UnitTests.Application.Features.Role.Commands.DeleteRole;

public sealed class DeleteRoleCommandHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenRoleDoesNotExist()
    {
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var cache = Substitute.For<ICacheService>();
        var roleId = Guid.NewGuid();

        roles.GetByIdAsync(
                roleId,
                Arg.Any<CancellationToken>())
            .Returns((Finervo.Core.Entities.Role?)null);

        var handler = CreateHandler(roles, unitOfWork, cache);

        var result = await handler.Handle(
            new DeleteRoleCommand(roleId),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(RoleErrors.NotFound.Code, result.Error.Code);

        roles.DidNotReceive()
            .Delete(Arg.Any<Finervo.Core.Entities.Role>());

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());

        await cache.DidNotReceive()
            .RemoveAsync(
                Arg.Any<string>(),
                Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnCannotDeleteSystemRole_WhenRoleIsSystemRole()
    {
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var cache = Substitute.For<ICacheService>();

        var role = new Finervo.Core.Entities.Role(
            Guid.NewGuid(),
            "Admin",
            "Administrator role",
            isSystem: true);

        roles.GetByIdAsync(
                role.Id,
                Arg.Any<CancellationToken>())
            .Returns(role);

        var handler = CreateHandler(roles, unitOfWork, cache);

        var result = await handler.Handle(
            new DeleteRoleCommand(role.Id),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            RoleErrors.CannotDeleteSystemRole.Code,
            result.Error.Code);

        roles.DidNotReceive().Delete(role);

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());

        await cache.DidNotReceive()
            .RemoveAsync(
                Arg.Any<string>(),
                Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldDeleteRoleAndInvalidateCache_WhenRoleIsNotSystemRole()
    {
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var cache = Substitute.For<ICacheService>();

        var role = new Finervo.Core.Entities.Role(
            Guid.NewGuid(),
            "Auditor",
            "Can view audit information",
            isSystem: false);

        roles.GetByIdAsync(
                role.Id,
                Arg.Any<CancellationToken>())
            .Returns(role);

        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1);

        var handler = CreateHandler(roles, unitOfWork, cache);

        var result = await handler.Handle(
            new DeleteRoleCommand(role.Id),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal(role.Id, result.Data!.Id);
        Assert.Equal(role.Name, result.Data.Name);

        roles.Received(1).Delete(role);

        await unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());

        await cache.Received(1)
            .RemoveAsync(
                CacheKeys.AllRoles,
                Arg.Any<CancellationToken>());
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
            new DeleteRoleCommand(Guid.NewGuid()),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "Role.UnableToDeleteRole",
            result.Error.Code);
        Assert.Equal(
            "Database unavailable",
            result.Error.Message);

        await cache.DidNotReceive()
            .RemoveAsync(
                Arg.Any<string>(),
                Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenSaveChangesThrows()
    {
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var cache = Substitute.For<ICacheService>();

        var role = new Finervo.Core.Entities.Role(
            Guid.NewGuid(),
            "Auditor",
            "Can view audit information",
            isSystem: false);

        roles.GetByIdAsync(
                role.Id,
                Arg.Any<CancellationToken>())
            .Returns(role);

        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromException<int>(
                new InvalidOperationException("Save failed")));

        var handler = CreateHandler(roles, unitOfWork, cache);

        var result = await handler.Handle(
            new DeleteRoleCommand(role.Id),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "Role.UnableToDeleteRole",
            result.Error.Code);
        Assert.Equal(
            "Save failed",
            result.Error.Message);

        roles.Received(1).Delete(role);

        await cache.DidNotReceive()
            .RemoveAsync(
                Arg.Any<string>(),
                Arg.Any<CancellationToken>());
    }

    private static DeleteRoleCommandHandler CreateHandler(
        IRoleRepository roles,
        IUnitOfWork unitOfWork,
        ICacheService cache)
    {
        return new DeleteRoleCommandHandler(
            roles,
            unitOfWork,
            cache);
    }
}