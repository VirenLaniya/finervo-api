using Finervo.Application.Features.Role.Queries.GetRoles;
using Finervo.Core.Interfaces.Repositories;
using NSubstitute;

namespace Finervo.UnitTests.Application.Features.Role.Queries.GetRoles;

public sealed class GetRolesQueryHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnMappedRoles_WhenRolesExist()
    {
        var roles = Substitute.For<IRoleRepository>();

        var firstRole = new Finervo.Core.Entities.Role(
            Guid.NewGuid(),
            "Admin",
            "Administrator role",
            isSystem: true);

        var secondRole = new Finervo.Core.Entities.Role(
            Guid.NewGuid(),
            "Auditor",
            "Audit role",
            isSystem: false);

        var expectedRoles = new[] { firstRole, secondRole };

        roles.GetAllAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IEnumerable<Finervo.Core.Entities.Role>>(expectedRoles));

        var handler = new GetRolesQueryHandler(roles);

        var result = await handler.Handle(
            new GetRolesQuery(),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);

        var response = result.Data!.ToList();

        Assert.Equal(2, response.Count);

        Assert.Equal(firstRole.Id, response[0].Id);
        Assert.Equal(firstRole.Name, response[0].Name);
        Assert.Equal(firstRole.Description, response[0].Description);
        Assert.Equal(firstRole.IsActive, response[0].IsActive);
        Assert.Equal(firstRole.LastUpdatedAt, response[0].LastUpdatedAt);

        Assert.Equal(secondRole.Id, response[1].Id);
        Assert.Equal(secondRole.Name, response[1].Name);
        Assert.Equal(secondRole.Description, response[1].Description);
        Assert.Equal(secondRole.IsActive, response[1].IsActive);
        Assert.Equal(secondRole.LastUpdatedAt, response[1].LastUpdatedAt);
    }

    [Fact]
    public async Task Handle_ShouldReturnEmptyCollection_WhenNoRolesExist()
    {
        var roles = Substitute.For<IRoleRepository>();

        roles.GetAllAsync(Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult<IEnumerable<Finervo.Core.Entities.Role>>(
                    Array.Empty<Finervo.Core.Entities.Role>()));

        var handler = new GetRolesQueryHandler(roles);

        var result = await handler.Handle(
            new GetRolesQuery(),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Empty(result.Data!);

        await roles.Received(1)
            .GetAllAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldForwardCancellationToken()
    {
        var roles = Substitute.For<IRoleRepository>();
        var cancellationToken = new CancellationTokenSource().Token;

        roles.GetAllAsync(cancellationToken)
            .Returns(
                Task.FromResult<IEnumerable<Finervo.Core.Entities.Role>>(
                    Array.Empty<Finervo.Core.Entities.Role>()));

        var handler = new GetRolesQueryHandler(roles);

        var result = await handler.Handle(
            new GetRolesQuery(),
            cancellationToken);

        Assert.True(result.IsSuccess);

        await roles.Received(1)
            .GetAllAsync(cancellationToken);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenRepositoryThrows()
    {
        var roles = Substitute.For<IRoleRepository>();

        roles.GetAllAsync(Arg.Any<CancellationToken>())
            .Returns(
                Task.FromException<IEnumerable<Finervo.Core.Entities.Role>>(
                    new InvalidOperationException(
                        "Database unavailable")));

        var handler = new GetRolesQueryHandler(roles);

        var result = await handler.Handle(
            new GetRolesQuery(),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "Role.UnableToFetchRoles",
            result.Error.Code);
        Assert.Equal(
            "Database unavailable",
            result.Error.Message);
        Assert.Null(result.Data);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenRepositoryIsCancelled()
    {
        var roles = Substitute.For<IRoleRepository>();

        roles.GetAllAsync(Arg.Any<CancellationToken>())
            .Returns(
                Task.FromException<IEnumerable<Finervo.Core.Entities.Role>>(
                    new OperationCanceledException(
                        "Operation was cancelled")));

        var handler = new GetRolesQueryHandler(roles);

        var result = await handler.Handle(
            new GetRolesQuery(),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "Role.UnableToFetchRoles",
            result.Error.Code);
        Assert.Equal(
            "Operation was cancelled",
            result.Error.Message);
    }
}