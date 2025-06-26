using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Model
{
    [Table("PaymentLine")]
    public class PaymentLine
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int IdPaymentLine { get; set; }
        public string NavisionCode { get; set; }
        public int? IdProject { get; set; }
        public string Progressive { get; set; }
        
        public string EDMSProgressive { get; set; }
        public string ProjectManager { get; set; }

        public string PaymentType { get; set; }
        public string Description { get; set; }

        public bool RTI { get; set; }
        public bool ReadyToInvoice { get; set; }
        public bool Posted { get; set; }
        public string Status { get; set; }
        public string Reference { get; set; }

        public decimal Amount { get; set; }
        public decimal PostedAmount { get; set; }

        public string Supplier { get; set; }
        public string Customer { get; set; }

        public DateTime CreationDate { get; set; }
        public DateTime? AddingDate { get; set; }
        public DateTime? PlanningInvoiceDate { get; set; }
        public DateTime? PlanningDDate { get; set; }
        public DateTime? PlanningAddDate { get; set; }

        [ForeignKey("IdProject")]
        public virtual Progetto Progetto { get; set; }


    }
}
