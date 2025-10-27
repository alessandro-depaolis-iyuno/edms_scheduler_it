using EDMS_Scheduler.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Infrastructure.DataTableAjax
{
    public class OverviewSearchClass : TimeLine
    {
        public string Facility { get; set; }
         
        public string PrjTitle { get; set; }
        public string NavNumber { get; set; }
        
        public string EpsNumber { get; set; }
        public string EpsOrigTitle { get; set; }
        public string EpsTranslTitle { get; set; }
        public string EpisodeStatuDescription { get; set; }
        
    }
}