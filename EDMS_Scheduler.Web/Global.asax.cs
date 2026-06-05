using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Security.Principal;
using System.Web;
using System.Web.Http;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using System.Web.Security;
using EDMS_Scheduler.Web;
using EDMS_Scheduler.Web.App_Start;
using log4net;
using log4net.Config;
using Web.CustomMembership;
using Web.Infrastructure;
using EDMS_Scheduler.Web.Infrastructure;
//using MVCGrid.Web;


namespace EDMS_Scheduler.Web
{
    // Nota: per istruzioni su come abilitare la modalità classica di IIS6 o IIS7, 
    // visitare il sito Web all'indirizzo http://go.microsoft.com/?LinkId=9394801

    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
           AreaRegistration.RegisterAllAreas();
            InfrastructureConfig.RegisterIoC();
            WebApiConfig.Register(GlobalConfiguration.Configuration);
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
          //  MVCGridConfig.RegisterGrids();
          //  GridRegistration.RegisterAllGrids();
            BundleConfig.RegisterBundles(BundleTable.Bundles);
            AuthConfig.RegisterAuth();


            ILog logger = LogManager.GetLogger("SampleAppender");
            string folder = ConfigurationManager.AppSettings["LogFolder"] == null ? "E:\\EDMSLogs\\" + ConfigurationManager.AppSettings["Facility"] + "\\EDMSLog.txt" : ConfigurationManager.AppSettings["LogFolder"] + ConfigurationManager.AppSettings["Facility"] + "\\EDMSLog.txt";
            log4net.GlobalContext.Properties["LogFileName"] = folder;
            logger.Info("folder+" + folder);
            log4net.GlobalContext.Properties["LogFileName"] = folder;



            XmlConfigurator.Configure();
        }

        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            //filters.Add(new ElmahHandleErrorAttribute());
            //filters.Add(new HandleErrorAttribute()); // Removed: intercepted unhandled exceptions before Application_Error, routing to legacy Shared/Error.cshtml instead of Error/Generic.cshtml
        }

       
      protected  void Application_PostAuthenticateRequest(object sender, EventArgs e)
        {
            var authCookie = HttpContext.Current.Request.Cookies[FormsAuthentication.FormsCookieName];
            if (authCookie != null)
            {
                //ET-2368 BEGIN
                authCookie.HttpOnly = true;
                authCookie.Secure = true;
                //ET-2368 END
                string encTicket = authCookie.Value;
                if (!String.IsNullOrEmpty(encTicket))
                {
                    var ticket = FormsAuthentication.Decrypt(encTicket);
                    var id = new UserIdentity(ticket);
                    var userRoles = Roles.GetRolesForUser(id.Name);
                    var prin = new GenericPrincipal(id, userRoles);
                    HttpContext.Current.User = prin;
                }
                //ET-2368 BEGIN
                HttpContext.Current.Response.Cookies.Set(authCookie);
                //ET-2368 END
            }
        }


        protected void Application_Error()
        {
            Exception exception = Server.GetLastError();
            Server.ClearError();

            Response.Clear();
            Response.TrySkipIisCustomErrors = true;

            var httpContext = new HttpContextWrapper(HttpContext.Current);
            var currentRoute = RouteTable.Routes.GetRouteData(httpContext);
            string currentController = currentRoute?.Values["controller"]?.ToString() ?? HttpContext.Current.Request.RawUrl;
            string currentAction = currentRoute?.Values["action"]?.ToString() ?? HttpContext.Current.Request.RawUrl;

            Logger.Instance.Error($"Error in Controller: {currentController}, Action: {currentAction}, " +
                                 $"URL: {HttpContext.Current.Request.Url} " +
                                 $"Type: {HttpContext.Current.Request.RequestType} " +
                                 $"Error: {(exception.InnerException != null && !string.IsNullOrEmpty(exception.InnerException.Message) ? exception.InnerException.Message : exception.Message)}");

            var routeData = new RouteData();
            int errorCode = -1;
            routeData.Values["controller"] = "Error";
            routeData.Values["action"] = "Generic";
            routeData.Values["exception"] = exception;

            if (exception.GetType() == typeof(HttpException))
            {
                var httpException = (HttpException)exception;
                errorCode = httpException.GetHttpCode();
                routeData.Values["statusCode"] = errorCode;
            }
            else
            {
                routeData.Values["statusCode"] = 500;
            }

            //as requested, we try to exclude 403 error because it could be linked to permissions json output
            if (errorCode == 403)
            {
                return;
            }


            Response.StatusCode = (int)routeData.Values["statusCode"];

            IController errorController = new Controllers.ErrorController();
            var rc = new RequestContext(new HttpContextWrapper(Context), routeData);
            errorController.Execute(rc);
        }
    }
}