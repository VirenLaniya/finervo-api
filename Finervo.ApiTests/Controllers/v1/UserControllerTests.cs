using Finervo.API.Controllers.v1;
using Finervo.Application.Common.Interfaces;
using Finervo.Application.Features.User.Commands.UpdateMyProfile;
using Finervo.Application.Features.User.Queries.GetMyProfile;
using Finervo.Contracts.Requests.User;
using Finervo.Contracts.Responses.User;
using Finervo.Core.Errors;
using Finervo.Core.Primitives;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Finervo.ApiTests.Controllers.v1;

public sealed class UserControllerTests
{
    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly ICurrentUserService _currentUser =
        Substitute.For<ICurrentUserService>();

    private UserController CreateController()
    {
        return new UserController(
            _sender,
            _currentUser);
    }

    [Fact]
    public async Task GetMyProfile_ShouldSendQueryForCurrentUser()
    {
        var userId = Guid.NewGuid();

        _currentUser.UserId.Returns(userId);

        var response = new UserResponseDto
        {
            Id = userId,
            FirstName = "John",
            LastName = "Doe",
            UserName = "johndoe",
            Email = "john@example.com"
        };

        _sender.Send(
                Arg.Any<GetMyProfileQuery>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<UserResponseDto>.Success(response)));

        var result = await CreateController().GetMyProfile(
            CancellationToken.None);

        var actionResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(200, actionResult.StatusCode);

        await _sender.Received(1).Send(
            Arg.Is<GetMyProfileQuery>(query =>
                query.Id == userId),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetMyProfile_ShouldReturnNotFound_WhenProfileDoesNotExist()
    {
        var userId = Guid.NewGuid();

        _currentUser.UserId.Returns(userId);

        _sender.Send(
                Arg.Any<GetMyProfileQuery>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<UserResponseDto>.Failure(
                        UserErrors.NotFound)));

        var result = await CreateController().GetMyProfile(
            CancellationToken.None);

        var actionResult = Assert.IsType<NotFoundObjectResult>(result);

        Assert.Equal(404, actionResult.StatusCode);
    }

    [Fact]
    public async Task GetMyProfile_ShouldReturnBadRequest_WhenQueryFails()
    {
        var userId = Guid.NewGuid();

        _currentUser.UserId.Returns(userId);

        _sender.Send(
                Arg.Any<GetMyProfileQuery>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<UserResponseDto>.Failure(
                        Error.BadRequest(
                            "User.UnableToFetchUser",
                            "Unable to fetch profile"))));

        var result = await CreateController().GetMyProfile(
            CancellationToken.None);

        var actionResult = Assert.IsType<BadRequestObjectResult>(result);

        Assert.Equal(400, actionResult.StatusCode);
    }

    [Fact]
    public async Task UpdateMyProfile_ShouldMapRequestAndCurrentUser()
    {
        var userId = Guid.NewGuid();

        _currentUser.UserId.Returns(userId);

        var request = new UpdateMyProfileRequestDto(
            "John",
            "Smith",
            "john.smith",
            "john.smith@example.com");

        _sender.Send(
                Arg.Any<UpdateMyProfileCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<bool>.Success(true)));

        var result = await CreateController().UpdateMyProfile(
            request,
            CancellationToken.None);

        var actionResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(200, actionResult.StatusCode);

        await _sender.Received(1).Send(
            Arg.Is<UpdateMyProfileCommand>(command =>
                command.Id == userId &&
                command.FirstName == request.FirstName &&
                command.LastName == request.LastName &&
                command.UserName == request.UserName &&
                command.Email == request.Email),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateMyProfile_ShouldReturnConflict_WhenUsernameAlreadyExists()
    {
        _currentUser.UserId.Returns(Guid.NewGuid());

        _sender.Send(
                Arg.Any<UpdateMyProfileCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<bool>.Failure(
                        UserErrors.UsernameAlreadyExists)));

        var result = await CreateController().UpdateMyProfile(
            new UpdateMyProfileRequestDto(
                "John",
                "Smith",
                "existing-user",
                "john@example.com"),
            CancellationToken.None);

        var actionResult = Assert.IsType<ConflictObjectResult>(result);

        Assert.Equal(409, actionResult.StatusCode);
    }

    [Fact]
    public async Task UpdateMyProfile_ShouldReturnConflict_WhenEmailAlreadyExists()
    {
        _currentUser.UserId.Returns(Guid.NewGuid());

        _sender.Send(
                Arg.Any<UpdateMyProfileCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<bool>.Failure(
                        UserErrors.EmailAlreadyExists)));

        var result = await CreateController().UpdateMyProfile(
            new UpdateMyProfileRequestDto(
                "John",
                "Smith",
                "john.smith",
                "existing@example.com"),
            CancellationToken.None);

        var actionResult = Assert.IsType<ConflictObjectResult>(result);

        Assert.Equal(409, actionResult.StatusCode);
    }

    [Fact]
    public async Task UpdateMyProfile_ShouldReturnBadRequest_WhenRequestIsInvalid()
    {
        _currentUser.UserId.Returns(Guid.NewGuid());

        _sender.Send(
                Arg.Any<UpdateMyProfileCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<bool>.Failure(
                        Error.BadRequest(
                            "Validation.Failed",
                            "Invalid profile data"))));

        var result = await CreateController().UpdateMyProfile(
            new UpdateMyProfileRequestDto(
                string.Empty,
                string.Empty,
                string.Empty,
                "invalid-email"),
            CancellationToken.None);

        var actionResult = Assert.IsType<BadRequestObjectResult>(result);

        Assert.Equal(400, actionResult.StatusCode);
    }

    [Fact]
    public async Task Actions_ShouldForwardCancellationToken()
    {
        var userId = Guid.NewGuid();
        var cancellationToken = new CancellationTokenSource().Token;

        _currentUser.UserId.Returns(userId);

        _sender.Send(
                Arg.Any<GetMyProfileQuery>(),
                cancellationToken)
            .Returns(
                Task.FromResult(
                    Result<UserResponseDto>.Success(
                        new UserResponseDto
                        {
                            Id = userId,
                            FirstName = "John",
                            LastName = "Doe",
                            UserName = "johndoe",
                            Email = "john@example.com"
                        })));

        var result = await CreateController().GetMyProfile(
            cancellationToken);

        Assert.IsType<OkObjectResult>(result);

        await _sender.Received(1).Send(
            Arg.Any<GetMyProfileQuery>(),
            cancellationToken);
    }
}