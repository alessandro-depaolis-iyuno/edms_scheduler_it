using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using EDMS_Scheduler.Model;

namespace EDMS_Scheduler.Web.Models
{
   public  class PaymentLinesLogVM
   {
       public PaymentLine model { get; set; }
       public DateTime searchdata { get; set; }
       public bool toexcel { get; set; }
       public List<LogUploadPaymentLine> LogUploadPaymentLines { get; set; } 

   }
}
