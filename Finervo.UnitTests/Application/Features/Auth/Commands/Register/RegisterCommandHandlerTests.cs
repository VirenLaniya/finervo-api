using Finervo.Application.Features.Auth.Commands.Register;
using Finervo.Core.Errors;
using Finervo.Core.Interfaces.Persistence;
using Finervo.Core.Interfaces.Repositories;
using Finervo.Core.Interfaces.Security;
using Finervo.Shared.Constants;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.UnitTests.Application.Features.Auth.Commands.Register;

public sealed class RegisterCommandHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnEmailAlreadyExists_WhenEmailIsRegistered()
    {
        var users = Substitute.For<IUserRepository>();
        var roles = Substitute.For<IRoleRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        users.ExistsByEmailAsync(
                "user@example.com",
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>())
            .Returns(true);

        var handler = new RegisterCommandHandler(
            users,
            roles,
            hasher,
            unitOfWork);

        var result = await handler.Handle(
            new RegisterCommand(
                "John",
                "Doe",
                "user@example.com",
                "Password1!",
                "Password1!"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UserErrors.EmailAlreadyExists.Code,
            result.Error.Code);

        users.DidNotReceive().Add(Arg.Any<Finervo.Core.Entities.User>());
        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnRoleNotFound_WhenDefaultRoleDoesNotExist()
    {
        var users = Substitute.For<IUserRepository>();
        var roles = Substitute.For<IRoleRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        users.ExistsByEmailAsync(
                Arg.Any<string>(),
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>())
            .Returns(false);

        users.ExistsByUsernameAsync(
                Arg.Any<string>(),
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>())
            .Returns(false);

        roles.GetByNameAsync(
                SystemRoles.User,
                Arg.Any<CancellationToken>())
            .Returns((Finervo.Core.Entities.Role?)null);

        hasher.Hash("Password1!")
            .Returns("hashed-password");

        var handler = new RegisterCommandHandler(
            users,
            roles,
            hasher,
            unitOfWork);

        var result = await handler.Handle(
            new RegisterCommand(
                "John",
                "Doe",
                "user@example.com",
                "Password1!",
                "Password1!"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            RoleErrors.NotFound.Code,
            result.Error.Code);

        users.DidNotReceive().Add(Arg.Any<Finervo.Core.Entities.User>());
        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldCreateUser_WhenCommandIsValid()
    {
        var users = Substitute.For<IUserRepository>();
        var roles = Substitute.For<IRoleRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var role = new Finervo.Core.Entities.Role(
            Guid.NewGuid(),
            SystemRoles.User,
            "Standard user role",
            isSystem: true);

        users.ExistsByEmailAsync(
                Arg.Any<string>(),
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>())
            .Returns(false);

        users.ExistsByUsernameAsync(
                Arg.Any<string>(),
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>())
            .Returns(false);

        roles.GetByNameAsync(
                SystemRoles.User,
                Arg.Any<CancellationToken>())
            .Returns(role);

        hasher.Hash("Password1!")
            .Returns("hashed-password");

        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1);

        var handler = new RegisterCommandHandler(
            users,
            roles,
            hasher,
            unitOfWork);

        var result = await handler.Handle(
            new RegisterCommand(
                "John",
                "Doe",
                "john.doe@example.com",
                "Password1!",
                "Password1!"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("John", result.Data!.FirstName);
        Assert.Equal("Doe", result.Data.LastName);
        Assert.Equal("john.doe@example.com", result.Data.Email);

        users.Received(1).Add(
            Arg.Is<Finervo.Core.Entities.User>(user =>
                user.FirstName == "John" &&
                user.LastName == "Doe" &&
                user.Email == "john.doe@example.com" &&
                user.Password == "hashed-password" &&
                user.UserRoles.Any(userRole =>
                    userRole.RoleId == role.Id)));

        await unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
