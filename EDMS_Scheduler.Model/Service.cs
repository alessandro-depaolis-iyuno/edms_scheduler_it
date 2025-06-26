using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Model
{
    [Table("Services")]
    public class Service
    {
          [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int IdService { get; set; }
        public string Description { get; set; }
        public int Position { get; set; }
    }
}
