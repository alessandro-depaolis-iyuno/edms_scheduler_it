using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;

namespace EDMS_Scheduler.Model
{
    [Table("Progetti")]
    public partial class Progetto
    {
        public Progetto()
        {
            this.TimeLines = new HashSet<TimeLine>();
            this.ProjectActivities = new HashSet<ProjectActivity>();
            this.ProjectUsers = new HashSet<User>();
        }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idProgetto { get; set; }
        [Required(ErrorMessage = "Required")]
        public int idClient { get; set; }


        [StringLength(500)]
        [Required(ErrorMessage = "Required")]
        public string Titolo { get; set; }

        [Required(ErrorMessage = "Required")]
        public string WO_Number { get; set; }

        [Required(ErrorMessage = "Required")]
        public string Director { get; set; }
        public bool IsActive { get; set; }

        public bool Is_Closed { get; set; }

        //[Required(ErrorMessage = "Required")]
        public string PaymentLineCode { get; set; }

        public string PaymentLineProgressive { get; set; }
        public string MediaLocation { get; set; }

        [ForeignKey("idClient")]
        public virtual Client Cliente { get; set; }

        public int IdOffice { get; set; }

        public int? idStato { get; set; }

        public string DisplayName { get; set; }

        [ForeignKey("IdOffice")]
        public virtual Office Office { get; set; }
        public virtual ICollection<TimeLine> TimeLines { get; set; }
        public virtual ICollection<ProjectActivity> ProjectActivities { get; set; }
        public virtual ICollection<PaymentLine> Paymentlines { get; set; }

        [ForeignKey("idStato")]
        public virtual Status Stato { get; set; }


        public virtual ICollection<User> ProjectUsers { get; set; }

        public DateTime? CreationDate { get; set; }

        public int? IdUserCreation { get; set; }

        [ForeignKey("IdUserCreation")]
        public virtual User UserCreation { get; set; }


    }
}
