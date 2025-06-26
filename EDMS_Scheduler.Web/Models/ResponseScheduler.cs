using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Models
{
    public class ResponseScheduler
    {

        public int IdRisorsa { get; set; }
        public string Nominativo { get; set; }

        public List<Projects_Dates> projectsDateses { get; set; }



    }
}