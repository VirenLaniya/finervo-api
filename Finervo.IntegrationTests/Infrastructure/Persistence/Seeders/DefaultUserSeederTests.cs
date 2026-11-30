using Finervo.Core.Entities;
using Finervo.Core.Interfaces.Security;
using Finervo.Infrastructure.Configuration;
using Finervo.Infrastructure.Persistence;
using Finervo.Infrastructure.Persistence.Seeders;
using Finervo.Shared.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.IntegrationTests.Infrastructure.Persistence.Seeders;

public sealed class DefaultUserSeederTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly TestPasswordHasher _passwordHasher;

    public DefaultUserSeederTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _passwordHasher = new TestPasswordHasher();
    }

    [Fact]
    public async Task SeedAsync_ShouldSkipWhenPasswordIsMissing()
    {
        var options = CreateOptions(password: " ");

        await DefaultUserSeeder.SeedAsync(
            _context,
            _passwordHasher,
            configuration: null!,
            options,
            NullLogger<ApplicationDbContext>.Instance);

        Assert.Empty(await _context.Users.ToListAsync());
        Assert.Empty(_passwordHasher.HashedPasswords);
    }

    [Fact]
    public async Task SeedAsync_ShouldCreateDefaultUser()
    {
        await SeedSuperAdminRoleAsync();

        var options = CreateOptions(password: "DefaultPassword123!");

        await DefaultUserSeeder.SeedAsync(
            _context,
            _passwordHasher,
            configuration: null!,
            options,
            NullLogger<ApplicationDbContext>.Instance);

        var user = await _context.Users
            .Include(u => u.UserRoles)
            .SingleAsync();

        Assert.Equal("superadmin@finervo.local", user.Email);
        Assert.Equal("superadmin", user.UserName);
        Assert.Equal("Super", user.FirstName);
        Assert.Equal("Admin", user.LastName);
        Assert.Equal("hashed:DefaultPassword123!", user.Password);
    }

    [Fact]
    public async Task SeedAsync_ShouldAssignSuperAdminRole()
    {
        var role = await SeedSuperAdminRoleAsync();

        var options = CreateOptions(password: "DefaultPassword123!");

        await DefaultUserSeeder.SeedAsync(
            _context,
            _passwordHasher,
            configuration: null!,
            options,
            NullLogger<ApplicationDbContext>.Instance);

        var user = await _context.Users
            .Include(u => u.UserRoles)
            .SingleAsync();

        var userRole = Assert.Single(user.UserRoles);

        Assert.Equal(role.Id, userRole.RoleId);
        Assert.Equal(user.Id, userRole.UserId);
        Assert.Equal(user.Id, userRole.AssignedBy);
    }

    [Fact]
    public async Task SeedAsync_ShouldUseConfiguredOptions()
    {
        await SeedSuperAdminRoleAsync();

        var options = CreateOptions(
            email: "configured@example.com",
            username: "configured-admin",
            firstName: "Configured",
            lastName: "Administrator",
            password: "ConfiguredPassword123!");

        await DefaultUserSeeder.SeedAsync(
            _context,
            _passwordHasher,
            configuration: null!,
            options,
            NullLogger<ApplicationDbContext>.Instance);

        var user = await _context.Users.SingleAsync();

        Assert.Equal("configured@example.com", user.Email);
        Assert.Equal("configured-admin", user.UserName);
        Assert.Equal("Configured", user.FirstName);
        Assert.Equal("Administrator", user.LastName);
        Assert.Equal(
            "hashed:ConfiguredPassword123!",
            user.Password);
    }

    [Fact]
    public async Task SeedAsync_ShouldHashPasswordBeforeCreatingUser()
    {
        await SeedSuperAdminRoleAsync();

        var options = CreateOptions(password: "PlainTextPassword123!");

        await DefaultUserSeeder.SeedAsync(
            _context,
            _passwordHasher,
            configuration: null!,
            options,
            NullLogger<ApplicationDbContext>.Instance);

        Assert.Equal(
            ["PlainTextPassword123!"],
            _passwordHasher.HashedPasswords);

        var user = await _context.Users.SingleAsync();

        Assert.NotEqual("PlainTextPassword123!", user.Password);
        Assert.Equal(
            "hashed:PlainTextPassword123!",
            user.Password);
    }

    [Fact]
    public async Task SeedAsync_ShouldSkipWhenEmailAlreadyExists()
    {
        await SeedSuperAdminRoleAsync();

        var existingUser = User.Create(
            firstName: "Existing",
            lastName: "User",
            email: "superadmin@finervo.local",
            userName: "different-username",
            passwordHash: "existing-hash",
            emailVerificationRequired: false).Data;

        _context.Users.Add(existingUser);
        await _context.SaveChangesAsync();

        var options = CreateOptions(password: "NewPassword123!");

        await DefaultUserSeeder.SeedAsync(
            _context,
            _passwordHasher,
            configuration: null!,
            options,
            NullLogger<ApplicationDbContext>.Instance);

        var users = await _context.Users.ToListAsync();

        var result = Assert.Single(users);

        Assert.Equal(existingUser.Id, result.Id);
        Assert.Equal("existing-hash", result.Password);
        Assert.Empty(_passwordHasher.HashedPasswords);
    }

    [Fact]
    public async Task SeedAsync_ShouldSkipWhenUsernameAlreadyExists()
    {
        await SeedSuperAdminRoleAsync();

        var existingUser = User.Create(
            firstName: "Existing",
            lastName: "User",
            email: "different@example.com",
            userName: "superadmin",
            passwordHash: "existing-hash",
            emailVerificationRequired: false).Data;

        _context.Users.Add(existingUser);
        await _context.SaveChangesAsync();

        var options = CreateOptions(password: "NewPassword123!");

        await DefaultUserSeeder.SeedAsync(
            _context,
            _passwordHasher,
            configuration: null!,
            options,
            NullLogger<ApplicationDbContext>.Instance);

        var users = await _context.Users.ToListAsync();

        var result = Assert.Single(users);

        Assert.Equal(existingUser.Id, result.Id);
        Assert.Equal("existing-hash", result.Password);
        Assert.Empty(_passwordHasher.HashedPasswords);
    }

    [Fact]
    public async Task SeedAsync_ShouldBeIdempotent()
    {
        await SeedSuperAdminRoleAsync();

        var options = CreateOptions(password: "DefaultPassword123!");

        await DefaultUserSeeder.SeedAsync(
            _context,
            _passwordHasher,
            configuration: null!,
            options,
            NullLogger<ApplicationDbContext>.Instance);

        await DefaultUserSeeder.SeedAsync(
            _context,
            _passwordHasher,
            configuration: null!,
            options,
            NullLogger<ApplicationDbContext>.Instance);

        var users = await _context.Users.ToListAsync();

        Assert.Single(users);
        Assert.Single(_passwordHasher.HashedPasswords);
    }

    [Fact]
    public async Task SeedAsync_ShouldCreateUserWithoutRoleWhenSuperAdminRoleIsMissing()
    {
        var options = CreateOptions(password: "DefaultPassword123!");

        await DefaultUserSeeder.SeedAsync(
            _context,
            _passwordHasher,
            configuration: null!,
            options,
            NullLogger<ApplicationDbContext>.Instance);

        var user = await _context.Users
            .Include(u => u.UserRoles)
            .SingleAsync();

        Assert.NotNull(user);
        Assert.Empty(user.UserRoles);
    }

    [Fact]
    public async Task SeedAsync_ShouldCreateUserWithEmailVerificationRequired()
    {
        await SeedSuperAdminRoleAsync();

        var options = CreateOptions(password: "DefaultPassword123!");

        await DefaultUserSeeder.SeedAsync(
            _context,
            _passwordHasher,
            configuration: null!,
            options,
            NullLogger<ApplicationDbContext>.Instance);

        var user = await _context.Users.SingleAsync();

        Assert.False(user.IsEmailVerified);
        Assert.False(string.IsNullOrWhiteSpace(user.EmailVerificationToken));
        Assert.NotNull(user.EmailVerificationTokenExpiry);
    }

    private async Task<Core.Entities.Role> SeedSuperAdminRoleAsync()
    {
        var role = new Core.Entities.Role(
            Guid.NewGuid(),
            SystemRoles.SuperAdmin,
            "Full system access",
            isSystem: true);

        _context.Roles.Add(role);
        await _context.SaveChangesAsync();

        return role;
    }

    private static IOptions<DefaultSuperAdminOptions> CreateOptions(
        string? email = null,
        string? username = null,
        string? firstName = null,
        string? lastName = null,
        string? password = null)
    {
        return Options.Create(new DefaultSuperAdminOptions
        {
            Email = email,
            UserName = username,
            FirstName = firstName,
            LastName = lastName,
            Password = password
        });
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    private sealed class TestPasswordHasher : IPasswordHasher
    {
        public List<string> HashedPasswords { get; } = [];

        public string Hash(string password)
        {
            HashedPasswords.Add(password);
            return $"hashed:{password}";
        }

        public bool Verify(string password, string passwordHash)
        {
            return passwordHash == $"hashed:{password}";
        }
    }
}
