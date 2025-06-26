using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Models
{
    public class CustomerViewModel
    {
        public int Id { get; set; }
        public string Descrizione { get; set; }        
        public bool Active { get; set; }
    }
}