using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using EDMS_Scheduler.Model;

namespace EDMS_Scheduler.Web.Models
{
    public class KPIViewModel : KPI
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
    }
}