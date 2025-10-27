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
using WarehouseDetailsViewModel = EDMS_Scheduler.Web.Infrastructure.WarehouseDetailsViewModel;

namespace EDMS_Scheduler.Web.Controllers
{
    public class WarehousesController : Controller
    {
        private IEDMSUnitOfWork uow;
        public WarehousesController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }

        // GET: Warehouses
        public ActionResult Index()
        {
            var result = uow.Warehouses.OrderBy(w => w.Name).ToList();
            return View(uow.Warehouses.OrderBy(w => w.Name).ToList());
        }

        // GET: Warehouses/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Warehouse warehouse = uow.Warehouses.Find(id);
            if (warehouse == null)
            {
                return HttpNotFound();
            }

            // Get stock items in this warehouse
            var stockItems = uow.ProductStocks
                .Where(ps => ps.WarehouseId == id)
                .Include(ps => ps.Product)
                .Include(ps => ps.Product.Category)
                .OrderBy(ps => ps.Product.Name)
                .ToList();

            // Get recent movements for this warehouse
            var recentMovements = uow.WarehouseMovements
                .Where(wm => wm.WarehouseId == id)
                .Include(wm => wm.Product)
                .OrderByDescending(wm => wm.MovementDate)
                .Take(10)
                .ToList();

            var viewModel = new WarehouseDetailsViewModel
            {
                Warehouse = warehouse,
                StockItems = stockItems,
                RecentMovements = recentMovements
            };

            return View(viewModel);
        }

        // GET: Warehouses/Create
        public ActionResult Create()
        {
            return View();
        }

        // POST: Warehouses/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "WarehouseId,Name,Description,Address,City,PostalCode,Active")] Warehouse warehouse)
        {
            if (ModelState.IsValid)
            {
                uow.Warehouses.Add(warehouse);
                uow.Commit();

                TempData["SuccessMessage"] = "Warehouse successfully created.";
                return RedirectToAction("Index");
            }

            return View(warehouse);
        }

        // GET: Warehouses/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Warehouse warehouse = uow.Warehouses.Find(id);
            if (warehouse == null)
            {
                return HttpNotFound();
            }

            return View(warehouse);
        }

        // POST: Warehouses/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "WarehouseId,Name,Description,Address,City,PostalCode,Active")] Warehouse warehouse)
        {
            if (ModelState.IsValid)
            {
                uow.Warehouses.AddOrUpdate(warehouse);
                uow.Commit();

                TempData["SuccessMessage"] = "Warehouse successfully updated.";
                return RedirectToAction("Index");
            }

            return View(warehouse);
        }

        // GET: Warehouses/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Warehouse warehouse = uow.Warehouses.Find(id);
            if (warehouse == null)
            {
                return HttpNotFound();
            }

            // Check if warehouse has dependencies
            bool hasStocks = uow.ProductStocks.Any(ps => ps.WarehouseId == id);
            bool hasMovements = uow.WarehouseMovements.Any(wm => wm.WarehouseId == id);

            ViewBag.HasDependencies = hasStocks || hasMovements;

            return View(warehouse);
        }

        // POST: Warehouses/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            // Check if warehouse has dependencies
            bool hasStocks = uow.ProductStocks.Any(ps => ps.WarehouseId == id);
            bool hasMovements = uow.WarehouseMovements.Any(wm => wm.WarehouseId == id);

            if (hasStocks || hasMovements)
            {
                // Instead of deleting, mark as inactive
                Warehouse warehouse = uow.Warehouses.Find(id);
                warehouse.Active = false;
                uow.Commit();

                TempData["WarningMessage"] = "Warehouse has related records and can't be deleted. It has been marked as inactive instead.";
            }
            else
            {
                // If no dependencies, delete the warehouse
                Warehouse warehouse = uow.Warehouses.Find(id);
                uow.Warehouses.Remove(warehouse);
                uow.Commit();

                TempData["SuccessMessage"] = "Warehouse successfully deleted.";
            }

            return RedirectToAction("Index");
        }

        // GET: Warehouses/Inventory/5
        public ActionResult Inventory(int? id, string searchTerm = null, int? categoryId = null)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Warehouse warehouse = uow.Warehouses.Find(id);
            if (warehouse == null)
            {
                return HttpNotFound();
            }

            // Prepare query for stock items
            var query = uow.ProductStocks
                .Where(ps => ps.WarehouseId == id)
                .Include(ps => ps.Product)
                .Include(ps => ps.Product.Category)
                .AsQueryable();

            // Apply category filter if provided
            if (categoryId.HasValue)
            {
                query = query.Where(ps => ps.Product.CategoryId == categoryId.Value);
            }

            // Apply search filter if provided
            if (!string.IsNullOrEmpty(searchTerm))
            {
                string search = searchTerm.ToLower();
                query = query.Where(ps =>
                    ps.Product.Name.ToLower().Contains(search) ||
                    ps.Product.Code.ToLower().Contains(search) ||
                    ps.Location.ToLower().Contains(search));
            }

            // Get stock items ordered by product name
            var stockItems = query.OrderBy(ps => ps.Product.Name).ToList();

            // Prepare view model
            var viewModel = new WarehouseInventoryViewModel
            {
                Warehouse = warehouse,
                StockItems = stockItems,
                SearchTerm = searchTerm,
                CategoryId = categoryId
            };

            // Prepare categories for filter dropdown
            ViewBag.Categories = new SelectList(uow.Categories.OrderBy(c => c.Name), "CategoryId", "Name", categoryId);

            return View(viewModel);
        }

        // POST: Warehouses/AdjustStock
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AdjustStock(int warehouseId, int productId, decimal newQuantity, string location, string reason)
        {
            var stockRecord = uow.ProductStocks
                .FirstOrDefault(ps => ps.WarehouseId == warehouseId && ps.ProductId == productId);

            if (stockRecord == null)
            {
                return HttpNotFound();
            }

            // Create inventory movement record
            decimal difference = newQuantity - stockRecord.Quantity;
            string movementType = difference >= 0 ? "Inventory+" : "Inventory-";

            var movement = new WarehouseMovement
            {
                ProductId = productId,
                WarehouseId = warehouseId,
                MovementDate = DateTime.Now,
                MovementType = movementType,
                Quantity = Math.Abs(difference),
                Reason = reason ?? "Inventory adjustment",
                Operator = User.Identity.Name
            };

            uow.WarehouseMovements.Add(movement);

            // Update stock quantity
            stockRecord.Quantity = newQuantity;

            // Update location if provided
            if (!string.IsNullOrEmpty(location))
            {
                stockRecord.Location = location;
            }

            uow.Commit();

            TempData["SuccessMessage"] = "Stock successfully adjusted.";
            return RedirectToAction("Inventory", new { id = warehouseId });
        }

        // GET: Warehouses/Transfer
        public ActionResult Transfer()
        {
            ViewBag.SourceWarehouseId = new SelectList(uow.Warehouses.Where(w => w.Active), "WarehouseId", "Name");
            ViewBag.DestinationWarehouseId = new SelectList(uow.Warehouses.Where(w => w.Active), "WarehouseId", "Name");

            return View(new WarehouseTransferViewModel());
        }

        // POST: Warehouses/Transfer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Transfer(WarehouseTransferViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Validate source and destination are different
                if (model.SourceWarehouseId == model.DestinationWarehouseId)
                {
                    ModelState.AddModelError("", "Source and destination warehouses must be different.");
                    ViewBag.SourceWarehouseId = new SelectList(uow.Warehouses.Where(w => w.Active), "WarehouseId", "Name", model.SourceWarehouseId);
                    ViewBag.DestinationWarehouseId = new SelectList(uow.Warehouses.Where(w => w.Active), "WarehouseId", "Name", model.DestinationWarehouseId);
                    return View(model);
                }

                // Check source stock
                var sourceStock = uow.ProductStocks
                    .FirstOrDefault(ps => ps.WarehouseId == model.SourceWarehouseId && ps.ProductId == model.ProductId);

                if (sourceStock == null || sourceStock.Quantity < model.Quantity)
                {
                    ModelState.AddModelError("Quantity", "Insufficient stock available in source warehouse.");
                    ViewBag.SourceWarehouseId = new SelectList(uow.Warehouses.Where(w => w.Active), "WarehouseId", "Name", model.SourceWarehouseId);
                    ViewBag.DestinationWarehouseId = new SelectList(uow.Warehouses.Where(w => w.Active), "WarehouseId", "Name", model.DestinationWarehouseId);
                    return View(model);
                }

                // Check destination stock
                var destStock = uow.ProductStocks
                    .FirstOrDefault(ps => ps.WarehouseId == model.DestinationWarehouseId && ps.ProductId == model.ProductId);

                // Perform the transfer

                try
                {
                    // 1. Create outgoing movement for source warehouse
                    var outMovement = new WarehouseMovement
                    {
                        ProductId = model.ProductId,
                        WarehouseId = model.SourceWarehouseId,
                        MovementDate = DateTime.Now,
                        MovementType = "Transfer Out",
                        Quantity = model.Quantity,
                        Reason = "Transfer to " + uow.Warehouses.Find(model.DestinationWarehouseId).Name,
                        Operator = User.Identity.Name
                    };

                    uow.WarehouseMovements.Add(outMovement);

                    // 2. Create incoming movement for destination warehouse
                    var inMovement = new WarehouseMovement
                    {
                        ProductId = model.ProductId,
                        WarehouseId = model.DestinationWarehouseId,
                        MovementDate = DateTime.Now,
                        MovementType = "Transfer In",
                        Quantity = model.Quantity,
                        Reason = "Transfer from " + uow.Warehouses.Find(model.SourceWarehouseId).Name,
                        Operator = User.Identity.Name
                    };

                    uow.WarehouseMovements.Add(inMovement);

                    // 3. Update source stock
                    sourceStock.Quantity -= model.Quantity;

                    // 4. Update or create destination stock
                    if (destStock == null)
                    {
                        destStock = new ProductStock
                        {
                            ProductId = model.ProductId,
                            WarehouseId = model.DestinationWarehouseId,
                            Quantity = model.Quantity,
                            Location = model.DestinationLocation ?? "Receiving"
                        };

                        uow.ProductStocks.Add(destStock);
                    }
                    else
                    {
                        destStock.Quantity += model.Quantity;

                        // Update location if provided
                        if (!string.IsNullOrEmpty(model.DestinationLocation))
                        {
                            destStock.Location = model.DestinationLocation;
                        }
                    }

                    uow.Commit();

                    TempData["SuccessMessage"] = $"Successfully transferred {model.Quantity} units of product from {uow.Warehouses.Find(model.SourceWarehouseId).Name} to {uow.Warehouses.Find(model.DestinationWarehouseId).Name}.";
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "An error occurred during the transfer: " + ex.Message);

                    ViewBag.SourceWarehouseId = new SelectList(uow.Warehouses.Where(w => w.Active), "WarehouseId", "Name", model.SourceWarehouseId);
                    ViewBag.DestinationWarehouseId = new SelectList(uow.Warehouses.Where(w => w.Active), "WarehouseId", "Name", model.DestinationWarehouseId);
                    return View(model);
                }

            }

            ViewBag.SourceWarehouseId = new SelectList(uow.Warehouses.Where(w => w.Active), "WarehouseId", "Name", model.SourceWarehouseId);
            ViewBag.DestinationWarehouseId = new SelectList(uow.Warehouses.Where(w => w.Active), "WarehouseId", "Name", model.DestinationWarehouseId);
            return View(model);
        }

        // GET: Warehouses/GetProductsInWarehouse
        [HttpGet]
        public ActionResult GetProductsInWarehouse(int warehouseId)
        {
            var products = uow.ProductStocks
                .Where(ps => ps.WarehouseId == warehouseId && ps.Quantity > 0)
                .Select(ps => new
                {
                    id = ps.ProductId,
                    text = ps.Product.Name + " (" + ps.Product.Code + ") - " + ps.Quantity + " available",
                    quantity = ps.Quantity,
                    location = ps.Location
                })
                .OrderBy(p => p.text)
                .ToList();

            return Json(products, JsonRequestBehavior.AllowGet);
        }

        // GET: Warehouses/Movements/5
        public ActionResult Movements(int? id, DateTime? fromDate = null, DateTime? toDate = null, string movementType = null)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Warehouse warehouse = uow.Warehouses.Find(id);
            if (warehouse == null)
            {
                return HttpNotFound();
            }

            // Prepare query for movements
            var query = uow.WarehouseMovements
                .Where(wm => wm.WarehouseId == id)
                .Include(wm => wm.Product)
                .AsQueryable();

            // Apply date range filter if provided
            if (fromDate.HasValue)
            {
                query = query.Where(wm => wm.MovementDate >= fromDate.Value);
            }

            if (toDate.HasValue)
            {
                // Add one day to include the end date fully
                DateTime endDate = toDate.Value.AddDays(1);
                query = query.Where(wm => wm.MovementDate < endDate);
            }

            // Apply movement type filter if provided
            if (!string.IsNullOrEmpty(movementType))
            {
                query = query.Where(wm => wm.MovementType == movementType);
            }

            // Get movements ordered by date (most recent first)
            var movements = query.OrderByDescending(wm => wm.MovementDate).ToList();

            // Prepare view model
            var viewModel = new WarehouseMovementsViewModel
            {
                Warehouse = warehouse,
                Movements = movements,
                FromDate = fromDate,
                ToDate = toDate,
                MovementType = movementType
            };

            // Prepare movement types for filter dropdown
            var movementTypes = uow.WarehouseMovements
                .Where(wm => wm.WarehouseId == id)
                .Select(wm => wm.MovementType)
                .Distinct()
                .OrderBy(mt => mt)
                .ToList();

            ViewBag.MovementTypes = new SelectList(movementTypes, movementType);

            return View(viewModel);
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