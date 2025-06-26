using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using EDMS_Scheduler.Web.Models;

namespace EDMS_Scheduler.Web.Models
{
    public class BillingProjectViewModel
    {
        public string ResourceDisplayName { get; set; }

        public List<BillingProjectViewModelProjectsData> ProjectsData { get; set; }
    }



    public class BillingProjectViewModelProjectsData 
{
     public int idprogetto { get; set; }
        public int idrisorsa { get; set; }

        public string DisplayName { get; set; }
        public List<TurnoBillingModel> Turni { get; set; }

        public decimal costo { get; set; }
}
}