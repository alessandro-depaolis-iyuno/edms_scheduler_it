using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Web.Mvc;
using System.Globalization;
using System.Web;
using EDMS_Scheduler.Model;

namespace EDMS_Scheduler.Infrastructure
{
    public class DependencyControllerFactory : DefaultControllerFactory
    {
        //protected override Type GetControllerType(System.Web.Routing.RequestContext requestContext, string controllerName)
        //{
        //    var name = LocalizedRouteConfiguration.GetName(CultureInfo.CurrentUICulture, controllerName) ?? controllerName;
        //    requestContext.RouteData.Values["controller"] = name;
        //    var type = base.GetControllerType(requestContext, name);
        //    return type;
        //}

        protected override IController GetControllerInstance(System.Web.Routing.RequestContext requestContext, Type controllerType)
        {
            if (controllerType == null)
            {
                return base.GetControllerInstance(requestContext, controllerType);
            }

            Controller controller = null;
            try
            {
                controller = (Controller)IoC.Resolve(controllerType);
            }
            catch
            {
            }

            if (controller == null)
                return base.GetControllerInstance(requestContext, controllerType);

            return controller;
        }
    }
}
