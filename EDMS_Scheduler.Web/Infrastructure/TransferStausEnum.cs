using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel;
namespace EDMS_Scheduler.Web.Infrastructure
{
    public enum TransferStausEnum
    {
        [Description("ToDo")]
        TODO = 1,
        [Description("InProgress")]
        INPROGRESS = 2,
        [Description("OnHold")]
        ONHOLD = 3,
        [Description("Completed")]
        COMPLETED = 4,
        
    }
}