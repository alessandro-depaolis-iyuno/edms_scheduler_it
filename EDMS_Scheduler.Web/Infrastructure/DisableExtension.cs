using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public static class DisableExtension
    {
        public static   MvcHtmlString Disableif(this MvcHtmlString htmlString,Func<bool> expression )
        {
            if (expression.Invoke())
            {
                var html = htmlString.ToString();
                const string disabled = "\"disabled\"";
                const string readOnly = "\"disabled\"";
                html = html.Insert(html.IndexOf(">", StringComparison.Ordinal), " disabled= " + disabled + " readonly= " + readOnly);
                return new MvcHtmlString(html);
            }
            return htmlString;
        }
    }
}