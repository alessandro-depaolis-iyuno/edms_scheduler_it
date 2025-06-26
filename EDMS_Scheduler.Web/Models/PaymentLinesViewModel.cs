using EDMS_Scheduler.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;


namespace EDMS_Scheduler.Web.Models
{
    public class PaymentLinesViewModel:PaymentLine
    {
        public string Titolo { get; set; }
        public string NavisionCode { get; set; }

    }
}