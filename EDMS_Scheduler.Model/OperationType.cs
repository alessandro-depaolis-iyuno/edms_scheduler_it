using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel;

namespace EDMS_Scheduler.Model
{
    public enum OperationType
    {
        [Description("Created")]
        Add = 1,
        [Description("Deleted")]
        Delete = 2,
        [Description("Modified")]
        Modify = 3
    }
}
