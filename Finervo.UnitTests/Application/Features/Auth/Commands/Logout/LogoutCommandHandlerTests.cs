using Finervo.Application.Features.Auth.Commands.Logout;
using Finervo.Core.Errors;
using Finervo.Core.Interfaces.Persistence;
using Finervo.Core.Interfaces.Repositories;
using Finervo.UnitTests.Testing.Builders;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.UnitTests.Application.Features.Auth.Commands.Logout;

public sealed class LogoutCommandHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenUserDoesNotExist()
    {
        var userRepository = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var userId = Guid.NewGuid();

        userRepository
            .GetByIdAsync(userId, Arg.Any<CancellationToken>())
            .Returns((Finervo.Core.Entities.User?)null);

        var handler = new LogoutCommandHandler(
            userRepository,
            unitOfWork);

        var result = await handler.Handle(
            new LogoutCommand(userId),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UserErrors.NotFound.Code,
            result.Error.Code);

        userRepository.DidNotReceive()
            .Update(Arg.Any<Finervo.Core.Entities.User>());

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldClearRefreshToken_WhenUserExists()
    {
        var userRepository = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = new UserBuilder()
            .AsVerified()
            .Build();

        user.SetRefreshToken(
            "refresh-token",
            DateTime.UtcNow.AddDays(7));

        userRepository
            .GetByIdAsync(user.Id, Arg.Any<CancellationToken>())
            .Returns(user);

        unitOfWork
            .SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1);

        var handler = new LogoutCommandHandler(
            userRepository,
            unitOfWork);

        var result = await handler.Handle(
            new LogoutCommand(user.Id),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Null(user.RefreshToken);
        Assert.Null(user.RefreshTokenExpiryTime);

        userRepository.Received(1).Update(user);

        await unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldPersistLogout_WhenUserHasNoRefreshToken()
    {
        var userRepository = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = new UserBuilder()
            .AsVerified()
            .Build();

        userRepository
            .GetByIdAsync(user.Id, Arg.Any<CancellationToken>())
            .Returns(user);

        unitOfWork
            .SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1);

        var handler = new LogoutCommandHandler(
            userRepository,
            unitOfWork);

        var result = await handler.Handle(
            new LogoutCommand(user.Id),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Null(user.RefreshToken);
        Assert.Null(user.RefreshTokenExpiryTime);

        userRepository.Received(1).Update(user);

        await unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
