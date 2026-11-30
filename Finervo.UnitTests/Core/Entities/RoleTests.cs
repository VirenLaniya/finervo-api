using Finervo.Core.Entities;
using Finervo.Core.Errors;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.UnitTests.Core.Entities
{
    public sealed class RoleTests
    {
        [Fact]
        public void Create_ShouldCreateRole_WhenInputIsValid()
        {
            var result = Role.Create(
                name: "Admin",
                description: "Application administrator",
                isSystem: false);

            Assert.True(result.IsSuccess);

            var role = Assert.IsType<Role>(result.Data);

            Assert.NotEqual(Guid.Empty, role.Id);
            Assert.Equal("Admin", role.Name);
            Assert.Equal("Application administrator", role.Description);
            Assert.False(role.IsSystem);
            Assert.True(role.IsActive);
            Assert.NotEqual(default, role.CreatedAt);
            Assert.NotEqual(default, role.LastUpdatedAt);
        }

        [Fact]
        public void Create_ShouldCreateSystemRole_WhenIsSystemIsTrue()
        {
            var result = Role.Create(
                name: "SuperAdmin",
                description: "System administrator",
                isSystem: true);

            Assert.True(result.IsSuccess);

            var role = Assert.IsType<Role>(result.Data);

            Assert.True(role.IsSystem);
            Assert.True(role.IsActive);
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData("   ")]
        [InlineData("\t")]
        public void Create_ShouldRejectInvalidName_WhenNameIsEmptyOrWhitespace(
            string name)
        {
            var result = Role.Create(
                name: name,
                description: "Valid description");

            Assert.False(result.IsSuccess);
            Assert.Equal(RoleErrors.InvalidName.Code, result.Error.Code);
        }

        [Fact]
        public void Create_ShouldRejectNullName_WhenNameIsNull()
        {
            var result = Role.Create(
                name: null!,
                description: "Valid description");

            Assert.False(result.IsSuccess);
            Assert.Equal(RoleErrors.InvalidName.Code, result.Error.Code);
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData("   ")]
        [InlineData("\t")]
        public void Create_ShouldRejectInvalidDescription_WhenDescriptionIsEmptyOrWhitespace(
            string description)
        {
            var result = Role.Create(
                name: "Admin",
                description: description);

            Assert.False(result.IsSuccess);
            Assert.Equal(RoleErrors.InvalidDescription.Code, result.Error.Code);
        }

        [Fact]
        public void Create_ShouldRejectNullDescription_WhenDescriptionIsNull()
        {
            var result = Role.Create(
                name: "Admin",
                description: null!);

            Assert.False(result.IsSuccess);
            Assert.Equal(RoleErrors.InvalidDescription.Code, result.Error.Code);
        }

        [Fact]
        public void UpdateDescription_ShouldUpdateDescription_WhenDescriptionIsValid()
        {
            var role = new Role(
                Guid.NewGuid(),
                "Admin",
                "Original description",
                isSystem: false);

            role.UpdateDescription("Updated description");

            Assert.Equal("Updated description", role.Description);
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData("   ")]
        [InlineData("\t")]
        public void UpdateDescription_ShouldKeepOriginalDescription_WhenDescriptionIsInvalid(
            string invalidDescription)
        {
            var role = new Role(
                Guid.NewGuid(),
                "Admin",
                "Original description",
                isSystem: false);

            role.UpdateDescription(invalidDescription);

            Assert.Equal("Original description", role.Description);
        }

        [Fact]
        public void UpdateDescription_ShouldKeepOriginalDescription_WhenDescriptionIsNull()
        {
            var role = new Role(
                Guid.NewGuid(),
                "Admin",
                "Original description",
                isSystem: false);

            role.UpdateDescription(null!);

            Assert.Equal("Original description", role.Description);
        }

        [Fact]
        public void Deactivate_ShouldDeactivateRole_WhenRoleIsNotSystemRole()
        {
            var role = new Role(
                Guid.NewGuid(),
                "Admin",
                "Application administrator",
                isSystem: false);

            var result = role.Deactivate();

            Assert.True(result.IsSuccess);
            Assert.False(role.IsActive);
        }

        [Fact]
        public void Deactivate_ShouldRejectDeactivation_WhenRoleIsSystemRole()
        {
            var role = new Role(
                Guid.NewGuid(),
                "SuperAdmin",
                "System administrator",
                isSystem: true);

            var result = role.Deactivate();

            Assert.False(result.IsSuccess);
            Assert.Equal(
                RoleErrors.CannotDeactivateSystemRole.Code,
                result.Error.Code);

            Assert.True(role.IsActive);
        }

        [Fact]
        public void Deactivate_ShouldRemainInactive_WhenRoleIsAlreadyInactive()
        {
            var role = new Role(
                Guid.NewGuid(),
                "Admin",
                "Application administrator",
                isSystem: false);

            role.Deactivate();

            var result = role.Deactivate();

            Assert.True(result.IsSuccess);
            Assert.False(role.IsActive);
        }
    }
}
