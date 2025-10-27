using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Model
{
    [Table("ProductStocks")]
    public class ProductStock
    {
        [Key]
        public int ProductStockId { get; set; }

        // Foreign keys
        public int ProductId { get; set; }
        public int WarehouseId { get; set; }

        [Required]
        public decimal Quantity { get; set; }

        public decimal MinimumStock { get; set; }

        public decimal MaximumStock { get; set; }

        [MaxLength(200)]
        public string Location { get; set; }

        // Navigation properties
        [ForeignKey("ProductId")]
        public virtual Product Product { get; set; }

        [ForeignKey("WarehouseId")]
        public virtual Warehouse Warehouse { get; set; }
    }
}
