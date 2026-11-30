using Finervo.Application.Common.Interfaces;
using Finervo.Application.Features.Auth.Commands.RefreshToken;
using Finervo.Core.Errors;
using Finervo.Core.Interfaces.Persistence;
using Finervo.Core.Interfaces.Repositories;
using Finervo.UnitTests.Testing.Builders;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.UnitTests.Application.Features.Auth.Commands.RefreshToken;

public sealed class RefreshTokenCommandHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenUserDoesNotExist()
    {
        var userRepository = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var tokenService = Substitute.For<ITokenService>();
        var userId = Guid.NewGuid();

        userRepository
            .GetByIdAsync(userId, Arg.Any<CancellationToken>())
            .Returns((Finervo.Core.Entities.User?)null);

        var handler = new RefreshTokenCommandHandler(
            userRepository,
            unitOfWork,
            tokenService);

        var result = await handler.Handle(
            new RefreshTokenCommand(userId, "refresh-token"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UserErrors.NotFound.Code,
            result.Error.Code);

        tokenService.DidNotReceive()
            .GenerateRefreshToken();

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnInvalidRefreshToken_WhenTokenIsMissing()
    {
        var userRepository = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var tokenService = Substitute.For<ITokenService>();

        var user = new UserBuilder()
            .AsVerified()
            .Build();

        userRepository
            .GetByIdAsync(user.Id, Arg.Any<CancellationToken>())
            .Returns(user);

        var handler = new RefreshTokenCommandHandler(
            userRepository,
            unitOfWork,
            tokenService);

        var result = await handler.Handle(
            new RefreshTokenCommand(user.Id, "refresh-token"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UserErrors.InvalidRefreshToken.Code,
            result.Error.Code);
    }

    [Fact]
    public async Task Handle_ShouldReturnInvalidRefreshToken_WhenTokenDoesNotMatch()
    {
        var userRepository = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var tokenService = Substitute.For<ITokenService>();

        var user = new UserBuilder()
            .AsVerified()
            .Build();

        user.SetRefreshToken(
            "valid-refresh-token",
            DateTime.UtcNow.AddDays(7));

        userRepository
            .GetByIdAsync(user.Id, Arg.Any<CancellationToken>())
            .Returns(user);

        var handler = new RefreshTokenCommandHandler(
            userRepository,
            unitOfWork,
            tokenService);

        var result = await handler.Handle(
            new RefreshTokenCommand(user.Id, "invalid-refresh-token"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UserErrors.InvalidRefreshToken.Code,
            result.Error.Code);

        tokenService.DidNotReceive()
            .GenerateAccessToken(
                Arg.Any<Finervo.Core.Entities.User>(),
                Arg.Any<IEnumerable<string>>());

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnInvalidRefreshToken_WhenTokenIsExpired()
    {
        var userRepository = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var tokenService = Substitute.For<ITokenService>();

        var user = new UserBuilder()
            .AsVerified()
            .Build();

        user.SetRefreshToken(
            "expired-refresh-token",
            DateTime.UtcNow.AddMinutes(-1));

        userRepository
            .GetByIdAsync(user.Id, Arg.Any<CancellationToken>())
            .Returns(user);

        var handler = new RefreshTokenCommandHandler(
            userRepository,
            unitOfWork,
            tokenService);

        var result = await handler.Handle(
            new RefreshTokenCommand(user.Id, "expired-refresh-token"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UserErrors.InvalidRefreshToken.Code,
            result.Error.Code);

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldGenerateNewTokens_WhenRefreshTokenIsValid()
    {
        var userRepository = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var tokenService = Substitute.For<ITokenService>();

        var user = new UserBuilder()
            .AsVerified()
            .Build();

        user.SetRefreshToken(
            "old-refresh-token",
            DateTime.UtcNow.AddDays(7));

        userRepository
            .GetByIdAsync(user.Id, Arg.Any<CancellationToken>())
            .Returns(user);

        tokenService
            .GenerateAccessToken(
                user,
                Arg.Any<IEnumerable<string>>())
            .Returns("new-access-token");

        tokenService
            .GenerateRefreshToken()
            .Returns("new-refresh-token");

        unitOfWork
            .SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1);

        var handler = new RefreshTokenCommandHandler(
            userRepository,
            unitOfWork,
            tokenService);

        var result = await handler.Handle(
            new RefreshTokenCommand(user.Id, "old-refresh-token"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(user.Id, result.Data!.UserId);
        Assert.Equal("new-access-token", result.Data.AccessToken);
        Assert.Equal("new-refresh-token", result.Data.RefreshToken);

        Assert.Equal("new-refresh-token", user.RefreshToken);
        Assert.NotNull(user.RefreshTokenExpiryTime);

        userRepository.Received(1).Update(user);

        await unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenRepositoryThrows()
    {
        var userRepository = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var tokenService = Substitute.For<ITokenService>();

        userRepository
            .GetByIdAsync(
                Arg.Any<Guid>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromException<Finervo.Core.Entities.User?>(
                    new InvalidOperationException("Database unavailable")));

        var handler = new RefreshTokenCommandHandler(
            userRepository,
            unitOfWork,
            tokenService);

        var result = await handler.Handle(
            new RefreshTokenCommand(Guid.NewGuid(), "refresh-token"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "User.UnableToAuthenticate",
            result.Error.Code);
        Assert.Equal(
            "Database unavailable",
            result.Error.Message);
    }
}
