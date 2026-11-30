using Finervo.Infrastructure.Persistence.Security;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.IntegrationTests.Infrastructure.Persistence.Security;

public sealed class PasswordHasherTests
{
    private readonly PasswordHasher _passwordHasher = new();

    [Fact]
    public void Hash_ShouldReturnNonEmptyHash()
    {
        const string password = "StrongPassword123!";

        var hash = _passwordHasher.Hash(password);

        Assert.False(string.IsNullOrWhiteSpace(hash));
    }

    [Fact]
    public void Hash_ShouldNotReturnTheOriginalPassword()
    {
        const string password = "StrongPassword123!";

        var hash = _passwordHasher.Hash(password);

        Assert.NotEqual(password, hash);
    }

    [Fact]
    public void Hash_ShouldGenerateBcryptHash()
    {
        const string password = "StrongPassword123!";

        var hash = _passwordHasher.Hash(password);

        Assert.StartsWith("$2", hash);
        Assert.Contains("$12$", hash);
    }

    [Fact]
    public void Hash_ShouldGenerateDifferentHashesForTheSamePassword()
    {
        const string password = "StrongPassword123!";

        var firstHash = _passwordHasher.Hash(password);
        var secondHash = _passwordHasher.Hash(password);

        Assert.NotEqual(firstHash, secondHash);
    }

    [Fact]
    public void Verify_ShouldReturnTrueForCorrectPassword()
    {
        const string password = "StrongPassword123!";
        var hash = _passwordHasher.Hash(password);

        var result = _passwordHasher.Verify(password, hash);

        Assert.True(result);
    }

    [Fact]
    public void Verify_ShouldReturnFalseForIncorrectPassword()
    {
        const string password = "StrongPassword123!";
        const string incorrectPassword = "WrongPassword123!";
        var hash = _passwordHasher.Hash(password);

        var result = _passwordHasher.Verify(incorrectPassword, hash);

        Assert.False(result);
    }

    [Fact]
    public void Verify_ShouldReturnFalseForAnotherPasswordWithSimilarContent()
    {
        const string password = "StrongPassword123!";
        const string similarPassword = "StrongPassword123";
        var hash = _passwordHasher.Hash(password);

        var result = _passwordHasher.Verify(similarPassword, hash);

        Assert.False(result);
    }

    [Fact]
    public void Verify_ShouldReturnFalseForEmptyPasswordWhenOriginalPasswordIsNotEmpty()
    {
        const string password = "StrongPassword123!";
        var hash = _passwordHasher.Hash(password);

        var result = _passwordHasher.Verify(string.Empty, hash);

        Assert.False(result);
    }

    [Fact]
    public void HashAndVerify_ShouldSupportEmptyPassword()
    {
        const string password = "";

        var hash = _passwordHasher.Hash(password);
        var result = _passwordHasher.Verify(password, hash);

        Assert.False(string.IsNullOrWhiteSpace(hash));
        Assert.True(result);
    }

    [Fact]
    public void HashAndVerify_ShouldSupportUnicodePassword()
    {
        const string password = "Pässwörd安全🔐123!";

        var hash = _passwordHasher.Hash(password);
        var result = _passwordHasher.Verify(password, hash);

        Assert.True(result);
    }

    [Fact]
    public void HashAndVerify_ShouldSupportLongPassword()
    {
        var password = new string('a', 60) + "StrongPassword123!";

        var hash = _passwordHasher.Hash(password);
        var result = _passwordHasher.Verify(password, hash);

        Assert.True(result);
    }

    [Fact]
    public void Verify_ShouldReturnFalseWhenHashWasGeneratedForAnotherPassword()
    {
        const string firstPassword = "FirstPassword123!";
        const string secondPassword = "SecondPassword123!";

        var firstHash = _passwordHasher.Hash(firstPassword);
        var secondHash = _passwordHasher.Hash(secondPassword);

        Assert.False(_passwordHasher.Verify(firstPassword, secondHash));
        Assert.False(_passwordHasher.Verify(secondPassword, firstHash));
    }

    [Fact]
    public void Verify_ShouldReturnFalseWhenPasswordDiffersOnlyByCase()
    {
        const string password = "StrongPassword123!";
        const string passwordWithDifferentCase = "strongpassword123!";
        var hash = _passwordHasher.Hash(password);

        var result = _passwordHasher.Verify(passwordWithDifferentCase, hash);

        Assert.False(result);
    }
}
