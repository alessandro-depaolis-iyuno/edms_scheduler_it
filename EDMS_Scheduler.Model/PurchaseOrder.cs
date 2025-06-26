using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Model
{
    [Table("PurchaseOrders")]
    public class PurchaseOrder
    {
        public PurchaseOrder()
        {
            this.Projects = new HashSet<Progetto>();
            this.Resources = new HashSet<Risorsa>();
            this.Documents=new HashSet<PoDocuments>();
            this.POResourcesInfo = new HashSet<POResourcesInfo>();
            this.PoProjectInfo = new HashSet<POProjectInfo>();
           // this.Vendors=new HashSet<Vendor>();
        }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idPurchaseOder { get; set; }

        //[Required(ErrorMessage = "PO number is required")]
        [Display(Name = "PO NUMBER")]
        public string PONumber { get; set; }

        public bool Isresource { get; set; }
        //1=Attivo o 2=Passivo
        public int PurchaseOrderType { get; set; }

        //Solo se PO passivo
        public int? IdVendor { get; set; }

        //Solo se PO attivo
        public int? IdCustomer { get; set; }

        public decimal Amount { get; set; }

        public int IdPOStatus { get; set; }

        public int? referringMonth { get; set; }
        public int? referringYear { get; set; }
        
        [Required(ErrorMessage = "Insert Days")]
        public int PaymentTermsDay { get; set; }
        public string Description { get; set; }

        public bool IncludeVAT { get; set; }
        
        public bool Active { get; set; }
        public DateTime Creationdate { get; set; }

        public int? IdUserCreation { get; set; }

        public int? IdPOResourcesInfo { get; set; }

        [ForeignKey("IdUserCreation")]

        public User UserCreation { get; set; }


        [ForeignKey("IdPOStatus")]
        public virtual POStatus PoStatus { get; set; }

        [ForeignKey("IdCustomer")]
        public virtual Client Customer { get; set; }

        [ForeignKey("IdVendor")]
        public virtual Vendor Vendor { get; set; }


        public virtual ICollection<POResourcesInfo> POResourcesInfo { get; set; }
        public virtual ICollection<POProjectInfo> PoProjectInfo { get; set; }

  
        public virtual ICollection<Risorsa> Resources { get; set; }
        public virtual ICollection<Progetto> Projects { get; set; }
        public virtual ICollection<PoDocuments> Documents { get; set; }
       // public virtual ICollection<Vendor> Vendors { get; set; }

       
    }
}
