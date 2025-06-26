using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Models
{
    public class LabViewModel
    {
        public int Id { get; set; }
        public string Descrizione { get; set; }        
        public bool Active { get; set; }
        public int Position { get; set; }
    }
}