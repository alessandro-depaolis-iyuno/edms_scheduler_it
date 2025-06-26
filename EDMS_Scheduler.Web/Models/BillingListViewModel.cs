using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using EDMS_Scheduler.Web.Models;

namespace EDMS_Scheduler.Web.Models
{
    public class BillingListViewModel
    {
        public string dataricerca { get; set; }
        public IQueryable<BillingModel> billList { get; set; }
    }
}