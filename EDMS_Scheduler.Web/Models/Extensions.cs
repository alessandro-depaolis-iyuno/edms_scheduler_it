using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Models
{
    public class Extensions
    {
        [Serializable]
        public class JavaScriptErrorException : Exception
        {
            public JavaScriptErrorException(string message)
                : base(message)
            {
            }
        }
    }
}