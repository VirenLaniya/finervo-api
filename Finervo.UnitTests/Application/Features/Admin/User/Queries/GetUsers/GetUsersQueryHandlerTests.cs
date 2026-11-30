using Finervo.Application.Features.Admin.User.Queries.GetUsers;
using Finervo.Core.Interfaces.Repositories;
using Finervo.UnitTests.Testing.Builders;
using NSubstitute;

namespace Finervo.UnitTests.Application.Features.Admin.User.Queries.GetUsers;

public sealed class GetUsersQueryHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnMappedUsers_WhenUsersExist()
    {
        var users = Substitute.For<IUserRepository>();

        var firstUser = new UserBuilder()
            .WithFirstName("John")
            .WithLastName("Doe")
            .WithEmail("john.doe@example.com")
            .WithUserName("johndoe")
            .AsVerified()
            .Build();

        var secondUser = new UserBuilder()
            .WithFirstName("Jane")
            .WithLastName("Smith")
            .WithEmail("jane.smith@example.com")
            .WithUserName("janesmith")
            .AsVerified()
            .Build();

        var expectedUsers = new[]
        {
            firstUser,
            secondUser
        };

        users.GetAllAsync()
            .Returns(
                Task.FromResult<
                    IEnumerable<Finervo.Core.Entities.User>>(
                    expectedUsers));

        var handler = new GetUsersQueryHandler(users);

        var result = await handler.Handle(
            new GetUsersQuery(),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);

        var response = result.Data!.ToList();

        Assert.Equal(2, response.Count);

        Assert.Equal(firstUser.Id, response[0].Id);
        Assert.Equal(firstUser.FirstName, response[0].FirstName);
        Assert.Equal(firstUser.LastName, response[0].LastName);
        Assert.Equal(firstUser.Email, response[0].Email);
        Assert.Equal(firstUser.UserName, response[0].UserName);
        Assert.Equal(firstUser.CreatedAt, response[0].CreatedAt);
        Assert.Equal(firstUser.LastUpdatedAt, response[0].LastUpdatedAt);

        Assert.Equal(secondUser.Id, response[1].Id);
        Assert.Equal(secondUser.FirstName, response[1].FirstName);
        Assert.Equal(secondUser.LastName, response[1].LastName);
        Assert.Equal(secondUser.Email, response[1].Email);
        Assert.Equal(secondUser.UserName, response[1].UserName);
        Assert.Equal(secondUser.CreatedAt, response[1].CreatedAt);
        Assert.Equal(secondUser.LastUpdatedAt, response[1].LastUpdatedAt);
    }

    [Fact]
    public async Task Handle_ShouldReturnEmptyCollection_WhenNoUsersExist()
    {
        var users = Substitute.For<IUserRepository>();

        users.GetAllAsync()
            .Returns(
                Task.FromResult<
                    IEnumerable<Finervo.Core.Entities.User>>(
                    Array.Empty<Finervo.Core.Entities.User>()));

        var handler = new GetUsersQueryHandler(users);

        var result = await handler.Handle(
            new GetUsersQuery(),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Empty(result.Data!);

        await users.Received(1).GetAllAsync();
    }

    [Fact]
    public async Task Handle_ShouldReturnUsersInRepositoryOrder()
    {
        var users = Substitute.For<IUserRepository>();

        var firstUser = new UserBuilder()
            .WithUserName("firstuser")
            .Build();

        var secondUser = new UserBuilder()
            .WithUserName("seconduser")
            .Build();

        users.GetAllAsync()
            .Returns(
                Task.FromResult<
                    IEnumerable<Finervo.Core.Entities.User>>(
                    new[]
                    {
                        firstUser,
                        secondUser
                    }));

        var handler = new GetUsersQueryHandler(users);

        var result = await handler.Handle(
            new GetUsersQuery(),
            CancellationToken.None);

        var response = result.Data!.ToList();

        Assert.Equal(firstUser.Id, response[0].Id);
        Assert.Equal(secondUser.Id, response[1].Id);
    }

    [Fact]
    public async Task Handle_ShouldCallRepositoryWithoutExplicitCancellationToken()
    {
        var users = Substitute.For<IUserRepository>();

        users.GetAllAsync()
            .Returns(
                Task.FromResult<
                    IEnumerable<Finervo.Core.Entities.User>>(
                    Array.Empty<Finervo.Core.Entities.User>()));

        var handler = new GetUsersQueryHandler(users);

        var result = await handler.Handle(
            new GetUsersQuery(),
            new CancellationTokenSource().Token);

        Assert.True(result.IsSuccess);

        // The current handler calls GetAllAsync() without passing
        // its cancellationToken parameter.
        await users.Received(1).GetAllAsync();
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenRepositoryThrows()
    {
        var users = Substitute.For<IUserRepository>();

        users.GetAllAsync()
            .Returns(
                Task.FromException<
                    IEnumerable<Finervo.Core.Entities.User>>(
                    new InvalidOperationException(
                        "Database unavailable")));

        var handler = new GetUsersQueryHandler(users);

        var result = await handler.Handle(
            new GetUsersQuery(),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "User.UnableToFetchUsers",
            result.Error.Code);
        Assert.Equal(
            "Database unavailable",
            result.Error.Message);
    }
}