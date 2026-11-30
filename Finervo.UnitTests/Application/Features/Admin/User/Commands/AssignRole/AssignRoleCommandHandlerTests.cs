using Finervo.Application.Features.Admin.User.Commands.AssignRole;
using Finervo.Core.Errors;
using Finervo.Core.Interfaces.Persistence;
using Finervo.Core.Interfaces.Repositories;
using Finervo.Shared.Constants;
using Finervo.UnitTests.Testing.Builders;
using NSubstitute;

namespace Finervo.UnitTests.Application.Features.Admin.User.Commands.AssignRole;

public sealed class AssignRoleCommandHandlerTests
{
    private static Finervo.Core.Entities.Role CreateRole(
        string name = SystemRoles.User,
        bool isActive = true)
    {
        var role = new Finervo.Core.Entities.Role(
            Guid.NewGuid(),
            name,
            $"{name} role",
            isSystem: name is SystemRoles.User
                or SystemRoles.Admin
                or SystemRoles.SuperAdmin);

        role.IsActive = isActive;
        return role;
    }

    private static Finervo.Core.Entities.User CreateUser() =>
        new UserBuilder()
            .AsVerified()
            .Build();

    [Fact]
    public async Task Handle_ShouldReturnUserNotFound_WhenUserDoesNotExist()
    {
        var users = Substitute.For<IUserRepository>();
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var userId = Guid.NewGuid();
        var roleId = Guid.NewGuid();

        users.GetByIdWithRolesAsync(
                userId,
                Arg.Any<CancellationToken>())
            .Returns((Finervo.Core.Entities.User?)null);

        var handler = new AssignRoleCommandHandler(
            users,
            roles,
            unitOfWork);

        var result = await handler.Handle(
            new AssignRoleCommand(
                userId,
                roleId,
                Guid.NewGuid()),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UserErrors.NotFound.Code,
            result.Error.Code);

        await roles.DidNotReceive()
            .GetByIdAsync(
                Arg.Any<Guid>(),
                Arg.Any<CancellationToken>());

        users.DidNotReceive().Update(Arg.Any<Finervo.Core.Entities.User>());
        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnRoleNotFound_WhenRoleDoesNotExist()
    {
        var users = Substitute.For<IUserRepository>();
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = CreateUser();
        var roleId = Guid.NewGuid();

        users.GetByIdWithRolesAsync(
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(user);

        roles.GetByIdAsync(
                roleId,
                Arg.Any<CancellationToken>())
            .Returns((Finervo.Core.Entities.Role?)null);

        var handler = new AssignRoleCommandHandler(
            users,
            roles,
            unitOfWork);

        var result = await handler.Handle(
            new AssignRoleCommand(
                user.Id,
                roleId,
                Guid.NewGuid()),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            RoleErrors.NotFound.Code,
            result.Error.Code);

        users.DidNotReceive().Update(user);
        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnRoleInactive_WhenRoleIsInactive()
    {
        var users = Substitute.For<IUserRepository>();
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = CreateUser();
        var role = CreateRole(isActive: false);

        users.GetByIdWithRolesAsync(
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(user);

        roles.GetByIdAsync(
                role.Id,
                Arg.Any<CancellationToken>())
            .Returns(role);

        var handler = new AssignRoleCommandHandler(
            users,
            roles,
            unitOfWork);

        var result = await handler.Handle(
            new AssignRoleCommand(
                user.Id,
                role.Id,
                Guid.NewGuid()),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            RoleErrors.RoleInactive.Code,
            result.Error.Code);

        Assert.Empty(user.UserRoles);
        users.DidNotReceive().Update(user);

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldRejectSuperAdminRole_WhenRequesterIsNotSuperAdmin()
    {
        var users = Substitute.For<IUserRepository>();
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = CreateUser();
        var role = CreateRole(SystemRoles.SuperAdmin);

        users.GetByIdWithRolesAsync(
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(user);

        roles.GetByIdAsync(
                role.Id,
                Arg.Any<CancellationToken>())
            .Returns(role);

        var handler = new AssignRoleCommandHandler(
            users,
            roles,
            unitOfWork);

        var result = await handler.Handle(
            new AssignRoleCommand(
                user.Id,
                role.Id,
                Guid.NewGuid(),
                IsSuperAdmin: false),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            RoleErrors.UnauthorizedSuperAdminAssignment.Code,
            result.Error.Code);

        Assert.Empty(user.UserRoles);
        users.DidNotReceive().Update(user);

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldAssignSuperAdminRole_WhenRequesterIsSuperAdmin()
    {
        var users = Substitute.For<IUserRepository>();
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = CreateUser();
        var role = CreateRole(SystemRoles.SuperAdmin);
        var assignedBy = Guid.NewGuid();

        users.GetByIdWithRolesAsync(
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(user);

        roles.GetByIdAsync(
                role.Id,
                Arg.Any<CancellationToken>())
            .Returns(role);

        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1);

        var handler = new AssignRoleCommandHandler(
            users,
            roles,
            unitOfWork);

        var result = await handler.Handle(
            new AssignRoleCommand(
                user.Id,
                role.Id,
                assignedBy,
                IsSuperAdmin: true),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Single(user.UserRoles);
        Assert.Equal(role.Id, user.UserRoles[0].RoleId);
        Assert.Equal(assignedBy, user.UserRoles[0].AssignedBy);

        users.Received(1).Update(user);
        await unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldAssignRegularRole_WhenRoleIsActive()
    {
        var users = Substitute.For<IUserRepository>();
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = CreateUser();
        var role = CreateRole(SystemRoles.User);
        var assignedBy = Guid.NewGuid();

        users.GetByIdWithRolesAsync(
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(user);

        roles.GetByIdAsync(
                role.Id,
                Arg.Any<CancellationToken>())
            .Returns(role);

        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1);

        var handler = new AssignRoleCommandHandler(
            users,
            roles,
            unitOfWork);

        var result = await handler.Handle(
            new AssignRoleCommand(
                user.Id,
                role.Id,
                assignedBy),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Single(user.UserRoles);
        Assert.Equal(role.Id, user.UserRoles[0].RoleId);
        Assert.Equal(assignedBy, user.UserRoles[0].AssignedBy);

        users.Received(1).Update(user);
        await unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnRoleAlreadyAssigned_WhenUserAlreadyHasRole()
    {
        var users = Substitute.For<IUserRepository>();
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = CreateUser();
        var role = CreateRole(SystemRoles.User);
        var originalAssigner = Guid.NewGuid();

        user.AssignRole(role.Id, originalAssigner);

        users.GetByIdWithRolesAsync(
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(user);

        roles.GetByIdAsync(
                role.Id,
                Arg.Any<CancellationToken>())
            .Returns(role);

        var handler = new AssignRoleCommandHandler(
            users,
            roles,
            unitOfWork);

        var result = await handler.Handle(
            new AssignRoleCommand(
                user.Id,
                role.Id,
                Guid.NewGuid()),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UserErrors.RoleAlreadyAssigned.Code,
            result.Error.Code);

        Assert.Single(user.UserRoles);
        users.DidNotReceive().Update(user);

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReplaceExistingRole_WhenAssigningDifferentRole()
    {
        var users = Substitute.For<IUserRepository>();
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = CreateUser();
        var oldRole = CreateRole(SystemRoles.User);
        var newRole = CreateRole(SystemRoles.Admin);
        var assignedBy = Guid.NewGuid();

        user.AssignRole(oldRole.Id, Guid.NewGuid());

        users.GetByIdWithRolesAsync(
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(user);

        roles.GetByIdAsync(
                newRole.Id,
                Arg.Any<CancellationToken>())
            .Returns(newRole);

        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1);

        var handler = new AssignRoleCommandHandler(
            users,
            roles,
            unitOfWork);

        var result = await handler.Handle(
            new AssignRoleCommand(
                user.Id,
                newRole.Id,
                assignedBy),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Single(user.UserRoles);
        Assert.Equal(newRole.Id, user.UserRoles[0].RoleId);
        Assert.Equal(assignedBy, user.UserRoles[0].AssignedBy);

        users.Received(1).Update(user);
        await unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenUserRepositoryThrows()
    {
        var users = Substitute.For<IUserRepository>();
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        users.GetByIdWithRolesAsync(
                Arg.Any<Guid>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromException<Finervo.Core.Entities.User?>(
                    new InvalidOperationException(
                        "Database unavailable")));

        var handler = new AssignRoleCommandHandler(
            users,
            roles,
            unitOfWork);

        var result = await handler.Handle(
            new AssignRoleCommand(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid()),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "User.UnableToAssignRole",
            result.Error.Code);
        Assert.Equal(
            "Database unavailable",
            result.Error.Message);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenRoleRepositoryThrows()
    {
        var users = Substitute.For<IUserRepository>();
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = CreateUser();

        users.GetByIdWithRolesAsync(
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(user);

        roles.GetByIdAsync(
                Arg.Any<Guid>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromException<Finervo.Core.Entities.Role?>(
                    new InvalidOperationException(
                        "Database unavailable")));

        var handler = new AssignRoleCommandHandler(
            users,
            roles,
            unitOfWork);

        var result = await handler.Handle(
            new AssignRoleCommand(
                user.Id,
                Guid.NewGuid(),
                Guid.NewGuid()),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "User.UnableToAssignRole",
            result.Error.Code);
        Assert.Equal(
            "Database unavailable",
            result.Error.Message);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenSaveChangesThrows()
    {
        var users = Substitute.For<IUserRepository>();
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = CreateUser();
        var role = CreateRole();

        users.GetByIdWithRolesAsync(
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(user);

        roles.GetByIdAsync(
                role.Id,
                Arg.Any<CancellationToken>())
            .Returns(role);

        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(
                Task.FromException<int>(
                    new InvalidOperationException("Save failed")));

        var handler = new AssignRoleCommandHandler(
            users,
            roles,
            unitOfWork);

        var result = await handler.Handle(
            new AssignRoleCommand(
                user.Id,
                role.Id,
                Guid.NewGuid()),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "User.UnableToAssignRole",
            result.Error.Code);
        Assert.Equal(
            "Save failed",
            result.Error.Message);

        users.Received(1).Update(user);
    }
}