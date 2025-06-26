using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Models
{
    public class GridLabViewModel
    {
        public IEnumerable<LabViewModel> labList { get; set; }
    }
}