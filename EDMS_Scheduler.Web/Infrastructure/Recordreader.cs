using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public class Recordreader
    {


        public int idresource { get; set; }
        public string name { get; set; }
        public string lastname { get; set; }
        public DateTime fromdate { get; set; }
        public DateTime todate { get; set; }
        public int floor { get; set; }
        public string studio { get; set; }
        public string titolo { get; set; }
        public string ruolo { get; set; }
        public string IsProDub { get; set; }

        public string facility { get; set; }
        public int idscheduler { get; set; }
    }
}