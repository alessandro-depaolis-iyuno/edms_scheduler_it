using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Model
{
    [Table("TransferDetails")]
    public class TransferDetails
    {
        public TransferDetails()
        {
            TranfserDetailHistory = new HashSet<TranfserDetailHistory>();
        }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int IdTransferDetails { get; set; }
        public string path { get; set; }
        public string source { get; set; }
        public string episodes { get; set; }

        public int? IdUser { get; set; }
        public DateTime? start { get; set; }
        public DateTime? end { get; set; }

        public string Notes { get; set; }
        public string TransferNots { get; set; }

        public bool OnnlySource { get; set; } = false;
        public int idStatus { get; set; }

        public int IdTimeLine { get; set; }
        [ForeignKey("IdTimeLine")]
        public TimeLine TimeLine { get; set; }
        
        [ForeignKey("IdUser")]
        public User user { get; set; }

        [ForeignKey("idStatus")]
        public TransferStatus Status { get; set; }

        public virtual ICollection<TranfserDetailHistory> TranfserDetailHistory { get; set; }


    }
}
