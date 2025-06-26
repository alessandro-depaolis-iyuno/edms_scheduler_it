using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Models
{
    public class Projects_Dates
    {
        public int IdProgetto { get; set; }
        public List<DateTime> Lista_date { get; set; }
    }
}