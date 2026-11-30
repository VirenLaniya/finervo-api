using Finervo.Core.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.UnitTests.Core.Entities
{
    public sealed class UserRoleTests
    {
        [Fact]
        public void Create_ShouldInitializeAssignmentValues()
        {
            var userId = Guid.NewGuid();
            var roleId = Guid.NewGuid();
            var assignedBy = Guid.NewGuid();

            var userRole = UserRole.Create(userId, roleId, assignedBy);

            Assert.Equal(userId, userRole.UserId);
            Assert.Equal(roleId, userRole.RoleId);
            Assert.Equal(assignedBy, userRole.AssignedBy);
        }

        [Fact]
        public void Create_ShouldSetAssignedAtToCurrentUtcTime()
        {
            var beforeCreation = DateTime.UtcNow;

            var userRole = UserRole.Create(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid());

            var afterCreation = DateTime.UtcNow;

            Assert.InRange(
                userRole.AssignedAt,
                beforeCreation,
                afterCreation);
        }

        [Fact]
        public void Create_ShouldLeaveNavigationPropertiesUnset()
        {
            var userRole = UserRole.Create(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid());

            Assert.Null(userRole.User);
            Assert.Null(userRole.Role);
        }

        [Fact]
        public void Create_ShouldPreserveDifferentUserRoleAssignments()
        {
            var firstUserId = Guid.NewGuid();
            var secondUserId = Guid.NewGuid();
            var roleId = Guid.NewGuid();
            var assignedBy = Guid.NewGuid();

            var firstAssignment = UserRole.Create(
                firstUserId,
                roleId,
                assignedBy);

            var secondAssignment = UserRole.Create(
                secondUserId,
                roleId,
                assignedBy);

            Assert.NotEqual(firstAssignment.UserId, secondAssignment.UserId);
            Assert.Equal(firstAssignment.RoleId, secondAssignment.RoleId);
        }
    }
}
