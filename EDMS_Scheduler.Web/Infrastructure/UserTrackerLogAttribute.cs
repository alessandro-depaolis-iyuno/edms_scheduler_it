using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Mvc;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;
using Org.BouncyCastle.Asn1.Ocsp;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public class UserTrackerLogAttribute : ActionFilterAttribute, IActionFilter
    {

        public override void OnActionExecuted(ActionExecutedContext filterContext)
        {
            var actionDescriptor = filterContext.ActionDescriptor;
            string controllerName = actionDescriptor.ControllerDescriptor.ControllerName;
            string actionName = actionDescriptor.ActionName;
            string userName = filterContext.HttpContext.User.Identity.Name.ToString();
            DateTime timeStamp = filterContext.HttpContext.Timestamp;
            string routeId = string.Empty;
            if (filterContext.RouteData.Values["id"] != null)
            {
                routeId = filterContext.RouteData.Values["id"].ToString();
            }
            StringBuilder message = new StringBuilder();
            //message.Append("UserName=");
            //message.Append(userName + "|");
            message.Append("Controller=");
            message.Append(controllerName + "|");
            message.Append("Action=");
            message.Append(actionName);

            //using (EDMSDbContext context = new EDMSDbContext())
            //{
            //    User utente = context.Utenti.SingleOrDefault(u => u.UserName == userName);
            //    UserHistory h = new UserHistory();

            //    h.IdUser =   utente.IdUtente;
            //    h.LastAccess = DateTime.Now;
            //    h.Description = message.ToString();
            //    context.UserHistory.Add(h);
            //    context.Commit();
            //}
            //message.Append("TimeStamp=");
            //message.Append(timeStamp.ToString() + "|");
            //if (!string.IsNullOrEmpty(routeId))
            //{
            //    message.Append("RouteId=");
            //    message.Append(routeId);
            //}

        }
    }
}