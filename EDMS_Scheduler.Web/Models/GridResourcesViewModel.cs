using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Models
{
    public class GridResourcesViewModel
    {
        public IEnumerable<ResourceViewModel> resList { get; set; }
    }
}