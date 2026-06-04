using System.Web;
using System.Web.Mvc;

namespace EDMS_Scheduler.Web
{
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            //filters.Add(new HandleErrorAttribute()); // Removed: intercepted unhandled exceptions before Application_Error, routing to legacy Shared/Error.cshtml instead of Error/Generic.cshtml
        }
    }
}