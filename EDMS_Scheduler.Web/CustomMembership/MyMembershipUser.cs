using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Security;

//using System.Web.Security;

namespace EDMS_Scheduler.Web.CustomMembership
{
    public class MyMembershipUser : MembershipUser
    {
        public string Intestazione { get; set; }
        public int PraticheDaPagare { get; set; }
        public MyMembershipUser(long userId, string userName, string email, string IdOffice, string dispatcherJwtToken = "")
            : base(Membership.Provider.Name, userName, userId, email, IdOffice, dispatcherJwtToken, true, false, DateTime.Now, DateTime.Now, DateTime.Now, DateTime.Now, DateTime.Now)
        {
        }
    }
}