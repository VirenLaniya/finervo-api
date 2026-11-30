using Finervo.Application.Features.Auth.Commands.ResendVerification;
using Finervo.Core.Interfaces.Persistence;
using Finervo.Core.Interfaces.Repositories;
using Finervo.UnitTests.Testing.Builders;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.UnitTests.Application.Features.Auth.Commands.ResendVerification;

public sealed class ResendVerificationCommandHandlerTests
{
    [Fact]
    public async Task Handle_ShouldSucceed_WhenUserDoesNotExist()
    {
        var users = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        users.GetUserByEmailAsync(
                "missing@example.com",
                Arg.Any<CancellationToken>())
            .Returns((Finervo.Core.Entities.User?)null);

        var handler = new ResendVerificationCommandHandler(
            users,
            unitOfWork);

        var result = await handler.Handle(
            new ResendVerificationCommand("missing@example.com"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);

        users.DidNotReceive()
            .Update(Arg.Any<Finervo.Core.Entities.User>());

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldSucceedWithoutUpdating_WhenEmailIsAlreadyVerified()
    {
        var users = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = new UserBuilder()
            .AsVerified()
            .Build();

        users.GetUserByEmailAsync(
                user.Email,
                Arg.Any<CancellationToken>())
            .Returns(user);

        var handler = new ResendVerificationCommandHandler(
            users,
            unitOfWork);

        var result = await handler.Handle(
            new ResendVerificationCommand(user.Email),
            CancellationToken.None);

        Assert.True(result.IsSuccess);

        users.DidNotReceive().Update(user);
        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldGenerateNewVerificationToken_WhenEmailIsNotVerified()
    {
        var users = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = new UserBuilder().Build();
        var originalToken = user.EmailVerificationToken;

        users.GetUserByEmailAsync(
                user.Email,
                Arg.Any<CancellationToken>())
            .Returns(user);

        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1);

        var handler = new ResendVerificationCommandHandler(
            users,
            unitOfWork);

        var result = await handler.Handle(
            new ResendVerificationCommand(user.Email),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(user.EmailVerificationToken);
        Assert.NotEqual(originalToken, user.EmailVerificationToken);

        users.Received(1).Update(user);

        await unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
