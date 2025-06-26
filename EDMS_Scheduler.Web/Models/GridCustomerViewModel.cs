using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Models
{
    public class GridCustomerViewModel
    {
        public IEnumerable<CustomerViewModel> custList { get; set; }
    }
}