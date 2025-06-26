using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Model
{
    public class TranfserDetailHistory
    {

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int IdTranfserDetailHistory { get; set; }
        public DateTime Date { get; set; }

        public string Description { get; set; }


        public int IdUser { get; set; }
        [ForeignKey("IdUser")]

        public User User { get; set; }
        public int IdTransferDetail { get; set; }

        [ForeignKey("IdTransferDetail")]
        public TransferDetails TransferDetails { get; set; }



    }
}
