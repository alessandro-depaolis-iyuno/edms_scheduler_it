using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Models
{
    public class PaymentLineChartWithEDMS
    {
        public string NavCode { get; set; }

        public string PrjTitle { get; set; }

        public decimal EstimatedTotalCost { get; set; }

        public decimal EstimatedSocialCharges { get; set; }
        public decimal TotalCost { get; set; }
        public decimal SocialCharges { get; set; }

        public decimal Payed { get; set; }

    }
}