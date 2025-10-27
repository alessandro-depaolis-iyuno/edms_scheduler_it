using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Model
{
    [Table("WarehouseMovements")]
    public class WarehouseMovement
    {
        [Key]
        public int MovementId { get; set; }

        // Foreign keys
        public int ProductId { get; set; }
        public int WarehouseId { get; set; }

        [Required]
        public DateTime MovementDate { get; set; }

        [Required]
        [MaxLength(50)]
        public string MovementType { get; set; } // Incoming, Outgoing, Inventory, Transfer

        [Required]
        public decimal Quantity { get; set; }

        public int? OrderId { get; set; }

        [MaxLength(200)]
        public string Reason { get; set; }

        [MaxLength(200)]
        public string Operator { get; set; }

        // Navigation properties
        [ForeignKey("ProductId")]
        public virtual Product Product { get; set; }

        [ForeignKey("WarehouseId")]
        public virtual Warehouse Warehouse { get; set; }
    }
}
