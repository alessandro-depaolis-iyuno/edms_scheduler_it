using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using EDMS_Scheduler.Model;

namespace EDMS_Scheduler.Web.Models
{
    public class GridViewModelKPI
    {
        public string startdate { get; set; }
        public string enddate { get; set; }
        public IEnumerable<KPIViewModel> prjList { get; set; }
    }
}