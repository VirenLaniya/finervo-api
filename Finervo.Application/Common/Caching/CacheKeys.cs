using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.Application.Common.Caching
{
    public static class CacheKeys
    {
        public const string AllRoles = "roles:all";

        public static string UserProfile(Guid userId) => $"users:{userId}:profile";
        public static string RoleById(Guid roleId) => $"roles:{roleId}";
    }
}
