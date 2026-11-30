using Finervo.Core.Entities;
using Finervo.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.IntegrationTests.Infrastructure.Persistence.Configurations;

public sealed class RoleConfigurationTests : IDisposable
{
    private readonly ApplicationDbContext _context;

    public RoleConfigurationTests()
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

        Assert.NotNull(model.FindEntityType(typeof(Role)));
    }

    [Fact]
    public void Role_ShouldMapToRolesTable()
    {
        var entityType = _context.Model.FindEntityType(typeof(Role));

        Assert.NotNull(entityType);
        Assert.Equal("roles", entityType.GetTableName());
    }

    [Fact]
    public void Role_ShouldHaveIdAsPrimaryKey()
    {
        var entityType = _context.Model.FindEntityType(typeof(Role));
        var primaryKey = entityType!.FindPrimaryKey();

        Assert.NotNull(primaryKey);
        Assert.Single(primaryKey.Properties);
        Assert.Equal(nameof(Role.Id), primaryKey.Properties[0].Name);
    }

    [Fact]
    public void Role_ShouldHaveConfiguredColumnNames()
    {
        var entityType = _context.Model.FindEntityType(typeof(Role))!;

        Assert.Equal("id", GetColumnName(entityType, nameof(Role.Id)));
        Assert.Equal("name", GetColumnName(entityType, nameof(Role.Name)));
        Assert.Equal(
            "description",
            GetColumnName(entityType, nameof(Role.Description)));
        Assert.Equal(
            "is_active",
            GetColumnName(entityType, nameof(Role.IsActive)));
        Assert.Equal(
            "is_system",
            GetColumnName(entityType, nameof(Role.IsSystem)));
        Assert.Equal(
            "created_at",
            GetColumnName(entityType, nameof(Role.CreatedAt)));
        Assert.Equal(
            "last_updated",
            GetColumnName(entityType, nameof(Role.LastUpdatedAt)));
    }

    [Fact]
    public void Role_ShouldHaveConfiguredPropertyLengths()
    {
        var entityType = _context.Model.FindEntityType(typeof(Role))!;

        Assert.Equal(50, entityType.FindProperty(nameof(Role.Name))!.GetMaxLength());
        Assert.Equal(
            250,
            entityType.FindProperty(nameof(Role.Description))!.GetMaxLength());
    }

    [Fact]
    public void Role_ShouldHaveUniqueNameIndex()
    {
        var entityType = _context.Model.FindEntityType(typeof(Role))!;

        var index = entityType
            .GetIndexes()
            .Single(index =>
                index.Properties.Count == 1 &&
                index.Properties[0].Name == nameof(Role.Name));

        Assert.True(index.IsUnique);
        Assert.Equal("uq_roles_name", index.GetDatabaseName());
    }

    [Fact]
    public void Role_ShouldHaveUuidIdColumn()
    {
        var entityType = _context.Model.FindEntityType(typeof(Role))!;
        var property = entityType.FindProperty(nameof(Role.Id))!;

        var configuredColumnType =
            property.FindAnnotation(RelationalAnnotationNames.ColumnType)?.Value;

        Assert.Equal("uuid", configuredColumnType);
        Assert.Equal(ValueGenerated.Never, property.ValueGenerated);
    }

    [Fact]
    public void Role_ShouldHaveRequiredProperties()
    {
        var entityType = _context.Model.FindEntityType(typeof(Role))!;

        var entityTypeProperties = entityType.GetProperties();

        Assert.False(entityType.FindProperty(nameof(Role.Name))!.IsNullable);
        Assert.False(entityType.FindProperty(nameof(Role.Description))!.IsNullable);
        Assert.False(entityType.FindProperty(nameof(Role.IsActive))!.IsNullable);
        Assert.False(entityType.FindProperty(nameof(Role.IsSystem))!.IsNullable);
        Assert.False(entityType.FindProperty(nameof(Role.CreatedAt))!.IsNullable);
        Assert.False(entityType.FindProperty(nameof(Role.LastUpdatedAt))!.IsNullable);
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
