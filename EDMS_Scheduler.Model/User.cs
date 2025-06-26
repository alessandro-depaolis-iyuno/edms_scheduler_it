using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace EDMS_Scheduler.Model
{
    [Table("Users")]
    public partial class User
    {
        public User()
        {
            Roleses = new HashSet<Roles>();
            Projects = new HashSet<Progetto>();
            TransferDetails = new HashSet<TransferDetails>();
            Tracker = new HashSet<UserHistory>();

        }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int IdUtente { get; set; }
        [StringLength(50)]
        [Required]
        public string UserName { get; set; }
        [StringLength(254)]
        [Required]
        public string Email { get; set; }
        [MaxLength(20)]
        [Required]
        public byte[] Password { get; set; }
        [Required]
        public bool Attivo { get; set; }
        public string Nome { get; set; }
        public string Cognome { get; set; }
        public string FullName { get; set; }


        public int IdOffice { get; set; }
        public string DispatcherJwtToken { get; set; }
        public bool DispatcherSubscription { get; set; } = false;
        public string DispatcherRoles { get; set; }


        [ForeignKey("IdOffice")]
        public virtual Office Office { get; set; }
        public virtual ICollection<Roles> Roleses { get; set; }
        public virtual ICollection<Progetto> Projects { get; set; }

        public  ICollection<TransferDetails> TransferDetails { get; set; }
        public virtual ICollection<UserHistory> Tracker { get; set; }


    }
}
