using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using EDMS_Scheduler.Model;
 

namespace EDMS_Scheduler.Infrastructure
{
    public interface IEDMSUnitOfWork : IUnitOfWork, IDisposable
    {
        DbSet<User> Utenti { get; set; }
        DbSet<Roles> Ruoli { get; set; }

        DbSet<Client> Clienti { get; set; }
        DbSet<Laboratorio> Laboratori { get; set; }
        DbSet<Progetto> Progetti { get; set; }
        DbSet<TimeLine> TimeLines { get; set; }
        DbSet<Status> Stati { get; set; }
        DbSet<Risorsa> Risorse { get; set; }
        DbSet<Activity> Activities { get; set; }
        DbSet<Turni> Turni { get; set; }

        DbSet<ChangeLog> ChangeLogs { get; set; }
        DbSet<Holiday> Holidays { get; set; }
        DbSet<Office> Offices { get; set; }
        DbSet<PaymentLine> PaymentLines { get; set; }

        DbSet<LogUploadPaymentLine> LogUploadPaymentLines { get; set; }
        DbSet<Service> Service { get; set; }
        DbSet<WorkOrderFromEDMS> WorkOrderFromEDMS { get; set; }
        DbSet<PurchaseOrder> PurchaseOrders { get; set; }

        DbSet<POStatus> PoStatus { get; set; }
        DbSet<Vendor> Vendor { get; set; }
        DbSet<PONumber> PONumber { get; set; }
        DbSet<PoDocuments> PoDocuments { get; set; }
        DbSet<POResourcesInfo> PoResourcesInfos { get; set; }
        DbSet<POProjectInfo> POProjectInfos { get; set; }
        DbSet<TransferDetails> TransferDetails { get; set; }
        DbSet<TransferStatus> TransferStatus { get; set; }
        
        DbSet<TranfserDetailHistory> TranfserDetailHistory { get; set; }

        DbSet<Supplier> Suppliers { get; set; }
        DbSet<Category> Categories { get; set; }
        DbSet<Product> Products { get; set; }
        DbSet<Warehouse> Warehouses { get; set; }
        DbSet<ProductStock> ProductStocks { get; set; }
        DbSet<Order> Orders { get; set; }
        DbSet<OrderDetail> OrderDetails { get; set; }
        DbSet<WarehouseMovement> WarehouseMovements { get; set; }

    }
}
