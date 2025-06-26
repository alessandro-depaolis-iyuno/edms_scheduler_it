using PurchaseOrder = EDMS_Scheduler.Model.PurchaseOrder;

namespace EDMS_Scheduler.Web.Models
{
    public class POViewModel:PurchaseOrder
    {
        public int? IdProject { get; set; }
        public string IdProjects { get; set; }

        public string VMVendor { get; set; }

        public string VMProject { get; set; }

        public string VMProjectP { get; set; }

        public string VMCustomer { get; set; }

        public string UoMs { get; set; }

        public string Unitprice { get; set; }

        public int[] idresources_array { get; set; }

        public decimal[] resourcesamount_array { get; set; }

        public string IdResources { get; set; }

        public string ResourcesAmount { get; set; }
        public string qtys { get; set; }
        public string ProjectsAmount { get; set; }

        
        
    }
}