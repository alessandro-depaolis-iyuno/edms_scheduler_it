using EDMS_Scheduler.Model;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public class WarehouseDetailsViewModel
    {
        public Warehouse Warehouse { get; set; }
        public IEnumerable<ProductStock> StockItems { get; set; }
        public IEnumerable<WarehouseMovement> RecentMovements { get; set; }
    }

    public class WarehouseInventoryViewModel
    {
        public Warehouse Warehouse { get; set; }
        public IEnumerable<ProductStock> StockItems { get; set; }

        [Display(Name = "Search")]
        public string SearchTerm { get; set; }

        [Display(Name = "Category")]
        public int? CategoryId { get; set; }
    }

    public class WarehouseTransferViewModel
    {
        [Required]
        [Display(Name = "Source Warehouse")]
        public int SourceWarehouseId { get; set; }

        [Required]
        [Display(Name = "Destination Warehouse")]
        public int DestinationWarehouseId { get; set; }

        [Required]
        [Display(Name = "Product")]
        public int ProductId { get; set; }

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Quantity must be greater than 0")]
        public decimal Quantity { get; set; }

        [Display(Name = "Source Location")]
        public string SourceLocation { get; set; }

        [Display(Name = "Destination Location")]
        public string DestinationLocation { get; set; }

        [Display(Name = "Notes")]
        public string Notes { get; set; }
    }

    public class WarehouseMovementsViewModel
    {
        public Warehouse Warehouse { get; set; }
        public IEnumerable<WarehouseMovement> Movements { get; set; }

        [Display(Name = "From Date")]
        [DataType(DataType.Date)]
        public DateTime? FromDate { get; set; }

        [Display(Name = "To Date")]
        [DataType(DataType.Date)]
        public DateTime? ToDate { get; set; }

        [Display(Name = "Movement Type")]
        public string MovementType { get; set; }
    }
}