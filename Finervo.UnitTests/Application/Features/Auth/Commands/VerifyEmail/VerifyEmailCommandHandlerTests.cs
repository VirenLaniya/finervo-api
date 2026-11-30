using Finervo.Application.Features.Auth.Commands.VerifyEmail;
using Finervo.Core.Errors;
using Finervo.Core.Interfaces.Persistence;
using Finervo.Core.Interfaces.Repositories;
using Finervo.UnitTests.Testing.Builders;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.UnitTests.Application.Features.Auth.Commands.VerifyEmail;

public sealed class VerifyEmailCommandHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenUserDoesNotExist()
    {
        var users = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var userId = Guid.NewGuid();

        users.GetByIdAsync(userId, Arg.Any<CancellationToken>())
            .Returns((Finervo.Core.Entities.User?)null);

        var handler = new VerifyEmailCommandHandler(
            users,
            unitOfWork);

        var result = await handler.Handle(
            new VerifyEmailCommand(userId, "verification-token"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UserErrors.NotFound.Code,
            result.Error.Code);

        users.DidNotReceive()
            .Update(Arg.Any<Finervo.Core.Entities.User>());

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnInvalidVerificationToken_WhenTokenIsInvalid()
    {
        var users = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = new UserBuilder().Build();

        users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>())
            .Returns(user);

        var handler = new VerifyEmailCommandHandler(
            users,
            unitOfWork);

        var result = await handler.Handle(
            new VerifyEmailCommand(user.Id, "invalid-token"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UserErrors.InvalidVerificationToken.Code,
            result.Error.Code);

        Assert.False(user.IsEmailVerified);

        users.DidNotReceive().Update(user);
        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnEmailAlreadyVerified_WhenUserIsAlreadyVerified()
    {
        var users = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = new UserBuilder()
            .AsVerified()
            .Build();

        users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>())
            .Returns(user);

        var handler = new VerifyEmailCommandHandler(
            users,
            unitOfWork);

        var result = await handler.Handle(
            new VerifyEmailCommand(user.Id, "any-token"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UserErrors.EmailAlreadyVerified.Code,
            result.Error.Code);

        users.DidNotReceive().Update(user);
        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldVerifyEmail_WhenTokenIsValid()
    {
        var users = Substitute.For<IUserRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var user = new UserBuilder().Build();
        var verificationToken = user.EmailVerificationToken!;

        users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>())
            .Returns(user);

        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1);

        var handler = new VerifyEmailCommandHandler(
            users,
            unitOfWork);

        var result = await handler.Handle(
            new VerifyEmailCommand(user.Id, verificationToken),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(user.IsEmailVerified);
        Assert.Null(user.EmailVerificationToken);
        Assert.Null(user.EmailVerificationTokenExpiry);

        users.Received(1).Update(user);

        await unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
