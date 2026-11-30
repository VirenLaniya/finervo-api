using Finervo.Application.Common.Interfaces;
using Finervo.Application.Features.Auth.Commands.Login;
using Finervo.Core.Errors;
using Finervo.Core.Interfaces.Persistence;
using Finervo.Core.Interfaces.Repositories;
using Finervo.Core.Interfaces.Security;
using Finervo.UnitTests.Testing.Builders;
using NSubstitute;

namespace Finervo.UnitTests.Application.Features.Auth.Commands.Login;

public sealed class LoginCommandHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnInvalidCredentials_WhenUserDoesNotExist()
    {
        var userRepository = Substitute.For<IUserRepository>();
        var passwordHasher = Substitute.For<IPasswordHasher>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var tokenService = Substitute.For<ITokenService>();

        userRepository
            .GetUserByEmailAsync(
                "missing@example.com",
                Arg.Any<CancellationToken>())
            .Returns((Finervo.Core.Entities.User?)null);

        var handler = new LoginCommandHandler(
            userRepository,
            passwordHasher,
            unitOfWork,
            tokenService);

        var result = await handler.Handle(
            new LoginCommand("missing@example.com", "Password1!"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UserErrors.InvalidCredentials.Code,
            result.Error.Code);

        passwordHasher.DidNotReceive()
            .Verify(Arg.Any<string>(), Arg.Any<string>());

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnInvalidCredentials_WhenPasswordIsIncorrect()
    {
        var userRepository = Substitute.For<IUserRepository>();
        var passwordHasher = Substitute.For<IPasswordHasher>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var tokenService = Substitute.For<ITokenService>();

        var user = new UserBuilder()
            .AsVerified()
            .Build();

        userRepository
            .GetUserByEmailAsync(
                user.Email,
                Arg.Any<CancellationToken>())
            .Returns(user);

        passwordHasher
            .Verify("WrongPassword1!", user.Password)
            .Returns(false);

        var handler = new LoginCommandHandler(
            userRepository,
            passwordHasher,
            unitOfWork,
            tokenService);

        var result = await handler.Handle(
            new LoginCommand(user.Email, "WrongPassword1!"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UserErrors.InvalidCredentials.Code,
            result.Error.Code);

        tokenService.DidNotReceive()
            .GenerateAccessToken(
                Arg.Any<Finervo.Core.Entities.User>(),
                Arg.Any<IEnumerable<string>>());

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnEmailNotVerified_WhenPasswordIsCorrectButEmailIsNotVerified()
    {
        var userRepository = Substitute.For<IUserRepository>();
        var passwordHasher = Substitute.For<IPasswordHasher>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var tokenService = Substitute.For<ITokenService>();

        var user = new UserBuilder().Build();

        userRepository
            .GetUserByEmailAsync(
                user.Email,
                Arg.Any<CancellationToken>())
            .Returns(user);

        passwordHasher
            .Verify("Password1!", user.Password)
            .Returns(true);

        var handler = new LoginCommandHandler(
            userRepository,
            passwordHasher,
            unitOfWork,
            tokenService);

        var result = await handler.Handle(
            new LoginCommand(user.Email, "Password1!"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UserErrors.EmailNotVerified.Code,
            result.Error.Code);

        tokenService.DidNotReceive()
            .GenerateRefreshToken();

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnTokens_WhenCredentialsAreValid()
    {
        var userRepository = Substitute.For<IUserRepository>();
        var passwordHasher = Substitute.For<IPasswordHasher>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var tokenService = Substitute.For<ITokenService>();

        var user = new UserBuilder()
            .AsVerified()
            .Build();

        userRepository
            .GetUserByEmailAsync(
                user.Email,
                Arg.Any<CancellationToken>())
            .Returns(user);

        passwordHasher
            .Verify("Password1!", user.Password)
            .Returns(true);

        tokenService
            .GenerateAccessToken(
                user,
                Arg.Any<IEnumerable<string>>())
            .Returns("access-token");

        tokenService
            .GenerateRefreshToken()
            .Returns("refresh-token");

        unitOfWork
            .SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1);

        var handler = new LoginCommandHandler(
            userRepository,
            passwordHasher,
            unitOfWork,
            tokenService);

        var result = await handler.Handle(
            new LoginCommand(user.Email, "Password1!"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(user.Id, result.Data!.UserId);
        Assert.Equal(user.Email, result.Data.Email);
        Assert.Equal("access-token", result.Data.AccessToken);
        Assert.Equal("refresh-token", result.Data.RefreshToken);

        Assert.Equal("refresh-token", user.RefreshToken);
        Assert.NotNull(user.RefreshTokenExpiryTime);

        userRepository.Received(1).Update(user);

        await unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenRepositoryThrows()
    {
        var userRepository = Substitute.For<IUserRepository>();
        var passwordHasher = Substitute.For<IPasswordHasher>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var tokenService = Substitute.For<ITokenService>();

        userRepository
            .GetUserByEmailAsync(
                Arg.Any<string>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromException<Finervo.Core.Entities.User?>(
                    new InvalidOperationException("Database unavailable")));

        var handler = new LoginCommandHandler(
            userRepository,
            passwordHasher,
            unitOfWork,
            tokenService);

        var result = await handler.Handle(
            new LoginCommand("user@example.com", "Password1!"),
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
