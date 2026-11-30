using Finervo.API.Controllers.v1;
using Finervo.Application.Common.Interfaces;
using Finervo.Application.Features.Admin.User.Commands.AddUser;
using Finervo.Application.Features.Admin.User.Commands.AssignRole;
using Finervo.Application.Features.Admin.User.Commands.DeleteUser;
using Finervo.Application.Features.Admin.User.Commands.UpdateUser;
using Finervo.Application.Features.Admin.User.Queries.GetUser;
using Finervo.Application.Features.Admin.User.Queries.GetUsers;
using Finervo.Contracts.Requests.Admin.User;
using Finervo.Contracts.Responses.User;
using Finervo.Core.Errors;
using Finervo.Core.Primitives;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Finervo.ApiTests.Controllers.v1;

public sealed class AdminUserControllerTests
{
    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly ICurrentUserService _currentUser =
        Substitute.For<ICurrentUserService>();

    private AdminUserController CreateController()
    {
        return new AdminUserController(
            _sender,
            _currentUser);
    }

    [Fact]
    public async Task GetAll_ShouldSendGetUsersQuery()
    {
        var response = Array.Empty<UserResponseDto>();

        _sender.Send(
                Arg.Any<GetUsersQuery>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<IEnumerable<UserResponseDto>>.Success(response)));

        var result = await CreateController().GetAll(
            CancellationToken.None);

        var actionResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(200, actionResult.StatusCode);

        await _sender.Received(1).Send(
            Arg.Any<GetUsersQuery>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetAll_ShouldReturnBadRequest_WhenQueryFails()
    {
        _sender.Send(
                Arg.Any<GetUsersQuery>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<IEnumerable<UserResponseDto>>.Failure(
                        Error.BadRequest(
                            "User.UnableToFetchUsers",
                            "Unable to fetch users"))));

        var result = await CreateController().GetAll(
            CancellationToken.None);

        var actionResult = Assert.IsType<BadRequestObjectResult>(result);

        Assert.Equal(400, actionResult.StatusCode);
    }

    [Fact]
    public async Task GetUser_ShouldSendQueryWithRouteId()
    {
        var userId = Guid.NewGuid();
        var response = new UserResponseDto
        {
            Id = userId,
            FirstName = "John",
            LastName = "Doe",
            UserName = "johndoe",
            Email = "john@example.com"
        };

        _sender.Send(
                Arg.Any<GetUserQuery>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<UserResponseDto>.Success(response)));

        var result = await CreateController().GetUser(
            userId,
            CancellationToken.None);

        var actionResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(200, actionResult.StatusCode);

        await _sender.Received(1).Send(
            Arg.Is<GetUserQuery>(query =>
                query.Id == userId),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetUser_ShouldReturnNotFound_WhenUserDoesNotExist()
    {
        _sender.Send(
                Arg.Any<GetUserQuery>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<UserResponseDto>.Failure(
                        UserErrors.NotFound)));

        var result = await CreateController().GetUser(
            Guid.NewGuid(),
            CancellationToken.None);

        var actionResult = Assert.IsType<NotFoundObjectResult>(result);

        Assert.Equal(404, actionResult.StatusCode);
    }

    [Fact]
    public async Task AddUser_ShouldMapRequestAndCurrentUser()
    {
        var assignedBy = Guid.NewGuid();
        var roleId = Guid.NewGuid();

        _currentUser.UserId.Returns(assignedBy);

        var request = new AddUserRequestDto(
            "John",
            "Doe",
            "johndoe",
            "john@example.com",
            "Password1!",
            "Password1!",
            roleId);

        var response = new UserResponseDto
        {
            Id = Guid.NewGuid(),
            FirstName = request.FirstName,
            LastName = request.LastName,
            UserName = request.UserName,
            Email = request.Email
        };

        _sender.Send(
                Arg.Any<AddUserCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<UserResponseDto>.Success(response)));

        var result = await CreateController().AddUser(
            request,
            CancellationToken.None);

        var actionResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(200, actionResult.StatusCode);

        await _sender.Received(1).Send(
            Arg.Is<AddUserCommand>(command =>
                command.FirstName == request.FirstName &&
                command.LastName == request.LastName &&
                command.UserName == request.UserName &&
                command.Email == request.Email &&
                command.Password == request.Password &&
                command.ConfirmPassword == request.ConfirmPassword &&
                command.RoleId == request.RoleId &&
                command.AssignedBy == assignedBy),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddUser_ShouldReturnConflict_WhenEmailAlreadyExists()
    {
        _currentUser.UserId.Returns(Guid.NewGuid());

        var request = new AddUserRequestDto(
            "John",
            "Doe",
            "johndoe",
            "john@example.com",
            "Password1!",
            "Password1!",
            Guid.NewGuid());

        _sender.Send(
                Arg.Any<AddUserCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<UserResponseDto>.Failure(
                        UserErrors.EmailAlreadyExists)));

        var result = await CreateController().AddUser(
            request,
            CancellationToken.None);

        var actionResult = Assert.IsType<ConflictObjectResult>(result);

        Assert.Equal(409, actionResult.StatusCode);
    }

    [Fact]
    public async Task UpdateUser_ShouldMapRouteIdAndRequest()
    {
        var userId = Guid.NewGuid();

        var request = new UpdateUserRequestDto(
            "John",
            "Smith",
            "john.smith",
            "john.smith@example.com");

        _sender.Send(
                Arg.Any<UpdateUserCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<bool>.Success(true)));

        var result = await CreateController().UpdateUser(
            userId,
            request,
            CancellationToken.None);

        var actionResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(200, actionResult.StatusCode);

        await _sender.Received(1).Send(
            Arg.Is<UpdateUserCommand>(command =>
                command.Id == userId &&
                command.FirstName == request.FirstName &&
                command.LastName == request.LastName &&
                command.UserName == request.UserName &&
                command.Email == request.Email),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateUser_ShouldReturnConflict_WhenUsernameAlreadyExists()
    {
        _sender.Send(
                Arg.Any<UpdateUserCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<bool>.Failure(
                        UserErrors.UsernameAlreadyExists)));

        var result = await CreateController().UpdateUser(
            Guid.NewGuid(),
            new UpdateUserRequestDto(
                "John",
                "Smith",
                "existing-user",
                "john@example.com"),
            CancellationToken.None);

        var actionResult = Assert.IsType<ConflictObjectResult>(result);

        Assert.Equal(409, actionResult.StatusCode);
    }

    [Fact]
    public async Task DeleteUser_ShouldSendDeleteCommand()
    {
        var userId = Guid.NewGuid();

        var response = new UserResponseDto
        {
            Id = userId,
            FirstName = "John",
            LastName = "Doe",
            UserName = "johndoe",
            Email = "john@example.com"
        };

        _sender.Send(
                Arg.Any<DeleteUserCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<UserResponseDto>.Success(response)));

        var result = await CreateController().DeleteUser(
            userId,
            CancellationToken.None);

        var actionResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(200, actionResult.StatusCode);

        await _sender.Received(1).Send(
            Arg.Is<DeleteUserCommand>(command =>
                command.Id == userId),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteUser_ShouldReturnNotFound_WhenUserDoesNotExist()
    {
        _sender.Send(
                Arg.Any<DeleteUserCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<UserResponseDto>.Failure(
                        UserErrors.NotFound)));

        var result = await CreateController().DeleteUser(
            Guid.NewGuid(),
            CancellationToken.None);

        var actionResult = Assert.IsType<NotFoundObjectResult>(result);

        Assert.Equal(404, actionResult.StatusCode);
    }

    [Fact]
    public async Task AssignRole_ShouldMapRouteRequestAndCurrentUser()
    {
        var userId = Guid.NewGuid();
        var assignedBy = Guid.NewGuid();
        var roleId = Guid.NewGuid();

        _currentUser.UserId.Returns(assignedBy);
        _currentUser.IsSuperAdmin.Returns(true);

        _sender.Send(
                Arg.Any<AssignRoleCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result.Success()));

        var result = await CreateController().AssignRole(
            userId,
            new AssignRoleRequestDto(roleId),
            CancellationToken.None);

        var actionResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(200, actionResult.StatusCode);

        await _sender.Received(1).Send(
            Arg.Is<AssignRoleCommand>(command =>
                command.UserId == userId &&
                command.RoleId == roleId &&
                command.AssignedBy == assignedBy &&
                command.IsSuperAdmin),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AssignRole_ShouldReturnForbidden_WhenSuperAdminAssignmentIsUnauthorized()
    {
        _currentUser.UserId.Returns(Guid.NewGuid());
        _currentUser.IsSuperAdmin.Returns(false);

        _sender.Send(
                Arg.Any<AssignRoleCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result.Failure(
                        RoleErrors.UnauthorizedSuperAdminAssignment)));

        var result = await CreateController().AssignRole(
            Guid.NewGuid(),
            new AssignRoleRequestDto(Guid.NewGuid()),
            CancellationToken.None);

        var actionResult = Assert.IsType<ObjectResult>(result);

        Assert.Equal(
            StatusCodes.Status403Forbidden,
            actionResult.StatusCode);
    }

    [Fact]
    public async Task AssignRole_ShouldReturnNotFound_WhenUserDoesNotExist()
    {
        _currentUser.UserId.Returns(Guid.NewGuid());

        _sender.Send(
                Arg.Any<AssignRoleCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result.Failure(
                        UserErrors.NotFound)));

        var result = await CreateController().AssignRole(
            Guid.NewGuid(),
            new AssignRoleRequestDto(Guid.NewGuid()),
            CancellationToken.None);

        var actionResult = Assert.IsType<NotFoundObjectResult>(result);

        Assert.Equal(404, actionResult.StatusCode);
    }
}