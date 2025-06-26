using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Model
{
    [Table("Vendors")]
    public class Vendor
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int IdVendor { get; set; }

        public string VendorNo { get; set; }
        public string Description { get; set; }
        public string FiscalCode { get; set; }

        public string VAT { get; set; }

        public string Address { get; set; }
        public string City { get; set; }

        public string ZipCode { get; set; }

        public string Contact { get; set; }

        public int IdOffice { get; set; }


        
        public bool Deleletd { get; set; }

        [ForeignKey("IdOffice")]

        public virtual Office office { get; set; }

      //  public ICollection<PurchaseOrder> PurchaseOrders { get;set } 


    }
}
