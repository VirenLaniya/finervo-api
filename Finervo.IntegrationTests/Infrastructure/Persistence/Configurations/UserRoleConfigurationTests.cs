using Finervo.Core.Entities;
using Finervo.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.IntegrationTests.Infrastructure.Persistence.Configurations;

public sealed class UserRoleConfigurationTests : IDisposable
{
    private readonly ApplicationDbContext _context;

    public UserRoleConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
    }

    [Fact]
    public void Model_ShouldContainConfiguredEntities()
    {
        var model = _context.Model;

        Assert.NotNull(model.FindEntityType(typeof(UserRole)));
    }

    [Fact]
    public void UserRole_ShouldMapToUserRolesTable()
    {
        var entityType = _context.Model.FindEntityType(typeof(UserRole));

        Assert.NotNull(entityType);
        Assert.Equal("user_roles", entityType.GetTableName());
    }

    [Fact]
    public void UserRole_ShouldHaveCompositePrimaryKey()
    {
        var entityType = _context.Model.FindEntityType(typeof(UserRole));
        var primaryKey = entityType!.FindPrimaryKey();

        Assert.NotNull(primaryKey);
        Assert.Equal(2, primaryKey.Properties.Count);
        Assert.Equal(nameof(UserRole.UserId), primaryKey.Properties[0].Name);
        Assert.Equal(nameof(UserRole.RoleId), primaryKey.Properties[1].Name);
    }

    [Fact]
    public void UserRole_ShouldHaveConfiguredColumnNames()
    {
        var entityType = _context.Model.FindEntityType(typeof(UserRole))!;

        Assert.Equal(
            "user_id",
            GetColumnName(entityType, nameof(UserRole.UserId)));
        Assert.Equal(
            "role_id",
            GetColumnName(entityType, nameof(UserRole.RoleId)));
        Assert.Equal(
            "assigned_by",
            GetColumnName(entityType, nameof(UserRole.AssignedBy)));
        Assert.Equal(
            "assigned_at",
            GetColumnName(entityType, nameof(UserRole.AssignedAt)));
    }

    [Fact]
    public void UserRole_ShouldHaveUserRelationshipWithCascadeDelete()
    {
        var entityType = _context.Model.FindEntityType(typeof(UserRole))!;

        var foreignKey = entityType
            .GetForeignKeys()
            .Single(foreignKey =>
                foreignKey.PrincipalEntityType.ClrType == typeof(User));

        Assert.Equal(
            nameof(UserRole.UserId),
            foreignKey.Properties.Single().Name);

        Assert.Equal(DeleteBehavior.Cascade, foreignKey.DeleteBehavior);
    }

    [Fact]
    public void UserRole_ShouldHaveRoleRelationshipWithRestrictDelete()
    {
        var entityType = _context.Model.FindEntityType(typeof(UserRole))!;

        var foreignKey = entityType
            .GetForeignKeys()
            .Single(foreignKey =>
                foreignKey.PrincipalEntityType.ClrType == typeof(Role));

        Assert.Equal(
            nameof(UserRole.RoleId),
            foreignKey.Properties.Single().Name);

        Assert.Equal(DeleteBehavior.Restrict, foreignKey.DeleteBehavior);
    }

    private static string? GetColumnName(
        IEntityType entityType,
        string propertyName)
    {
        var property = entityType.FindProperty(propertyName);

        Assert.NotNull(property);

        var tableIdentifier = StoreObjectIdentifier.Table(
            entityType.GetTableName()!,
            entityType.GetSchema());

        return property.GetColumnName(tableIdentifier);
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
