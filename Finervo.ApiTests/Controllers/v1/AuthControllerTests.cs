using Finervo.API.Controllers.v1;
using Finervo.Application.Common.Interfaces;
using Finervo.Application.Features.Auth.Commands.Login;
using Finervo.Application.Features.Auth.Commands.Logout;
using Finervo.Application.Features.Auth.Commands.RefreshToken;
using Finervo.Application.Features.Auth.Commands.Register;
using Finervo.Application.Features.Auth.Commands.ResendVerification;
using Finervo.Application.Features.Auth.Commands.VerifyEmail;
using Finervo.Contracts.Requests.Auth;
using Finervo.Contracts.Responses.Auth;
using Finervo.Contracts.Responses.User;
using Finervo.Core.Errors;
using Finervo.Core.Primitives;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Finervo.ApiTests.Controllers.v1;

public sealed class AuthControllerTests
{
    private readonly ISender _sender;
    private readonly ICurrentUserService _currentUser;
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        _sender = Substitute.For<ISender>();
        _currentUser = Substitute.For<ICurrentUserService>();

        _controller = new AuthController(
            _sender,
            _currentUser);
    }

    [Fact]
    public async Task Register_ShouldSendRegisterCommand()
    {
        var request = new RegisterRequestDto(
            "John",
            "Doe",
            "john@example.com",
            "Password1!",
            "Password1!");

        var response = new UserResponseDto
        {
            Id = Guid.NewGuid(),
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            UserName = "johndoe"
        };

        _sender.Send(
                Arg.Any<RegisterCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<UserResponseDto>.Success(response)));

        var result = await _controller.Register(
            request,
            CancellationToken.None);

        var actionResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(200, actionResult.StatusCode);

        await _sender.Received(1).Send(
            Arg.Is<RegisterCommand>(command =>
                command.FirstName == request.FirstName &&
                command.LastName == request.LastName &&
                command.Email == request.Email &&
                command.Password == request.Password &&
                command.ConfirmPassword == request.ConfirmPassword),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Register_ShouldReturnConflict_WhenEmailAlreadyExists()
    {
        var request = new RegisterRequestDto(
            "John",
            "Doe",
            "john@example.com",
            "Password1!",
            "Password1!");

        _sender.Send(
                Arg.Any<RegisterCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<UserResponseDto>.Failure(
                        UserErrors.EmailAlreadyExists)));

        var result = await _controller.Register(
            request,
            CancellationToken.None);

        var actionResult = Assert.IsType<ConflictObjectResult>(result);

        Assert.Equal(409, actionResult.StatusCode);
    }

    [Fact]
    public async Task Login_ShouldSendLoginCommand()
    {
        var request = new LoginRequestDto(
            "john@example.com",
            "Password1!");

        var response = new LoginResponseDto(
            Guid.NewGuid(),
            request.Email,
            "access-token",
            "refresh-token");

        _sender.Send(
                Arg.Any<LoginCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<LoginResponseDto>.Success(response)));

        var result = await _controller.Login(
            request,
            CancellationToken.None);

        var actionResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(200, actionResult.StatusCode);

        await _sender.Received(1).Send(
            Arg.Is<LoginCommand>(command =>
                command.Email == request.Email &&
                command.Password == request.Password),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Login_ShouldReturnUnauthorized_WhenCredentialsAreInvalid()
    {
        var request = new LoginRequestDto(
            "john@example.com",
            "WrongPassword1!");

        _sender.Send(
                Arg.Any<LoginCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<LoginResponseDto>.Failure(
                        UserErrors.InvalidCredentials)));

        var result = await _controller.Login(
            request,
            CancellationToken.None);

        var actionResult = Assert.IsType<UnauthorizedObjectResult>(result);

        Assert.Equal(401, actionResult.StatusCode);
    }

    [Fact]
    public async Task VerifyEmail_ShouldSendVerifyEmailCommand()
    {
        var userId = Guid.NewGuid();
        var token = "verification-token";

        _sender.Send(
                Arg.Any<VerifyEmailCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result.Success()));

        var result = await _controller.VerifyEmail(
            userId,
            token,
            CancellationToken.None);

        var actionResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(200, actionResult.StatusCode);

        await _sender.Received(1).Send(
            Arg.Is<VerifyEmailCommand>(command =>
                command.UserId == userId &&
                command.Token == token),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task VerifyEmail_ShouldReturnBadRequest_WhenTokenIsInvalid()
    {
        _sender.Send(
                Arg.Any<VerifyEmailCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result.Failure(
                        UserErrors.InvalidVerificationToken)));

        var result = await _controller.VerifyEmail(
            Guid.NewGuid(),
            "invalid-token",
            CancellationToken.None);

        var actionResult = Assert.IsType<BadRequestObjectResult>(result);

        Assert.Equal(400, actionResult.StatusCode);
    }

    [Fact]
    public async Task ResendVerification_ShouldSendResendVerificationCommand()
    {
        var request = new ResendVerificationRequestDto(
            "john@example.com");

        _sender.Send(
                Arg.Any<ResendVerificationCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result.Success()));

        var result = await _controller.ResendVerification(
            request,
            CancellationToken.None);

        var actionResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(200, actionResult.StatusCode);

        await _sender.Received(1).Send(
            Arg.Is<ResendVerificationCommand>(command =>
                command.Email == request.Email),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ResendVerification_ShouldReturnBadRequest_WhenEmailIsInvalid()
    {
        var request = new ResendVerificationRequestDto(
            "invalid-email");

        _sender.Send(
                Arg.Any<ResendVerificationCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result.Failure(
                        Core.Primitives.Error.BadRequest(
                            "Validation.Failed",
                            "Invalid email format"))));

        var result = await _controller.ResendVerification(
            request,
            CancellationToken.None);

        var actionResult = Assert.IsType<BadRequestObjectResult>(result);

        Assert.Equal(400, actionResult.StatusCode);
    }

    [Fact]
    public async Task RefreshToken_ShouldSendRefreshTokenCommand()
    {
        var userId = Guid.NewGuid();
        var request = new RefreshTokenRequestDto(
            userId,
            "refresh-token");

        var response = new RefreshTokenResponseDto(
            userId,
            "new-access-token",
            "new-refresh-token");

        _sender.Send(
                Arg.Any<RefreshTokenCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<RefreshTokenResponseDto>.Success(response)));

        var result = await _controller.RefreshToken(
            request,
            CancellationToken.None);

        var actionResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(200, actionResult.StatusCode);

        await _sender.Received(1).Send(
            Arg.Is<RefreshTokenCommand>(command =>
                command.UserId == request.UserId &&
                command.RefreshToken == request.RefreshToken),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RefreshToken_ShouldReturnUnauthorized_WhenTokenIsInvalid()
    {
        var request = new RefreshTokenRequestDto(
            Guid.NewGuid(),
            "invalid-token");

        _sender.Send(
                Arg.Any<RefreshTokenCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<RefreshTokenResponseDto>.Failure(
                        UserErrors.InvalidRefreshToken)));

        var result = await _controller.RefreshToken(
            request,
            CancellationToken.None);

        var actionResult = Assert.IsType<UnauthorizedObjectResult>(result);

        Assert.Equal(401, actionResult.StatusCode);
    }

    [Fact]
    public async Task Logout_ShouldSendLogoutCommandForCurrentUser()
    {
        var userId = Guid.NewGuid();

        _currentUser.UserId.Returns(userId);

        _sender.Send(
                Arg.Any<LogoutCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result.Success()));

        var result = await _controller.Logout(
            CancellationToken.None);

        var actionResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(200, actionResult.StatusCode);

        await _sender.Received(1).Send(
            Arg.Is<LogoutCommand>(command =>
                command.UserId == userId),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Logout_ShouldReturnNotFound_WhenCurrentUserDoesNotExist()
    {
        var userId = Guid.NewGuid();

        _currentUser.UserId.Returns(userId);

        _sender.Send(
                Arg.Any<LogoutCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result.Failure(UserErrors.NotFound)));

        var result = await _controller.Logout(
            CancellationToken.None);

        var actionResult = Assert.IsType<NotFoundObjectResult>(result);

        Assert.Equal(404, actionResult.StatusCode);
    }
}