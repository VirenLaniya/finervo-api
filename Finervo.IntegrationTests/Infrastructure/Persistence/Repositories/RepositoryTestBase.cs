using Finervo.Core.Entities;
using Finervo.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.IntegrationTests.Infrastructure.Persistence.Repositories;

public abstract class RepositoryTestBase : IDisposable
{
    protected ApplicationDbContext Context { get; }

    protected RepositoryTestBase()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        Context = new ApplicationDbContext(options);
    }

    protected static User CreateUser(
        string email = "user@example.com",
        string username = "test-user")
    {
        return User.Create(
            firstName: "Test",
            lastName: "User",
            email: email,
            userName: username,
            passwordHash: "password-hash",
            emailVerificationRequired: false).Data;
    }

    protected static Role CreateRole(
        string name = "User",
        string description = "Standard user role")
    {
        return Role.Create(name, description).Data;
    }

    public void Dispose()
    {
        Context.Dispose();
    }
}
