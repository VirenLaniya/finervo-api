using Finervo.Application.Features.Admin.User.Commands.AddUser;
using Finervo.Core.Errors;
using Finervo.Core.Interfaces.Persistence;
using Finervo.Core.Interfaces.Repositories;
using Finervo.Core.Interfaces.Security;
using NSubstitute;

namespace Finervo.UnitTests.Application.Features.Admin.User.Commands.AddUser;

public sealed class AddUserCommandHandlerTests
{
    private static AddUserCommand CreateCommand(
        Guid? roleId = null,
        Guid? assignedBy = null)
    {
        return new AddUserCommand(
            FirstName: "John",
            LastName: "Doe",
            UserName: "johndoe",
            Email: "john.doe@example.com",
            Password: "Password1!",
            ConfirmPassword: "Password1!",
            RoleId: roleId ?? Guid.NewGuid(),
            AssignedBy: assignedBy ?? Guid.NewGuid());
    }

    [Fact]
    public async Task Handle_ShouldReturnEmailAlreadyExists_WhenEmailAlreadyExists()
    {
        var users = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var command = CreateCommand();

        users.ExistsByEmailAsync(
                command.Email,
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>())
            .Returns(true);

        var handler = new AddUserCommandHandler(
            users,
            hasher,
            unitOfWork);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UserErrors.EmailAlreadyExists.Code,
            result.Error.Code);

        await users.DidNotReceive()
            .ExistsByUsernameAsync(
                Arg.Any<string>(),
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>());

        hasher.DidNotReceive().Hash(Arg.Any<string>());
        users.DidNotReceive().Add(Arg.Any<Finervo.Core.Entities.User>());

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnUsernameAlreadyExists_WhenUsernameAlreadyExists()
    {
        var users = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var command = CreateCommand();

        users.ExistsByEmailAsync(
                command.Email,
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>())
            .Returns(false);

        users.ExistsByUsernameAsync(
                command.UserName,
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>())
            .Returns(true);

        var handler = new AddUserCommandHandler(
            users,
            hasher,
            unitOfWork);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UserErrors.UsernameAlreadyExists.Code,
            result.Error.Code);

        hasher.DidNotReceive().Hash(Arg.Any<string>());
        users.DidNotReceive().Add(Arg.Any<Finervo.Core.Entities.User>());

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldCreateVerifiedUserWithRole_WhenCommandIsValid()
    {
        var users = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var command = CreateCommand();

        users.ExistsByEmailAsync(
                command.Email,
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>())
            .Returns(false);

        users.ExistsByUsernameAsync(
                command.UserName,
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>())
            .Returns(false);

        hasher.Hash(command.Password)
            .Returns("hashed-password");

        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1);

        var handler = new AddUserCommandHandler(
            users,
            hasher,
            unitOfWork);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Data!.Id);
        Assert.Equal(command.FirstName, result.Data.FirstName);
        Assert.Equal(command.LastName, result.Data.LastName);
        Assert.Equal(command.Email, result.Data.Email);
        Assert.Equal(command.UserName, result.Data.UserName);

        users.Received(1).Add(
            Arg.Is<Finervo.Core.Entities.User>(user =>
                user.FirstName == command.FirstName &&
                user.LastName == command.LastName &&
                user.Email == command.Email &&
                user.UserName == command.UserName &&
                user.Password == "hashed-password" &&
                user.IsEmailVerified &&
                user.UserRoles.Count == 1 &&
                user.UserRoles[0].RoleId == command.RoleId &&
                user.UserRoles[0].AssignedBy == command.AssignedBy));

        await unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldUseTheCommandCancellationToken()
    {
        var users = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var cancellationToken = new CancellationTokenSource().Token;

        var command = CreateCommand();

        users.ExistsByEmailAsync(
                command.Email,
                Arg.Any<Guid?>(),
                cancellationToken)
            .Returns(false);

        users.ExistsByUsernameAsync(
                command.UserName,
                Arg.Any<Guid?>(),
                cancellationToken)
            .Returns(false);

        hasher.Hash(command.Password)
            .Returns("hashed-password");

        unitOfWork.SaveChangesAsync(cancellationToken)
            .Returns(1);

        var handler = new AddUserCommandHandler(
            users,
            hasher,
            unitOfWork);

        var result = await handler.Handle(
            command,
            cancellationToken);

        Assert.True(result.IsSuccess);

        await users.Received(1)
            .ExistsByEmailAsync(
                command.Email,
                Arg.Any<Guid?>(),
                cancellationToken);

        await users.Received(1)
            .ExistsByUsernameAsync(
                command.UserName,
                Arg.Any<Guid?>(),
                cancellationToken);

        await unitOfWork.Received(1)
            .SaveChangesAsync(cancellationToken);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenEmailCheckThrows()
    {
        var users = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        users.ExistsByEmailAsync(
                Arg.Any<string>(),
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromException<bool>(
                    new InvalidOperationException("Database unavailable")));

        var handler = new AddUserCommandHandler(
            users,
            hasher,
            unitOfWork);

        var result = await handler.Handle(
            CreateCommand(),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "User.UnableToSaveNewUser",
            result.Error.Code);
        Assert.Equal(
            "Database unavailable",
            result.Error.Message);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenPasswordHashingThrows()
    {
        var users = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var command = CreateCommand();

        users.ExistsByEmailAsync(
                command.Email,
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>())
            .Returns(false);

        users.ExistsByUsernameAsync(
                command.UserName,
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>())
            .Returns(false);

        hasher.Hash(command.Password)
            .Returns(_ =>
                throw new InvalidOperationException("Hashing failed"));

        var handler = new AddUserCommandHandler(
            users,
            hasher,
            unitOfWork);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "User.UnableToSaveNewUser",
            result.Error.Code);
        Assert.Equal(
            "Hashing failed",
            result.Error.Message);

        users.DidNotReceive().Add(Arg.Any<Finervo.Core.Entities.User>());
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenSaveChangesThrows()
    {
        var users = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var command = CreateCommand();

        users.ExistsByEmailAsync(
                command.Email,
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>())
            .Returns(false);

        users.ExistsByUsernameAsync(
                command.UserName,
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>())
            .Returns(false);

        hasher.Hash(command.Password)
            .Returns("hashed-password");

        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(
                Task.FromException<int>(
                    new InvalidOperationException("Save failed")));

        var handler = new AddUserCommandHandler(
            users,
            hasher,
            unitOfWork);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "User.UnableToSaveNewUser",
            result.Error.Code);
        Assert.Equal(
            "Save failed",
            result.Error.Message);

        users.Received(1).Add(Arg.Any<Finervo.Core.Entities.User>());
    }
}