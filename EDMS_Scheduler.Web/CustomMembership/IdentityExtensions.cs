using EDMS_Scheduler.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Principal;
using System.Web;

namespace EDMS_Scheduler.Web.CustomMembership
{
    public static class IdentityExtensions
    {
        public static string FullName(this IIdentity identity)
        {
            if (identity == null || !identity.IsAuthenticated) return null;

            var username = identity.Name;
            if (string.IsNullOrWhiteSpace(username)) return null;

            using (var ctx = new EDMSDbContext())
            {
                return ctx.Utenti
                    .Where(u => u.UserName == username)
                    .Select(u => u.FullName)
                    .FirstOrDefault();
            }
        }
    }

}


