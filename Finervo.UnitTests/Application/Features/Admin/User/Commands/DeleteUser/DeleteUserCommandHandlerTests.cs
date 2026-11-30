using Finervo.Application.Features.Admin.User.Commands.DeleteUser;
using Finervo.Core.Errors;
using Finervo.Core.Interfaces.Persistence;
using Finervo.Core.Interfaces.Repositories;
using Finervo.UnitTests.Testing.Builders;
using NSubstitute;

namespace Finervo.UnitTests.Application.Features.Admin.User.Commands.DeleteUser;

public sealed class DeleteUserCommandHandlerTests
{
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

        var handler = new DeleteUserCommandHandler(
            users,
            unitOfWork);

        var result = await handler.Handle(
            new DeleteUserCommand(userId),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UserErrors.NotFound.Code,
            result.Error.Code);

        users.DidNotReceive()
            .Delete(Arg.Any<Finervo.Core.Entities.User>());

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldDeleteUser_WhenUserExists()
    {
        var users = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = new UserBuilder()
            .AsVerified()
            .Build();

        users.GetByIdAsync(
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(user);

        unitOfWork
            .SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1);

        var handler = new DeleteUserCommandHandler(
            users,
            unitOfWork);

        var result = await handler.Handle(
            new DeleteUserCommand(user.Id),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(user.Id, result.Data!.Id);
        Assert.Equal(user.FirstName, result.Data.FirstName);
        Assert.Equal(user.LastName, result.Data.LastName);
        Assert.Equal(user.UserName, result.Data.UserName);
        Assert.Equal(user.Email, result.Data.Email);
        Assert.Equal(user.CreatedAt, result.Data.CreatedAt);
        Assert.Equal(user.LastUpdatedAt, result.Data.LastUpdatedAt);

        users.Received(1).Delete(user);

        await unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldForwardCancellationToken()
    {
        var users = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var cancellationToken = new CancellationTokenSource().Token;

        var user = new UserBuilder().Build();

        users.GetByIdAsync(
                user.Id,
                cancellationToken)
            .Returns(user);

        unitOfWork.SaveChangesAsync(cancellationToken)
            .Returns(1);

        var handler = new DeleteUserCommandHandler(
            users,
            unitOfWork);

        var result = await handler.Handle(
            new DeleteUserCommand(user.Id),
            cancellationToken);

        Assert.True(result.IsSuccess);

        await users.Received(1)
            .GetByIdAsync(user.Id, cancellationToken);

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

        var handler = new DeleteUserCommandHandler(
            users,
            unitOfWork);

        var result = await handler.Handle(
            new DeleteUserCommand(Guid.NewGuid()),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "User.UnableToDeleteUser",
            result.Error.Code);
        Assert.Equal(
            "Database unavailable",
            result.Error.Message);

        users.DidNotReceive()
            .Delete(Arg.Any<Finervo.Core.Entities.User>());

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenSaveChangesThrows()
    {
        var users = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = new UserBuilder()
            .AsVerified()
            .Build();

        users.GetByIdAsync(
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(user);

        unitOfWork
            .SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(
                Task.FromException<int>(
                    new InvalidOperationException("Save failed")));

        var handler = new DeleteUserCommandHandler(
            users,
            unitOfWork);

        var result = await handler.Handle(
            new DeleteUserCommand(user.Id),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "User.UnableToDeleteUser",
            result.Error.Code);
        Assert.Equal(
            "Save failed",
            result.Error.Message);

        users.Received(1).Delete(user);
    }
}