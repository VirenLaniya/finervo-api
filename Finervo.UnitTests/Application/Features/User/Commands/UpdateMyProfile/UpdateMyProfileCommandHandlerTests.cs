using Finervo.Application.Features.User.Commands.UpdateMyProfile;
using Finervo.Core.Errors;
using Finervo.Core.Interfaces.Persistence;
using Finervo.Core.Interfaces.Repositories;
using Finervo.UnitTests.Testing.Builders;
using NSubstitute;

namespace Finervo.UnitTests.Application.Features.User.Commands.UpdateMyProfile;

public sealed class UpdateMyProfileCommandHandlerTests
{
    private static UpdateMyProfileCommand CreateCommand(Guid userId) =>
        new(
            userId,
            FirstName: "John",
            LastName: "Smith",
            UserName: "john.smith",
            Email: "john.smith@example.com");

    private static void ConfigureAvailabilityChecks(
        IUserRepository users,
        UpdateMyProfileCommand command)
    {
        users.ExistsByUsernameAsync(
                command.UserName,
                command.Id,
                Arg.Any<CancellationToken>())
            .Returns(false);

        users.ExistsByEmailAsync(
                command.Email,
                command.Id,
                Arg.Any<CancellationToken>())
            .Returns(false);
    }

    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenUserDoesNotExist()
    {
        var users = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var userId = Guid.NewGuid();

        users.GetByIdAsync(
                userId,
                Arg.Any<CancellationToken>())
            .Returns((Finervo.Core.Entities.User?)null);

        var handler = new UpdateMyProfileCommandHandler(
            users,
            unitOfWork);

        var result = await handler.Handle(
            CreateCommand(userId),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UserErrors.NotFound.Code,
            result.Error.Code);

        await users.DidNotReceive()
            .ExistsByUsernameAsync(
                Arg.Any<string>(),
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>());

        users.DidNotReceive()
            .Update(Arg.Any<Finervo.Core.Entities.User>());

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnUsernameAlreadyExists_WhenUsernameIsTaken()
    {
        var users = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = new UserBuilder().Build();
        var command = CreateCommand(user.Id);

        users.GetByIdAsync(
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(user);

        users.ExistsByUsernameAsync(
                command.UserName,
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(true);

        var handler = new UpdateMyProfileCommandHandler(
            users,
            unitOfWork);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UserErrors.UsernameAlreadyExists.Code,
            result.Error.Code);

        await users.DidNotReceive()
            .ExistsByEmailAsync(
                Arg.Any<string>(),
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>());

        users.DidNotReceive()
            .Update(user);

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnEmailAlreadyExists_WhenEmailIsTaken()
    {
        var users = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = new UserBuilder().Build();
        var command = CreateCommand(user.Id);

        users.GetByIdAsync(
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(user);

        users.ExistsByUsernameAsync(
                command.UserName,
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(false);

        users.ExistsByEmailAsync(
                command.Email,
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(true);

        var handler = new UpdateMyProfileCommandHandler(
            users,
            unitOfWork);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UserErrors.EmailAlreadyExists.Code,
            result.Error.Code);

        users.DidNotReceive()
            .Update(user);

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldUpdateProfile_WhenUsernameAndEmailAreAvailable()
    {
        var users = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = new UserBuilder().Build();
        var command = CreateCommand(user.Id);

        users.GetByIdAsync(
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(user);

        ConfigureAvailabilityChecks(users, command);

        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1);

        var handler = new UpdateMyProfileCommandHandler(
            users,
            unitOfWork);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(result.Data);

        Assert.Equal(command.FirstName, user.FirstName);
        Assert.Equal(command.LastName, user.LastName);
        Assert.Equal(command.UserName, user.UserName);
        Assert.Equal(command.Email, user.Email);

        users.Received(1).Update(user);

        await unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldExcludeCurrentUser_WhenCheckingUsernameAndEmail()
    {
        var users = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = new UserBuilder().Build();
        var command = CreateCommand(user.Id);

        users.GetByIdAsync(
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(user);

        ConfigureAvailabilityChecks(users, command);

        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1);

        var handler = new UpdateMyProfileCommandHandler(
            users,
            unitOfWork);

        await handler.Handle(command, CancellationToken.None);

        await users.Received(1)
            .ExistsByUsernameAsync(
                command.UserName,
                user.Id,
                Arg.Any<CancellationToken>());

        await users.Received(1)
            .ExistsByEmailAsync(
                command.Email,
                user.Id,
                Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldForwardCancellationToken()
    {
        var users = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var cancellationToken = new CancellationTokenSource().Token;

        var user = new UserBuilder().Build();
        var command = CreateCommand(user.Id);

        users.GetByIdAsync(user.Id, cancellationToken)
            .Returns(user);

        users.ExistsByUsernameAsync(
                command.UserName,
                user.Id,
                cancellationToken)
            .Returns(false);

        users.ExistsByEmailAsync(
                command.Email,
                user.Id,
                cancellationToken)
            .Returns(false);

        unitOfWork.SaveChangesAsync(cancellationToken)
            .Returns(1);

        var handler = new UpdateMyProfileCommandHandler(
            users,
            unitOfWork);

        var result = await handler.Handle(
            command,
            cancellationToken);

        Assert.True(result.IsSuccess);

        await users.Received(1)
            .GetByIdAsync(user.Id, cancellationToken);

        await users.Received(1)
            .ExistsByUsernameAsync(
                command.UserName,
                user.Id,
                cancellationToken);

        await users.Received(1)
            .ExistsByEmailAsync(
                command.Email,
                user.Id,
                cancellationToken);

        await unitOfWork.Received(1)
            .SaveChangesAsync(cancellationToken);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenUserLookupThrows()
    {
        var users = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        users.GetByIdAsync(
                Arg.Any<Guid>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromException<Finervo.Core.Entities.User?>(
                    new InvalidOperationException(
                        "Database unavailable")));

        var handler = new UpdateMyProfileCommandHandler(
            users,
            unitOfWork);

        var result = await handler.Handle(
            CreateCommand(Guid.NewGuid()),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "User.UnableToUpdateUser",
            result.Error.Code);
        Assert.Equal(
            "Database unavailable",
            result.Error.Message);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenUsernameCheckThrows()
    {
        var users = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = new UserBuilder().Build();
        var command = CreateCommand(user.Id);

        users.GetByIdAsync(
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(user);

        users.ExistsByUsernameAsync(
                command.UserName,
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromException<bool>(
                    new InvalidOperationException(
                        "Username lookup failed")));

        var handler = new UpdateMyProfileCommandHandler(
            users,
            unitOfWork);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "User.UnableToUpdateUser",
            result.Error.Code);
        Assert.Equal(
            "Username lookup failed",
            result.Error.Message);

        users.DidNotReceive()
            .Update(user);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenEmailCheckThrows()
    {
        var users = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = new UserBuilder().Build();
        var command = CreateCommand(user.Id);

        users.GetByIdAsync(
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(user);

        users.ExistsByUsernameAsync(
                command.UserName,
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(false);

        users.ExistsByEmailAsync(
                command.Email,
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromException<bool>(
                    new InvalidOperationException(
                        "Email lookup failed")));

        var handler = new UpdateMyProfileCommandHandler(
            users,
            unitOfWork);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "User.UnableToUpdateUser",
            result.Error.Code);
        Assert.Equal(
            "Email lookup failed",
            result.Error.Message);

        users.DidNotReceive()
            .Update(user);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenSaveChangesThrows()
    {
        var users = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = new UserBuilder().Build();
        var command = CreateCommand(user.Id);

        users.GetByIdAsync(
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(user);

        ConfigureAvailabilityChecks(users, command);

        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(
                Task.FromException<int>(
                    new InvalidOperationException("Save failed")));

        var handler = new UpdateMyProfileCommandHandler(
            users,
            unitOfWork);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "User.UnableToUpdateUser",
            result.Error.Code);
        Assert.Equal(
            "Save failed",
            result.Error.Message);

        users.Received(1).Update(user);
    }
}