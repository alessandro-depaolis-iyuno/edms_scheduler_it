using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Models
{
    public class HiringModel
    {
        public string Resource { get; set; }

        public string NavisionCode { get; set; }
        public string Project { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

      

        public string Room { get; set; }

        public int ShiftsNo { get; set; }


    }
}