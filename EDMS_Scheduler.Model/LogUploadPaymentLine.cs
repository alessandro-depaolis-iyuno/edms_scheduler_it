using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Model
{
    [Table("LogUploadPaymentLine")]
    public class LogUploadPaymentLine
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idLogUploadPaymentLine { get; set; }

        public DateTime CreationDate { get; set; }
        public DateTime PID { get; set; }
        public string  NavCode { get; set; }
        public string PrjDesc { get; set; }

        public string PlDesc { get; set; }

        public string Message { get; set; }

        public bool PLCreated { get; set; }

        public string ClientManager { get; set; }

    }
}
