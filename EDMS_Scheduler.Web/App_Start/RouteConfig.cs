using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using EDMS_Scheduler.Web.Infrastructure;

namespace EDMS_Scheduler.Web
{
    public class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.IgnoreRoute("favicon.ico");
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");
            routes.IgnoreRoute("elmah.axd");
            routes.MapRoute(
                name: "Default",
                url: "{controller}/{action}/{id}",
                defaults: new { controller = "Home", action = "Index", id = UrlParameter.Optional, startdate = UrlParameter.Optional, datetime = UrlParameter.Optional }
            ).RouteHandler = new MyRouteHandler(); ;
            routes.MapRoute(
               name: "Index",
               url: "Scheduler/Index/{Days}",
               defaults: new { controller = "Scheduler", action = "Index", Days = UrlParameter.Optional }
            ).RouteHandler = new MyRouteHandler();
            routes.MapRoute(
            name: "SaveHolidays",
            url: "Resource/SaveHolidays/{idrisorsa,datastart,dataend}",
            defaults: new
            {
                controller = "Resource",
                action = "SaveHolidays",

                datastart = UrlParameter.Optional,
                dataend = UrlParameter.Optional

            }).RouteHandler = new MyRouteHandler();

            routes.MapRoute(
                   name: "Error",
                   url: "Error/{action}/{id}",
                   defaults: new
                   {
                       controller = "Error",
                       action = "Generic",
                       id = UrlParameter.Optional
                   }
                ).RouteHandler = new MyRouteHandler();

        }
    }
}