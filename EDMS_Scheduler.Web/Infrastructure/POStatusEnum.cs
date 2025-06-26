using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Infrastructure
{
    
    public enum POStatusEnum
    {
        [Description("Draft")]
        Draft = 1,
        [Description("Issued")]
        Issued = 2,
         [Description("Invoiced")]
        Invoiced = 3,
          [Description("Cancelled")]
        Cancelled = 4,
    }
}