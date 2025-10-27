using EDMS_Scheduler.Model;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public class WharehouseVM
    {
        public class OrderReceiveViewModel
        {
            public int OrderId { get; set; }

            [Display(Name = "Order Number")]
            public string OrderNumber { get; set; }

            [Display(Name = "Supplier")]
            public string SupplierName { get; set; }

            [Required]
            [Display(Name = "Receive Date")]
            [DataType(DataType.Date)]
            public DateTime ReceiveDate { get; set; }

            [Required]
            [Display(Name = "Warehouse")]
            public int WarehouseId { get; set; }

            [Display(Name = "Storage Location")]
            public string LocationNotes { get; set; }

            [Display(Name = "Notes")]
            public string Notes { get; set; }

            public List<OrderReceiveDetailViewModel> OrderDetails { get; set; }
        }

        public class OrderReceiveDetailViewModel
        {
            public int OrderDetailId { get; set; }
            public int ProductId { get; set; }
            public string ProductName { get; set; }

            [Display(Name = "Ordered")]
            public decimal OrderedQuantity { get; set; }

            [Required]
            [Display(Name = "Received")]
            [Range(0, double.MaxValue, ErrorMessage = "Value must be greater than or equal to 0")]
            public decimal ReceivedQuantity { get; set; }

            [Display(Name = "Notes")]
            public string Notes { get; set; }
        }

        public class OrderFilterViewModel
        {
            [Display(Name = "Supplier")]
            public int? SupplierId { get; set; }

            [Display(Name = "Status")]
            public string OrderStatus { get; set; }

            [Display(Name = "From Date")]
            [DataType(DataType.Date)]
            public DateTime? FromDate { get; set; }

            [Display(Name = "To Date")]
            [DataType(DataType.Date)]
            public DateTime? ToDate { get; set; }

            [Display(Name = "Order Number")]
            public string OrderNumber { get; set; }
        }
        public class ProductDetailsViewModel
        {
            public Product Product { get; set; }
            public IEnumerable<ProductStock> StockLevels { get; set; }
            public IEnumerable<WarehouseMovement> RecentMovements { get; set; }
        }

        public class ProductStockViewModel
        {
            public Product Product { get; set; }
            public IEnumerable<ProductStock> CurrentStocks { get; set; }
            public IEnumerable<Warehouse> AllWarehouses { get; set; }

            // Aggiungi queste proprietà per il movimento di magazzino
            public int? WarehouseId { get; set; }
            public string MovementType { get; set; } = "Incoming";
            public DateTime MovementDate { get; set; } = DateTime.Now;
            public decimal Quantity { get; set; }
            public string Reason { get; set; }
        }

        public class ProductMovementViewModel
        {
            public int ProductId { get; set; }
            public string ProductName { get; set; }
            public string ProductCode { get; set; }

            [Required]
            public int WarehouseId { get; set; }

            [Required]
            public DateTime MovementDate { get; set; }

            [Required]
            [Display(Name = "Movement Type")]
            public string MovementType { get; set; }

            [Required]
            [Range(0.01, double.MaxValue, ErrorMessage = "Quantity must be greater than 0")]
            public decimal Quantity { get; set; }

            [Display(Name = "Reason")]
            public string Reason { get; set; }
        }

        // Supplier View Models
        public class SupplierDetailsViewModel
        {
            public Supplier Supplier { get; set; }
            public IEnumerable<Product> Products { get; set; }
            public IEnumerable<Order> RecentOrders { get; set; }
        }

        // Order View Models
        public class OrderCreateViewModel
        {
            [Required]
            [Display(Name = "Supplier")]
            public int SupplierId { get; set; }

            [Required]
            [Display(Name = "Order Date")]
            [DataType(DataType.Date)]
            public DateTime OrderDate { get; set; }

            [Display(Name = "Estimated Delivery Date")]
            [DataType(DataType.Date)]
            public DateTime? EstimatedDeliveryDate { get; set; }

            [Display(Name = "Notes")]
            public string Notes { get; set; }

            public List<OrderDetailViewModel> OrderDetails { get; set; }
        }

        public class OrderEditViewModel
        {
            public int OrderId { get; set; }

            [Display(Name = "Order Number")]
            public string OrderNumber { get; set; }

            [Required]
            [Display(Name = "Order Date")]
            [DataType(DataType.Date)]
            public DateTime OrderDate { get; set; }

            [Display(Name = "Estimated Delivery Date")]
            [DataType(DataType.Date)]
            public DateTime? EstimatedDeliveryDate { get; set; }

            [Display(Name = "Actual Delivery Date")]
            [DataType(DataType.Date)]
            public DateTime? ActualDeliveryDate { get; set; }

            [Required]
            [Display(Name = "Supplier")]
            public int SupplierId { get; set; }

            [Required]
            [Display(Name = "Status")]
            public string OrderStatus { get; set; }

            [Display(Name = "Notes")]
            public string Notes { get; set; }

            public List<OrderDetailViewModel> OrderDetails { get; set; }

            // Used when completing an order to indicate which warehouse receives the products
            [Display(Name = "Delivery Warehouse")]
            public int? SelectedWarehouseId { get; set; }
        }

        public class OrderDetailViewModel
        {
            public int OrderDetailId { get; set; }

            [Required]
            [Display(Name = "Product")]
            public int ProductId { get; set; }

            public string ProductName { get; set; }

            [Required]
            [Range(0.01, double.MaxValue, ErrorMessage = "Quantity must be greater than 0")]
            public decimal Quantity { get; set; }

            [Display(Name = "Unit Price")]
            [Range(0.01, double.MaxValue, ErrorMessage = "Price must be greater than 0")]
            public decimal UnitPrice { get; set; }

            [Range(0, 100, ErrorMessage = "Discount must be between 0 and 100")]
            public decimal Discount { get; set; }

            public string Notes { get; set; }
        }

        // Warehouse View Models
        public class WarehouseDetailsViewModel
        {
            public Warehouse Warehouse { get; set; }
            public IEnumerable<ProductStock> StockItems { get; set; }
            public IEnumerable<WarehouseMovement> RecentMovements { get; set; }
        }

        // Dashboard View Models
        public class DashboardViewModel
        {
            public int TotalProducts { get; set; }
            public int TotalSuppliers { get; set; }
            public int TotalWarehouses { get; set; }
            public int PendingOrders { get; set; }
            public decimal TotalInventoryValue { get; set; }
            public List<ProductStock> LowStockItems { get; set; }
            public List<Order> RecentOrders { get; set; }
            public List<WarehouseMovement> RecentMovements { get; set; }
        }

        // Report View Models
        public class StockReportViewModel
        {
            public int? WarehouseId { get; set; }
            public string WarehouseName { get; set; }
            public int? CategoryId { get; set; }
            public string CategoryName { get; set; }
            public List<ProductStockReportItem> StockItems { get; set; }
        }

        public class ProductStockReportItem
        {
            public int ProductId { get; set; }
            public string ProductCode { get; set; }
            public string ProductName { get; set; }
            public string CategoryName { get; set; }
            public string WarehouseName { get; set; }
            public decimal Quantity { get; set; }
            public decimal MinimumStock { get; set; }
            public string Location { get; set; }
            public decimal UnitValue { get; set; }
            public decimal TotalValue { get; set; }
            public bool IsLowStock { get; set; }
        }

        public class OrderReportViewModel
        {
            public DateTime? StartDate { get; set; }
            public DateTime? EndDate { get; set; }
            public int? SupplierId { get; set; }
            public string SupplierName { get; set; }
            public string OrderStatus { get; set; }
            public List<Order> Orders { get; set; }
            public decimal TotalAmount { get; set; }
        }

        public class MovementReportViewModel
        {
            public DateTime? StartDate { get; set; }
            public DateTime? EndDate { get; set; }
            public int? WarehouseId { get; set; }
            public string WarehouseName { get; set; }
            public string MovementType { get; set; }
            public List<WarehouseMovement> Movements { get; set; }
            public Dictionary<int, string> ProductNames { get; set; }
        }
    }
}