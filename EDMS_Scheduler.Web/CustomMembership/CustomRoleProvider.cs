using System;
using System.Collections.Generic;
using System.Data.Entity.Migrations;
using System.Linq;
using System.Web;
using System.Web.Security;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;


namespace EDMS_Scheduler.Web.CustomMembership
{
    public class CustomRoleProvider : RoleProvider
    {

        public override void AddUsersToRoles(string[] usernames, string[] roleNames)
        {
            using (EDMSDbContext context = new EDMSDbContext())
            {
                foreach (string user in usernames)
                {
                    User usr = context.Utenti.Where(u => u.UserName == user).SingleOrDefault();

                    foreach (var role in roleNames)
                    {
                        int rl = Convert.ToInt32(role);
                        usr.Roleses.Add(context.Ruoli.Where(u => u.IdRuolo == rl).SingleOrDefault());
                        context.Utenti.AddOrUpdate(usr);

                    }


                }
                context.Commit();

            }

        }

        public override string ApplicationName
        {
            get
            {
                throw new NotImplementedException();
            }
            set
            {
                throw new NotImplementedException();
            }
        }

        public override void CreateRole(string roleName)
        {
            throw new NotImplementedException();
        }

        public override bool DeleteRole(string roleName, bool throwOnPopulatedRole)
        {
            throw new NotImplementedException();
        }

        public override string[] FindUsersInRole(string roleName, string usernameToMatch)
        {
            throw new NotImplementedException();
        }

        public override string[] GetAllRoles()
        {
            throw new NotImplementedException();
        }

        public override string[] GetRolesForUser(string username)
        {
            using (EDMSDbContext context = new EDMSDbContext())
            {
                var user = context.Utenti.SingleOrDefault(u => u.UserName == username);
                if (user == null)
                    return new string[] { };
                return user.Roleses == null
                    ? new string[] { }
                    : user.Roleses.Select(x => x.Descrizione).ToArray();
            }

            //.Select(u => u.Role).Select(u => u.RoleName).ToArray();
        }

        public override string[] GetUsersInRole(string roleName)
        {
            throw new NotImplementedException();
        }

        public override bool IsUserInRole(string username, string roleName)
        {
            using (EDMSDbContext context = new EDMSDbContext())
            {
                var user = context.Utenti.SingleOrDefault(u => u.UserName == username);
                if (user == null)
                    return false;
                return user.Roleses != null;
            }

        }

        public override void RemoveUsersFromRoles(string[] usernames, string[] roleNames)
        {
            throw new NotImplementedException();
        }

        public override bool RoleExists(string roleName)
        {
            throw new NotImplementedException();
        }
    }

}