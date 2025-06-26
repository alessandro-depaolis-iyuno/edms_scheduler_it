using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Models
{
    public class WOListModel
    {
        public int Id { get; set; }
        public DateTime startdate { get; set; }
        public DateTime enddate { get; set; }
        public string resource { get; set; }
        public string director { get; set; }
        public string status { get; set; }
        public int statusid { get; set; }
        public string laboratory { get; set; }
    }
}