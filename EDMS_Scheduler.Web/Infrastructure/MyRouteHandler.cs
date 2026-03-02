using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.Entity;
using System.Linq;
using System.Reflection;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;
namespace EDMS_Scheduler.Web.Infrastructure
{
    public class MyRouteHandler : IRouteHandler
    {


        public IHttpHandler GetHttpHandler(RequestContext requestContext)
        {
            //Logger.Instance.Info("entered_MyRouteHandler");

            if (((System.Web.HttpContextWrapper)requestContext.HttpContext).User.IsInRole("SysAdmin"))
            {

                return new MvcHandler(requestContext);
                // Lets do something with the requestContext.

            }
            var routeData = requestContext.RouteData;
            var action = routeData.GetRequiredString("action");
            var controller = routeData.GetRequiredString("controller");

            Assembly asm = Assembly.GetExecutingAssembly();
            var controlleractionlist = asm.GetTypes()
             .Where(type => typeof(System.Web.Mvc.Controller).IsAssignableFrom(type))
             .SelectMany(type => type.GetMethods(BindingFlags.Instance | BindingFlags.DeclaredOnly | BindingFlags.Public))
             .Where(m => m.DeclaringType.Name.Contains(controller) && !m.GetCustomAttributes(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), true).Any())
                 .Select(x => new
                 {
                     ControllerName = x.DeclaringType.Name,
                     ActionName = x.Name,
                     AreaName = x.ReflectedType.FullName.Contains(".Areas") ? x.ReflectedType.FullName.Split(new string[] { "Areas." }, StringSplitOptions.None).GetValue(1).ToString().Split('.').GetValue(0).ToString() : "",
                     ReturnType = x.ReturnType.Name,
                     Attributes = String.Join(",", x.GetCustomAttributes().Select(a => a.GetType().Name.Replace("Attribute", "")))
                 }).Where(x => x.ReturnType.Contains("Result"))
                 .Where(x => x.ControllerName.Contains(controller) && x.ActionName == action && x.Attributes.Contains("AllowAnonymous")).ToList();

            if (controller.ToUpper().Contains("SALE") || controlleractionlist.Count() > 0)
            {
                return new MvcHandler(requestContext);
            }

            using (EDMSDbContext Db = new EDMSDbContext())
            {
                if (!(((System.Web.HttpContextWrapper)requestContext.HttpContext).User.Identity.IsAuthenticated))
                {
                    bool nodisp = string.IsNullOrEmpty(ConfigurationManager.AppSettings["debugging"]) || Convert.ToBoolean(ConfigurationManager.AppSettings["debugging"]);

                    if (nodisp)
                    {
                        requestContext.RouteData.Values["action"] = "LoginNoDisp";
                        requestContext.RouteData.Values["controller"] = "Account";
                        return new MvcHandler(requestContext);
                    }
                    else
                    {
                        requestContext.RouteData.Values["action"] = "Login";
                    }
                    requestContext.RouteData.Values["controller"] = "Account";
                }
                else if (((System.Web.HttpContextWrapper)requestContext.HttpContext).User != null && !string.IsNullOrEmpty(((System.Web.HttpContextWrapper)requestContext.HttpContext).User.Identity.Name))
                {
                    User user = Db.Utenti.Where(u => u.Attivo && u.UserName == ((System.Web.HttpContextWrapper)requestContext.HttpContext).User.Identity.Name).FirstOrDefault();
                    string mycomparestring = controller.ToUpper() + " - " + action;
                    DateTime comparedate = DateTime.Now;


                    if (user.Tracker != null &&
                        user.Tracker.Count() > 0
                        &&
                        !user.Tracker.Any(x =>
                         x.LastAccess.ToShortDateString() == comparedate.ToShortDateString()
                        // DbFunctions.TruncateTime(x.LastAccess)== DbFunctions.TruncateTime(comparedate) 
                        &&
                        x.Description == mycomparestring))
                    {
                        user.Tracker.Add(new UserHistory()
                        {
                            LastAccess = DateTime.Now,
                            Description = controller.ToUpper() + " - " + action
                        });
                        Db.Commit();
                    }
                    if (user != null)
                    {
                        //PERMISSION CONTROLS - DISABLED AS NOT REQUESTED PER MEXICO 
                        //    //var routeData = requestContext.RouteData;
                        //    //var action = routeData.GetRequiredString("action");
                        //    //var controller = routeData.GetRequiredString("controller");
                        //    bool ispost = ((System.Web.HttpRequestWrapper)((System.Web.HttpContextWrapper)requestContext.HttpContext).Request).HttpMethod.ToUpper().Contains("POST");
                        //    if (Db.MenuModels.Any(x => x.ActionName == action &&
                        //            x.ControllerName == controller + "Controller"
                        //            &&
                        //            !x.Attributes.Contains("NeedPermission")
                        //            ) || !Db.MenuModels.Any(x => x.ActionName == action &&
                        //            x.ControllerName == controller + "Controller"))
                        //    {
                        //        return new MvcHandler(requestContext);
                        //    }
                        //    //&& (ispost ? x.Attributes.ToUpper().Contains("POST") : 1 == 1))
                        //    var model = Db.MenuModels.Where(x => x.ActionName == action &&
                        //              x.ControllerName == controller + "Controller"
                        //            ).ToList();
                        //    if (model.Any(x => x.Attributes.Contains("NeedPermission")))
                        //    {
                        //        var myperm = user.UserPermissions.Where(x => x.IdMenuModel == model.First().IdMenuModel);
                        //        var test = user.UserPermissions.Where(x => x.IdMenuModel == model.First().IdMenuModel).ToList();
                        //        if (user.UserPermissions.Any(x => x.IdMenuModel == model.First().IdMenuModel && (!ispost ? x.canRead : x.canCreate)))
                        //        {
                        //            return new MvcHandler(requestContext);
                        //        }
                        //        else
                        //        {
                        //            requestContext.HttpContext.Response.StatusCode = 403;
                        //            //requestContext.HttpContext.Response.Flush();
                        //            requestContext.HttpContext.Response.End();

                        //            //throw new UnauthorizedAccessException();
                        //            //return requestContext.HttpContext.PreviousHandler
                        //        }

                        //    }


                        //    // Get webconfig settings

                        //    // If we have SomeDataBaseTable hit we do something else.
                        //    if (((System.Web.HttpContextWrapper)requestContext.HttpContext).User.IsInRole("SysAdmin") || user.MenuModels.Any(x => x.ControllerName == controller && x.ActionName == action))
                        //    {
                        //        return new MvcHandler(requestContext);
                        //        // Lets do something with the requestContext.
                        //        // string actionName = "SpecialAction";
                        //        // requestContext.RouteData.Values["action"] = actionName;
                        //        // requestContext.RouteData.Values["controller"] = "SpecialController";
                        //        // requestContext.RouteData.Values.Add("id", Db.SomeDataBaseTable.FirstOrDefault(x => x.Action == action).Id);
                        //    }
                        //    else
                        //    {
                        //        requestContext.HttpContext.Response.StatusCode = 403;
                        //        //requestContext.HttpContext.Response.Flush();
                        //        requestContext.HttpContext.Response.End();
                        //        //requestContext.HttpContext.Response.StatusDescription = "User not authorized";
                        //        //requestContext.HttpContext.Response.Write("User not authorized");
                        //        //string actionName = "SpecialAction";
                        //        //requestContext.RouteData.Values["action"] = "Index";
                        //        //requestContext.RouteData.Values["controller"] = "Scheduler";
                        //        //requestContext.RouteData.Values.Add("id", Db.SomeDataBaseTable.FirstOrDefault(x => x.Action == action).Id);
                        //    }
                    }

                    else
                    {
                        requestContext.HttpContext.Response.StatusCode = 403;
                        //requestContext.HttpContext.Response.Flush();
                        requestContext.HttpContext.Response.End();
                        //requestContext.HttpContext.Response.StatusDescription= "User not authorized";

                        //requestContext.RouteData.Values["action"] = "Login";
                        //requestContext.RouteData.Values["controller"] = "Account";
                        //requestContext.HttpContext.Response.Write("User not authorized");

                        //string actionName = "SpecialAction";
                        //requestContext.RouteData.Values["action"] = "Index";
                        //requestContext.RouteData.Values["controller"] = "Scheduler";
                        //requestContext.RouteData.Values.Add("id", Db.SomeDataBaseTable.FirstOrDefault(x => x.Action == action).Id);
                    }
                }
            }



            return new MvcHandler(requestContext);
        }
    }
}