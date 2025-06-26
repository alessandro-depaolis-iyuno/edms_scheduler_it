using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Models
{
    public class EDMSWO
    {
        public DateTime StartDateTime { get; set; }
        public DateTime EndDateTime { get; set; }

        public DateTime? EffectiveStartDateTime { get; set; }
        public string Note { get; set; }

        public bool Deleted { get; set; }


    }
}