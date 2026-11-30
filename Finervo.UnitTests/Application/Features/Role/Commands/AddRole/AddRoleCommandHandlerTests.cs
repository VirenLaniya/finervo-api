using Finervo.Application.Features.Role.Commands.AddRole;
using Finervo.Core.Errors;
using Finervo.Core.Interfaces.Persistence;
using Finervo.Core.Interfaces.Repositories;
using NSubstitute;
using Role = Finervo.Core.Entities.Role;

namespace Finervo.UnitTests.Application.Features.Role.Commands.AddRole;

public sealed class AddRoleCommandHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnAlreadyExists_WhenRoleNameIsAlreadyRegistered()
    {
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        roles.ExistsByNameAsync(
                "Admin",
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>())
            .Returns(true);

        var handler = new AddRoleCommandHandler(
            roles,
            unitOfWork);

        var result = await handler.Handle(
            new AddRoleCommand("Admin", "Administrator role"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            RoleErrors.AlreadyExists.Code,
            result.Error.Code);

        roles.DidNotReceive().Add(Arg.Any<Finervo.Core.Entities.Role>());

        await unitOfWork.DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldCreateRole_WhenNameIsUnique()
    {
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        roles.ExistsByNameAsync(
                Arg.Any<string>(),
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>())
            .Returns(false);

        unitOfWork
            .SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1);

        var handler = new AddRoleCommandHandler(
            roles,
            unitOfWork);

        var result = await handler.Handle(
            new AddRoleCommand(
                "Auditor",
                "Can view audit information"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Data!.Id);
        Assert.Equal("Auditor", result.Data.Name);
        Assert.Equal(
            "Can view audit information",
            result.Data.Description);
        Assert.True(result.Data.IsActive);

        roles.Received(1).Add(
            Arg.Is<Finervo.Core.Entities.Role>(role =>
                role.Name == "Auditor" &&
                role.Description == "Can view audit information" &&
                role.IsActive &&
                !role.IsSystem));

        await unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenRepositoryThrows()
    {
        var roles = Substitute.For<IRoleRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        roles.ExistsByNameAsync(
                Arg.Any<string>(),
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>())
            .Returns(
                Task.FromException<bool>(
                    new InvalidOperationException("Database unavailable")));

        var handler = new AddRoleCommandHandler(
            roles,
            unitOfWork);

        var result = await handler.Handle(
            new AddRoleCommand("Auditor", "Audit role"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "Role.UnableToSaveNewRole",
            result.Error.Code);
        Assert.Equal(
            "Database unavailable",
            result.Error.Message);
    }
}