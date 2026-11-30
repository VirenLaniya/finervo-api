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
        var roleId = Guid.NewGuid();

        roles.GetByIdAsync(
                roleId,
                Arg.Any<CancellationToken>())
            .Returns((Finervo.Core.Entities.Role?)null);

        var handler = new DeleteRoleCommandHandler(
            roles,
            unitOfWork);

        var result = await handler.Handle(
            new DeleteRoleCommand(roleId),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            RoleErrors.NotFound.Code,
            result.Error.Code);

        roles.DidNotReceive()
            .Delete(Arg.Any<Finervo.Core.Entities.Role>());

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnCannotDeleteSystemRole_WhenRoleIsSystemRole()
    {
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var role = new Finervo.Core.Entities.Role(
            Guid.NewGuid(),
            "Admin",
            "Administrator role",
            isSystem: true);

        roles.GetByIdAsync(
                role.Id,
                Arg.Any<CancellationToken>())
            .Returns(role);

        var handler = new DeleteRoleCommandHandler(
            roles,
            unitOfWork);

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
    }

    [Fact]
    public async Task Handle_ShouldDeleteRole_WhenRoleIsNotSystemRole()
    {
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var role = new Finervo.Core.Entities.Role(
            Guid.NewGuid(),
            "Auditor",
            "Can view audit information",
            isSystem: false);

        roles.GetByIdAsync(
                role.Id,
                Arg.Any<CancellationToken>())
            .Returns(role);

        unitOfWork
            .SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1);

        var handler = new DeleteRoleCommandHandler(
            roles,
            unitOfWork);

        var result = await handler.Handle(
            new DeleteRoleCommand(role.Id),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(role.Id, result.Data!.Id);
        Assert.Equal(role.Name, result.Data.Name);

        roles.Received(1).Delete(role);

        await unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenRepositoryThrows()
    {
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        roles.GetByIdAsync(
                Arg.Any<Guid>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromException<Finervo.Core.Entities.Role?>(
                    new InvalidOperationException("Database unavailable")));

        var handler = new DeleteRoleCommandHandler(
            roles,
            unitOfWork);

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
    }
}