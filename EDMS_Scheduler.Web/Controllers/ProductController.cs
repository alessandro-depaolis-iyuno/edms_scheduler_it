using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;

using EDMS_Scheduler.Model;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Web.Infrastructure;
using System.Data.Entity.Migrations;
using static EDMS_Scheduler.Web.Infrastructure.WharehouseVM;
namespace EDMS_Scheduler.Web.Controllers

{
    public class ProductsController : Controller
    {
        private IEDMSUnitOfWork uow;
        public ProductsController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }

        // GET: Products
        public ActionResult Index()
        {
            //var products = uow.Products
            //    .Include(p => p.Supplier)
            //    .Include(p => p.Category)
            //    .OrderBy(p => p.Name)
            //    .ToList();

            //return View(products);
            return View();
        }

        // GET: Products/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Product product = uow.Products
                .Include(p => p.Supplier)
                .Include(p => p.Category)
                .Include(p => p.ProductStocks)
                .FirstOrDefault(p => p.ProductId == id);

            if (product == null)
            {
                return HttpNotFound();
            }

            // Get stock levels across all warehouses
            var stockLevels = uow.ProductStocks
                .Where(ps => ps.ProductId == id)
                .Include(ps => ps.Warehouse)
                .ToList();

            // Get recent movements
            var recentMovements = uow.WarehouseMovements
                .Where(wm => wm.ProductId == id)
                .Include(wm => wm.Warehouse)
                .OrderByDescending(wm => wm.MovementDate)
                .Take(10)
                .ToList();

            // Create view model
            var viewModel = new WharehouseVM.ProductDetailsViewModel
            {
                Product = product,
                StockLevels = stockLevels,
                RecentMovements = recentMovements
            };

            return View(viewModel);
        }

        // GET: Products/Create
        public ActionResult Create()
        {
            ViewBag.SupplierId = new SelectList(uow.Suppliers.Where(s => s.Active), "SupplierId", "CompanyName");
            ViewBag.CategoryId = new SelectList(uow.Categories, "CategoryId", "Name");
            return View();
        }

        // POST: Products/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "ProductId,Code,Name,Description,PurchasePrice,SellingPrice,UnitOfMeasure,Active,SupplierId,CategoryId")] Product product)
        {
            if (ModelState.IsValid)
            {
                // Check if product code already exists
                if (uow.Products.Any(p => p.Code == product.Code))
                {
                    ModelState.AddModelError("Code", "Product code already exists.");
                    ViewBag.SupplierId = new SelectList(uow.Suppliers.Where(s => s.Active), "SupplierId", "CompanyName", product.SupplierId);
                    ViewBag.CategoryId = new SelectList(uow.Categories, "CategoryId", "Name", product.CategoryId);
                    return View(product);
                }

                uow.Products.Add(product);
                uow.Commit();

                TempData["SuccessMessage"] = "Product successfully created.";
                return RedirectToAction("Index");
            }

            ViewBag.SupplierId = new SelectList(uow.Suppliers.Where(s => s.Active), "SupplierId", "CompanyName", product.SupplierId);
            ViewBag.CategoryId = new SelectList(uow.Categories, "CategoryId", "Name", product.CategoryId);
            return View(product);
        }

        // GET: Products/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Product product = uow.Products.Find(id);
            if (product == null)
            {
                return HttpNotFound();
            }

            ViewBag.SupplierId = new SelectList(uow.Suppliers.Where(s => s.Active), "SupplierId", "CompanyName", product.SupplierId);
            ViewBag.CategoryId = new SelectList(uow.Categories, "CategoryId", "Name", product.CategoryId);
            return View(product);
        }

        // POST: Products/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "ProductId,Code,Name,Description,PurchasePrice,SellingPrice,UnitOfMeasure,Active,SupplierId,CategoryId")] Product product)
        {
            if (ModelState.IsValid)
            {
                // Check if product code already exists (for another product)
                if (uow.Products.Any(p => p.Code == product.Code && p.ProductId != product.ProductId))
                {
                    ModelState.AddModelError("Code", "Product code already exists.");
                    ViewBag.SupplierId = new SelectList(uow.Suppliers.Where(s => s.Active), "SupplierId", "CompanyName", product.SupplierId);
                    ViewBag.CategoryId = new SelectList(uow.Categories, "CategoryId", "Name", product.CategoryId);
                    return View(product);
                }
                uow.Products.AddOrUpdate(product);
                //uow.Entry(product).State = EntityState.Modified;
                uow.Commit();

                TempData["SuccessMessage"] = "Product successfully updated.";
                return RedirectToAction("Index");
            }

            ViewBag.SupplierId = new SelectList(uow.Suppliers.Where(s => s.Active), "SupplierId", "CompanyName", product.SupplierId);
            ViewBag.CategoryId = new SelectList(uow.Categories, "CategoryId", "Name", product.CategoryId);
            return View(product);
        }

        // GET: Products/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Product product = uow.Products
                .Include(p => p.Supplier)
                .Include(p => p.Category)
                .FirstOrDefault(p => p.ProductId == id);

            if (product == null)
            {
                return HttpNotFound();
            }

            // Check if product has dependencies
            bool hasStocks = uow.ProductStocks.Any(ps => ps.ProductId == id);
            bool hasOrders = uow.OrderDetails.Any(od => od.ProductId == id);
            bool hasMovements = uow.WarehouseMovements.Any(wm => wm.ProductId == id);

            ViewBag.HasDependencies = hasStocks || hasOrders || hasMovements;

            return View(product);
        }

        // POST: Products/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            // Check if product has dependencies
            bool hasStocks = uow.ProductStocks.Any(ps => ps.ProductId == id);
            bool hasOrders = uow.OrderDetails.Any(od => od.ProductId == id);
            bool hasMovements = uow.WarehouseMovements.Any(wm => wm.ProductId == id);

            if (hasStocks || hasOrders || hasMovements)
            {
                // Instead of deleting, mark as inactive
                Product product = uow.Products.Find(id);
                product.Active = false;
                uow.Commit();

                TempData["WarningMessage"] = "Product has related records and can't be deleted. It has been marked as inactive instead.";
            }
            else
            {
                // If no dependencies, delete the product
                Product product = uow.Products.Find(id);
                uow.Products.Remove(product);
                uow.Commit();

                TempData["SuccessMessage"] = "Product successfully deleted.";
            }

            return RedirectToAction("Index");
        }

        // GET: Products/Stock/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Stock(ProductStockViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Recupera il prodotto
                var product = uow.Products.Find(model.Product.ProductId);

                // Trova o crea il record di stock
                var stockRecord = uow.ProductStocks.FirstOrDefault(ps =>
                    ps.ProductId == model.Product.ProductId &&
                    ps.WarehouseId == model.WarehouseId);

                if (stockRecord == null)
                {
                    // Se non esiste, crealo
                    stockRecord = new ProductStock
                    {
                        ProductId = model.Product.ProductId,
                        WarehouseId = model.WarehouseId.Value,
                        Quantity = 0
                    };
                    uow.ProductStocks.Add(stockRecord);
                }

                // Aggiorna la quantità in base al tipo di movimento
                if (model.MovementType == "Incoming")
                {
                    stockRecord.Quantity += model.Quantity;
                }
                else if (model.MovementType == "Outgoing")
                {
                    stockRecord.Quantity -= model.Quantity;
                }

                // Registra il movimento
                var movement = new WarehouseMovement
                {
                    ProductId = model.Product.ProductId,
                    WarehouseId = model.WarehouseId.Value,
                    MovementDate = model.MovementDate,
                    MovementType = model.MovementType,
                    Quantity = model.Quantity,
                    Reason = model.Reason
                };

                uow.WarehouseMovements.Add(movement);
                uow.Commit();

                TempData["SuccessMessage"] = "Movement recorded successfully.";
                return RedirectToAction("Stock", new { id = model.Product.ProductId });
            }

            // Recupera i dati in caso di errore di validazione
            model.Product = uow.Products.Find(model.Product.ProductId);
            model.CurrentStocks = uow.ProductStocks
                .Where(ps => ps.ProductId == model.Product.ProductId)
                .Include(ps => ps.Warehouse)
                .ToList();
            model.AllWarehouses = uow.Warehouses.Where(w => w.Active).ToList();

            return View(model);
        }

        // POST: Products/UpdateStock
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateStock(int productId, int warehouseId, decimal quantity, decimal? minimumStock, decimal? maximumStock, string location)
        {
            // Find existing stock record
            var stockRecord = uow.ProductStocks
                .FirstOrDefault(ps => ps.ProductId == productId && ps.WarehouseId == warehouseId);

            if (stockRecord == null)
            {
                // Create new stock record
                stockRecord = new ProductStock
                {
                    ProductId = productId,
                    WarehouseId = warehouseId,
                    Quantity = quantity,
                    MinimumStock = minimumStock ?? 0,
                    MaximumStock = maximumStock ?? 0,
                    Location = location
                };

                uow.ProductStocks.Add(stockRecord);
            }
            else
            {
                // Update existing stock record
                stockRecord.Quantity = quantity;
                stockRecord.MinimumStock = minimumStock ?? stockRecord.MinimumStock;
                stockRecord.MaximumStock = maximumStock ?? stockRecord.MaximumStock;
                stockRecord.Location = location ?? stockRecord.Location;
            }

            // Create inventory movement record
            var movement = new WarehouseMovement
            {
                ProductId = productId,
                WarehouseId = warehouseId,
                MovementDate = DateTime.Now,
                MovementType = "Inventory",
                Quantity = quantity,
                Reason = "Manual stock update",
                Operator = User.Identity.Name
            };

            uow.WarehouseMovements.Add(movement);

            uow.Commit();

            TempData["SuccessMessage"] = "Stock level successfully updated.";
            return RedirectToAction("Stock", new { id = productId });
        }

        // GET: Products/StockMovement/5
        public ActionResult StockMovement(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Product product = uow.Products.Find(id);
            if (product == null)
            {
                return HttpNotFound();
            }

            ViewBag.WarehouseId = new SelectList(uow.Warehouses.Where(w => w.Active), "WarehouseId", "Name");

            var movementViewModel = new WharehouseVM.ProductMovementViewModel
            {
                ProductId = product.ProductId,
                ProductName = product.Name,
                ProductCode = product.Code,
                MovementDate = DateTime.Now
            };

            return View(movementViewModel);
        }

        // POST: Products/StockMovement
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult StockMovement(WharehouseVM.ProductMovementViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Get current stock
                var stockRecord = uow.ProductStocks
                    .FirstOrDefault(ps => ps.ProductId == model.ProductId && ps.WarehouseId == model.WarehouseId);

                // For outgoing movements, check stock availability
                if (model.MovementType == "Outgoing" && (stockRecord == null || stockRecord.Quantity < model.Quantity))
                {
                    ModelState.AddModelError("Quantity", "Insufficient stock available.");
                    ViewBag.WarehouseId = new SelectList(uow.Warehouses.Where(w => w.Active), "WarehouseId", "Name", model.WarehouseId);
                    return View(model);
                }

                // Create movement record
                var movement = new WarehouseMovement
                {
                    ProductId = model.ProductId,
                    WarehouseId = model.WarehouseId,
                    MovementDate = model.MovementDate,
                    MovementType = model.MovementType,
                    Quantity = model.Quantity,
                    Reason = model.Reason,
                    Operator = User.Identity.Name
                };

                uow.WarehouseMovements.Add(movement);

                // Update stock
                if (stockRecord == null)
                {
                    // Only create new stock record for incoming movements
                    if (model.MovementType == "Incoming")
                    {
                        stockRecord = new ProductStock
                        {
                            ProductId = model.ProductId,
                            WarehouseId = model.WarehouseId,
                            Quantity = model.Quantity
                        };

                        uow.ProductStocks.Add(stockRecord);
                    }
                }
                else
                {
                    // Update stock quantity
                    if (model.MovementType == "Incoming")
                    {
                        stockRecord.Quantity += model.Quantity;
                    }
                    else if (model.MovementType == "Outgoing")
                    {
                        stockRecord.Quantity -= model.Quantity;
                    }
                }

                uow.Commit();

                TempData["SuccessMessage"] = "Stock movement successfully recorded.";
                return RedirectToAction("Details", new { id = model.ProductId });
            }

            ViewBag.WarehouseId = new SelectList(uow.Warehouses.Where(w => w.Active), "WarehouseId", "Name", model.WarehouseId);
            return View(model);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                uow.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

