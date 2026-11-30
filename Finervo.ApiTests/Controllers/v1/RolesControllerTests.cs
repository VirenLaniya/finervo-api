using Finervo.API.Controllers.v1;
using Finervo.Application.Common.Interfaces;
using Finervo.Application.Features.Role.Commands.AddRole;
using Finervo.Application.Features.Role.Commands.DeleteRole;
using Finervo.Application.Features.Role.Commands.UpdateRole;
using Finervo.Application.Features.Role.Queries.GetRoles;
using Finervo.Contracts.Requests.Role;
using Finervo.Contracts.Responses.Role;
using Finervo.Core.Errors;
using Finervo.Core.Primitives;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Finervo.ApiTests.Controllers.v1;

public sealed class RolesControllerTests
{
    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly ICurrentUserService _currentUser =
        Substitute.For<ICurrentUserService>();

    private RolesController CreateController()
    {
        return new RolesController(
            _sender,
            _currentUser);
    }

    [Fact]
    public async Task GetRoles_ShouldSendGetRolesQuery()
    {
        var roles = new[]
        {
            new RoleResponseDto(
                Guid.NewGuid(),
                "Admin",
                "Administrator role",
                true,
                DateTime.UtcNow)
        };

        _sender.Send(
                Arg.Any<GetRolesQuery>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<IEnumerable<RoleResponseDto>>.Success(roles)));

        var result = await CreateController().GetRoles(
            CancellationToken.None);

        var actionResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(200, actionResult.StatusCode);

        await _sender.Received(1).Send(
            Arg.Any<GetRolesQuery>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetRoles_ShouldReturnBadRequest_WhenQueryFails()
    {
        _sender.Send(
                Arg.Any<GetRolesQuery>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<IEnumerable<RoleResponseDto>>.Failure(
                        Error.BadRequest(
                            "Role.UnableToFetchRoles",
                            "Unable to fetch roles"))));

        var result = await CreateController().GetRoles(
            CancellationToken.None);

        var actionResult = Assert.IsType<BadRequestObjectResult>(result);

        Assert.Equal(400, actionResult.StatusCode);
    }

    [Fact]
    public async Task AddRole_ShouldMapRequestToCommand()
    {
        var request = new AddRoleRequestDto(
            "Auditor",
            "Can view audit information");

        var response = new RoleResponseDto(
            Guid.NewGuid(),
            request.Name,
            request.Description,
            true,
            DateTime.UtcNow);

        _sender.Send(
                Arg.Any<AddRoleCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<RoleResponseDto>.Success(response)));

        var result = await CreateController().AddRole(
            request,
            CancellationToken.None);

        var actionResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(200, actionResult.StatusCode);

        await _sender.Received(1).Send(
            Arg.Is<AddRoleCommand>(command =>
                command.Name == request.Name &&
                command.Description == request.Description),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddRole_ShouldReturnConflict_WhenRoleAlreadyExists()
    {
        _sender.Send(
                Arg.Any<AddRoleCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<RoleResponseDto>.Failure(
                        RoleErrors.AlreadyExists)));

        var result = await CreateController().AddRole(
            new AddRoleRequestDto(
                "Admin",
                "Administrator role"),
            CancellationToken.None);

        var actionResult = Assert.IsType<ConflictObjectResult>(result);

        Assert.Equal(409, actionResult.StatusCode);
    }

    [Fact]
    public async Task UpdateRole_ShouldMapRouteIdAndRequest()
    {
        var roleId = Guid.NewGuid();

        var request = new UpdateRoleRequestDto(
            "Updated role description",
            IsActive: false);

        _sender.Send(
                Arg.Any<UpdateRoleCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<bool>.Success(true)));

        var result = await CreateController().UpdateRole(
            roleId,
            request,
            CancellationToken.None);

        var actionResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(200, actionResult.StatusCode);

        await _sender.Received(1).Send(
            Arg.Is<UpdateRoleCommand>(command =>
                command.Id == roleId &&
                command.Description == request.Description &&
                command.IsActive == request.IsActive),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateRole_ShouldReturnNotFound_WhenRoleDoesNotExist()
    {
        _sender.Send(
                Arg.Any<UpdateRoleCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<bool>.Failure(
                        RoleErrors.NotFound)));

        var result = await CreateController().UpdateRole(
            Guid.NewGuid(),
            new UpdateRoleRequestDto(
                "Updated description",
                true),
            CancellationToken.None);

        var actionResult = Assert.IsType<NotFoundObjectResult>(result);

        Assert.Equal(404, actionResult.StatusCode);
    }

    [Fact]
    public async Task UpdateRole_ShouldReturnConflict_WhenRoleNameAlreadyExists()
    {
        _sender.Send(
                Arg.Any<UpdateRoleCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<bool>.Failure(
                        RoleErrors.AlreadyExists)));

        var result = await CreateController().UpdateRole(
            Guid.NewGuid(),
            new UpdateRoleRequestDto(
                "Updated description",
                true),
            CancellationToken.None);

        var actionResult = Assert.IsType<ConflictObjectResult>(result);

        Assert.Equal(409, actionResult.StatusCode);
    }

    [Fact]
    public async Task DeleteRole_ShouldMapRouteIdToCommand()
    {
        var roleId = Guid.NewGuid();

        var response = new RoleDeleteResponseDto(
            roleId,
            "Auditor");

        _sender.Send(
                Arg.Any<DeleteRoleCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<RoleDeleteResponseDto>.Success(response)));

        var result = await CreateController().DeleteRole(
            roleId,
            CancellationToken.None);

        var actionResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(200, actionResult.StatusCode);

        await _sender.Received(1).Send(
            Arg.Is<DeleteRoleCommand>(command =>
                command.Id == roleId),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteRole_ShouldReturnNotFound_WhenRoleDoesNotExist()
    {
        _sender.Send(
                Arg.Any<DeleteRoleCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<RoleDeleteResponseDto>.Failure(
                        RoleErrors.NotFound)));

        var result = await CreateController().DeleteRole(
            Guid.NewGuid(),
            CancellationToken.None);

        var actionResult = Assert.IsType<NotFoundObjectResult>(result);

        Assert.Equal(404, actionResult.StatusCode);
    }

    [Fact]
    public async Task DeleteRole_ShouldReturnBadRequest_WhenRoleCannotBeDeleted()
    {
        _sender.Send(
                Arg.Any<DeleteRoleCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(
                    Result<RoleDeleteResponseDto>.Failure(
                        RoleErrors.CannotDeleteSystemRole)));

        var result = await CreateController().DeleteRole(
            Guid.NewGuid(),
            CancellationToken.None);

        var actionResult = Assert.IsType<BadRequestObjectResult>(result);

        Assert.Equal(400, actionResult.StatusCode);
    }

    [Fact]
    public async Task Actions_ShouldForwardCancellationToken()
    {
        var cancellationToken = new CancellationTokenSource().Token;

        _sender.Send(
                Arg.Any<GetRolesQuery>(),
                cancellationToken)
            .Returns(
                Task.FromResult(
                    Result<IEnumerable<RoleResponseDto>>.Success(
                        Array.Empty<RoleResponseDto>())));

        var result = await CreateController().GetRoles(
            cancellationToken);

        Assert.IsType<OkObjectResult>(result);

        await _sender.Received(1).Send(
            Arg.Any<GetRolesQuery>(),
            cancellationToken);
    }
}