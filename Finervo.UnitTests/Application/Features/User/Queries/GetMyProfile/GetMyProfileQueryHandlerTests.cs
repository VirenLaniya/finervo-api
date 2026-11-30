using Finervo.Application.Features.User.Queries.GetMyProfile;
using Finervo.Core.Errors;
using Finervo.Core.Interfaces.Repositories;
using Finervo.UnitTests.Testing.Builders;
using NSubstitute;

namespace Finervo.UnitTests.Application.Features.User.Queries.GetMyProfile;

public sealed class GetMyProfileQueryHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenUserDoesNotExist()
    {
        var users = Substitute.For<IUserRepository>();
        var userId = Guid.NewGuid();

        users.GetByIdAsync(
                userId,
                Arg.Any<CancellationToken>())
            .Returns((Finervo.Core.Entities.User?)null);

        var handler = new GetMyProfileQueryHandler(users);

        var result = await handler.Handle(
            new GetMyProfileQuery(userId),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UserErrors.NotFound.Code,
            result.Error.Code);
        Assert.Null(result.Data);
    }

    [Fact]
    public async Task Handle_ShouldReturnMappedProfile_WhenUserExists()
    {
        var users = Substitute.For<IUserRepository>();

        var user = new UserBuilder()
            .AsVerified()
            .Build();

        users.GetByIdAsync(
                user.Id,
                Arg.Any<CancellationToken>())
            .Returns(user);

        var handler = new GetMyProfileQueryHandler(users);

        var result = await handler.Handle(
            new GetMyProfileQuery(user.Id),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);

        Assert.Equal(user.Id, result.Data!.Id);
        Assert.Equal(user.FirstName, result.Data.FirstName);
        Assert.Equal(user.LastName, result.Data.LastName);
        Assert.Equal(user.Email, result.Data.Email);
        Assert.Equal(user.UserName, result.Data.UserName);
        Assert.Equal(user.CreatedAt, result.Data.CreatedAt);
        Assert.Equal(user.LastUpdatedAt, result.Data.LastUpdatedAt);
    }

    [Fact]
    public async Task Handle_ShouldForwardCancellationToken()
    {
        var users = Substitute.For<IUserRepository>();
        var cancellationToken = new CancellationTokenSource().Token;

        var user = new UserBuilder().Build();

        users.GetByIdAsync(
                user.Id,
                cancellationToken)
            .Returns(user);

        var handler = new GetMyProfileQueryHandler(users);

        var result = await handler.Handle(
            new GetMyProfileQuery(user.Id),
            cancellationToken);

        Assert.True(result.IsSuccess);

        await users.Received(1)
            .GetByIdAsync(user.Id, cancellationToken);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenRepositoryThrows()
    {
        var users = Substitute.For<IUserRepository>();

        users.GetByIdAsync(
                Arg.Any<Guid>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromException<Finervo.Core.Entities.User?>(
                    new InvalidOperationException(
                        "Database unavailable")));

        var handler = new GetMyProfileQueryHandler(users);

        var result = await handler.Handle(
            new GetMyProfileQuery(Guid.NewGuid()),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "User.UnableToFetchUser",
            result.Error.Code);
        Assert.Equal(
            "Database unavailable",
            result.Error.Message);
        Assert.Null(result.Data);
    }
}