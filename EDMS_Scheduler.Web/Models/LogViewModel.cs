using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Models
{
    public class LogViewModel
    {
        public DateTime OperationDate { get; set; }
        public string Class { get; set; }
        public string Operation { get; set; }
        public string Property { get; set; }
        public string OldValue { get; set; }
        public string NewValue { get; set; }
        public string UserName { get; set; }

        
    }
}