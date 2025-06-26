using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Models
{
    public class WOFromEDMS
    {
        public int IdProject { get; set; }

        public List<EDMSWO> Shifts { get; set; }
    }
}