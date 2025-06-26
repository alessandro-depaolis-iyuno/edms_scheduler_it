using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Models
{
    public class GridViewModel
    {
        public IEnumerable<PrjViewModel> prjList { get; set; }
    }
}