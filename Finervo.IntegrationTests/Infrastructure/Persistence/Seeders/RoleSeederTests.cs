using Finervo.Infrastructure.Persistence;
using Finervo.Infrastructure.Persistence.Seeders;
using Finervo.Shared.Constants;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.IntegrationTests.Infrastructure.Persistence.Seeders;

public sealed class RoleSeederTests : IDisposable
{
    private readonly ApplicationDbContext _context;

    public RoleSeederTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
    }

    [Fact]
    public async Task SeedAsync_ShouldSeedAllSystemRoles()
    {
        await RoleSeeder.SeedAsync(_context);

        var roles = await _context.Roles
            .AsNoTracking()
            .ToListAsync();

        Assert.Equal(SystemRoles.Definitions.Count, roles.Count);

        foreach (var definition in SystemRoles.Definitions)
        {
            var role = Assert.Single(
                roles,
                role => role.Name == definition.Name);

            Assert.Equal(definition.Description, role.Description);
            Assert.Equal(definition.IsSystem, role.IsSystem);
            Assert.True(role.IsActive);
        }
    }

    [Fact]
    public async Task SeedAsync_ShouldPersistRoles()
    {
        await RoleSeeder.SeedAsync(_context);

        _context.ChangeTracker.Clear();

        foreach (var definition in SystemRoles.Definitions)
        {
            var role = await _context.Roles
                .AsNoTracking()
                .SingleOrDefaultAsync(r => r.Name == definition.Name);

            Assert.NotNull(role);
        }
    }

    [Fact]
    public async Task SeedAsync_ShouldBeIdempotent()
    {
        await RoleSeeder.SeedAsync(_context);
        await RoleSeeder.SeedAsync(_context);

        var roles = await _context.Roles
            .AsNoTracking()
            .ToListAsync();

        Assert.Equal(SystemRoles.Definitions.Count, roles.Count);

        foreach (var definition in SystemRoles.Definitions)
        {
            Assert.Equal(
                1,
                roles.Count(role => role.Name == definition.Name));
        }
    }

    [Fact]
    public async Task SeedAsync_ShouldNotModifyExistingRole()
    {
        var definition = SystemRoles.Definitions.First();

        var existingRole = new Core.Entities.Role(
            Guid.NewGuid(),
            definition.Name,
            "Existing description",
            isSystem: false)
        {
            IsActive = false
        };

        _context.Roles.Add(existingRole);
        await _context.SaveChangesAsync();

        await RoleSeeder.SeedAsync(_context);

        var roles = await _context.Roles
            .AsNoTracking()
            .Where(role => role.Name == definition.Name)
            .ToListAsync();

        var result = Assert.Single(roles);

        Assert.Equal(existingRole.Id, result.Id);
        Assert.Equal("Existing description", result.Description);
        Assert.False(result.IsSystem);
        Assert.False(result.IsActive);
    }

    [Fact]
    public async Task SeedAsync_ShouldPreserveExistingRoleId()
    {
        var existingRole = new Core.Entities.Role(
            Guid.NewGuid(),
            SystemRoles.Admin,
            "Custom admin description",
            isSystem: true);

        _context.Roles.Add(existingRole);
        await _context.SaveChangesAsync();

        await RoleSeeder.SeedAsync(_context);

        var result = await _context.Roles
            .AsNoTracking()
            .SingleAsync(role => role.Name == SystemRoles.Admin);

        Assert.Equal(existingRole.Id, result.Id);
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
