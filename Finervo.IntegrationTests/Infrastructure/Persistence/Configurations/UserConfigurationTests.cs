using Finervo.Core.Entities;
using Finervo.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.IntegrationTests.Infrastructure.Persistence.Configurations;

public sealed class UserConfigurationTests : IDisposable
{
    private readonly ApplicationDbContext _context;

    public UserConfigurationTests()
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

        Assert.NotNull(model.FindEntityType(typeof(User)));
    }

    [Fact]
    public void User_ShouldMapToUsersTable()
    {
        var entityType = _context.Model.FindEntityType(typeof(User));

        Assert.NotNull(entityType);
        Assert.Equal("users", entityType.GetTableName());
    }

    [Fact]
    public void User_ShouldHaveIdAsPrimaryKey()
    {
        var entityType = _context.Model.FindEntityType(typeof(User));
        var primaryKey = entityType!.FindPrimaryKey();

        Assert.NotNull(primaryKey);
        Assert.Single(primaryKey.Properties);
        Assert.Equal(nameof(User.Id), primaryKey.Properties[0].Name);
    }

    [Fact]
    public void User_ShouldHaveConfiguredColumnNames()
    {
        var entityType = _context.Model.FindEntityType(typeof(User))!;

        Assert.Equal("id", GetColumnName(entityType, nameof(User.Id)));
        Assert.Equal("first_name", GetColumnName(entityType, nameof(User.FirstName)));
        Assert.Equal("last_name", GetColumnName(entityType, nameof(User.LastName)));
        Assert.Equal("username", GetColumnName(entityType, nameof(User.UserName)));
        Assert.Equal("email", GetColumnName(entityType, nameof(User.Email)));
        Assert.Equal("password", GetColumnName(entityType, nameof(User.Password)));
        Assert.Equal("created_at", GetColumnName(entityType, nameof(User.CreatedAt)));
        Assert.Equal("last_updated", GetColumnName(entityType, nameof(User.LastUpdatedAt)));
        Assert.Equal(
            "refresh_token",
            GetColumnName(entityType, nameof(User.RefreshToken)));
        Assert.Equal(
            "refresh_token_expiry",
            GetColumnName(entityType, nameof(User.RefreshTokenExpiryTime)));
        Assert.Equal(
            "is_email_verified",
            GetColumnName(entityType, nameof(User.IsEmailVerified)));
        Assert.Equal(
            "email_verification_token",
            GetColumnName(entityType, nameof(User.EmailVerificationToken)));
        Assert.Equal(
            "email_verification_token_expiry",
            GetColumnName(entityType, nameof(User.EmailVerificationTokenExpiry)));
    }

    [Fact]
    public void User_ShouldHaveConfiguredPropertyLengths()
    {
        var entityType = _context.Model.FindEntityType(typeof(User))!;

        Assert.Equal(20, entityType.FindProperty(nameof(User.FirstName))!.GetMaxLength());
        Assert.Equal(20, entityType.FindProperty(nameof(User.LastName))!.GetMaxLength());
        Assert.Equal(40, entityType.FindProperty(nameof(User.UserName))!.GetMaxLength());
        Assert.Equal(256, entityType.FindProperty(nameof(User.Email))!.GetMaxLength());
        Assert.Equal(255, entityType.FindProperty(nameof(User.Password))!.GetMaxLength());
        Assert.Equal(512, entityType.FindProperty(nameof(User.RefreshToken))!.GetMaxLength());
        Assert.Equal(
            128,
            entityType.FindProperty(nameof(User.EmailVerificationToken))!.GetMaxLength());
    }

    [Fact]
    public void User_ShouldHaveUniqueEmailIndex()
    {
        var entityType = _context.Model.FindEntityType(typeof(User))!;

        var index = entityType
            .GetIndexes()
            .Single(index =>
                index.Properties.Count == 1 &&
                index.Properties[0].Name == nameof(User.Email));

        Assert.True(index.IsUnique);
        Assert.Equal("un_users_email", index.GetDatabaseName());
    }

    [Fact]
    public void User_ShouldHaveUniqueUsernameIndex()
    {
        var entityType = _context.Model.FindEntityType(typeof(User))!;

        var index = entityType
            .GetIndexes()
            .Single(index =>
                index.Properties.Count == 1 &&
                index.Properties[0].Name == nameof(User.UserName));

        Assert.True(index.IsUnique);
        Assert.Equal("un_users_username", index.GetDatabaseName());
    }

    [Fact]
    public void User_ShouldHaveUuidIdColumn()
    {
        var entityType = _context.Model.FindEntityType(typeof(User))!;
        var property = entityType.FindProperty(nameof(User.Id))!;

        var configuredColumnType =
            property.FindAnnotation(RelationalAnnotationNames.ColumnType)?.Value;

        Assert.Equal("uuid", configuredColumnType);
        Assert.Equal(ValueGenerated.Never, property.ValueGenerated);
    }

    [Fact]
    public void User_ShouldHaveRequiredProperties()
    {
        var entityType = _context.Model.FindEntityType(typeof(User))!;

        Assert.False(entityType.FindProperty(nameof(User.FirstName))!.IsNullable);
        Assert.False(entityType.FindProperty(nameof(User.LastName))!.IsNullable);
        Assert.False(entityType.FindProperty(nameof(User.UserName))!.IsNullable);
        Assert.False(entityType.FindProperty(nameof(User.Email))!.IsNullable);
        Assert.False(entityType.FindProperty(nameof(User.Password))!.IsNullable);

        Assert.True(entityType.FindProperty(nameof(User.RefreshToken))!.IsNullable);
        Assert.True(
            entityType.FindProperty(nameof(User.EmailVerificationToken))!.IsNullable);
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
