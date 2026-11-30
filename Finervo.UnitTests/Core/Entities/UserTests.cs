using Finervo.Core.Entities;
using Finervo.Core.Errors;
using Finervo.UnitTests.Testing.Builders;
using Finervo.UnitTests.Testing.Constants;

namespace Finervo.UnitTests.Core.Entities
{
    public sealed class UserTests
    {
        [Fact]
        public void Create_ShouldRequireEmailVerification_ByDefault()
        {
            var result = User.Create(
                firstName: TestUsers.FirstName,
                lastName: TestUsers.LastName,
                email: TestUsers.Email,
                userName: TestUsers.Username,
                passwordHash: TestUsers.PasswordHash);

            Assert.True(result.IsSuccess);
            Assert.False(result.Data!.IsEmailVerified);
            Assert.NotNull(result.Data.EmailVerificationToken);
        }

        [Fact]
        public void VerifyEmail_ShouldActivateUser_WhenTokenIsValid()
        {
            var createResult = User.Create(
                firstName: TestUsers.FirstName,
                lastName: TestUsers.LastName,
                email: TestUsers.Email,
                userName: TestUsers.Username,
                passwordHash: TestUsers.PasswordHash);

            var user = createResult.Data!;
            var token = user.EmailVerificationToken!;

            var result = user.VerifyEmail(token);

            Assert.True(result.IsSuccess);
            Assert.True(user.IsEmailVerified);
            Assert.Null(user.EmailVerificationToken);
            Assert.Null(user.EmailVerificationTokenExpiry);
        }

        [Fact]
        public void VerifyEmail_ShouldRejectInvalidToken()
        {
            var createResult = User.Create(
                firstName: TestUsers.FirstName,
                lastName: TestUsers.LastName,
                email: TestUsers.Email,
                userName: TestUsers.Username,
                passwordHash: TestUsers.PasswordHash);

            var result = createResult.Data!.VerifyEmail("invalid-token");

            Assert.False(result.IsSuccess);
            Assert.Equal(UserErrors.InvalidVerificationToken.Code, result.Error.Code);
        }

        [Fact]
        public void CleanRefreshToken_ShouldRemoveRefreshToken()
        {
            var user = new UserBuilder().Build();

            user.SetRefreshToken("refresh-token", DateTime.UtcNow.AddDays(7));
            user.CleanRefreshToken();

            Assert.Null(user.RefreshToken);
            Assert.Null(user.RefreshTokenExpiryTime);
        }

        [Fact]
        public void Create_ShouldMarkEmailAsVerified_WhenVerificationIsNotRequired()
        {
            var user = new UserBuilder()
                .AsVerified()
                .Build();

            Assert.True(user.IsEmailVerified);
            Assert.Null(user.EmailVerificationToken);
            Assert.Null(user.EmailVerificationTokenExpiry);
        }

        [Fact]
        public void VerifyEmail_ShouldRejectVerification_WhenEmailIsAlreadyVerified()
        {
            var user = new UserBuilder()
                .AsVerified()
                .Build();

            var result = user.VerifyEmail("any-token");

            Assert.False(result.IsSuccess);
            Assert.Equal(
                UserErrors.EmailAlreadyVerified.Code,
                result.Error.Code);
        }

        [Fact]
        public void ResendVerification_ShouldGenerateNewToken_WhenEmailIsNotVerified()
        {
            var user = new UserBuilder().Build();
            var originalToken = user.EmailVerificationToken;

            var result = user.ResendVerification();

            Assert.True(result.IsSuccess);
            Assert.False(user.IsEmailVerified);
            Assert.NotNull(user.EmailVerificationToken);
            Assert.NotEqual(originalToken, user.EmailVerificationToken);
            Assert.NotNull(user.EmailVerificationTokenExpiry);
        }

        [Fact]
        public void ResendVerification_ShouldRejectRequest_WhenEmailIsAlreadyVerified()
        {
            var user = new UserBuilder()
                .AsVerified()
                .Build();

            var result = user.ResendVerification();

            Assert.False(result.IsSuccess);
            Assert.Equal(
                UserErrors.EmailAlreadyVerified.Code,
                result.Error.Code);
        }

        [Fact]
        public void SetRefreshToken_ShouldStoreTokenAndExpiry()
        {
            var user = new UserBuilder().Build();
            var expiryTime = DateTime.UtcNow.AddDays(7);

            user.SetRefreshToken("refresh-token", expiryTime);

            Assert.Equal("refresh-token", user.RefreshToken);
            Assert.Equal(expiryTime, user.RefreshTokenExpiryTime);
        }

        [Fact]
        public void UpdateProfile_ShouldUpdateProfileFields()
        {
            var user = new UserBuilder().Build();

            var result = user.UpdateProfile(
                firstName: "John",
                lastName: "Smith",
                email: "john.smith@example.com",
                userName: "johnsmith");

            Assert.True(result.IsSuccess);
            Assert.Equal("John", user.FirstName);
            Assert.Equal("Smith", user.LastName);
            Assert.Equal("john.smith@example.com", user.Email);
            Assert.Equal("johnsmith", user.UserName);
        }

        [Fact]
        public void AssignRole_ShouldAssignRoleToUser()
        {
            var user = new UserBuilder().Build();
            var roleId = Guid.NewGuid();
            var assignedBy = Guid.NewGuid();

            var result = user.AssignRole(roleId, assignedBy);

            Assert.True(result.IsSuccess);
            Assert.Single(user.UserRoles);
            Assert.Equal(roleId, user.UserRoles[0].RoleId);
            Assert.Equal(user.Id, user.UserRoles[0].UserId);
            Assert.Equal(assignedBy, user.UserRoles[0].AssignedBy);
        }

        [Fact]
        public void AssignRole_ShouldRejectDuplicateRole()
        {
            var user = new UserBuilder().Build();
            var roleId = Guid.NewGuid();
            var assignedBy = Guid.NewGuid();

            user.AssignRole(roleId, assignedBy);

            var result = user.AssignRole(roleId, assignedBy);

            Assert.False(result.IsSuccess);
            Assert.Equal(
                UserErrors.RoleAlreadyAssigned.Code,
                result.Error.Code);

            Assert.Single(user.UserRoles);
        }
    }
}
