using System;
using System.Data.Entity;
using System.Data.Entity.Migrations;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Web.Mvc;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;
using OfficeOpenXml.FormulaParsing.Excel.Functions.Math;

namespace EDMS_Scheduler.Controllers
{
    public class ProductStockController : Controller
    {
        private IEDMSUnitOfWork uow;
        public ProductStockController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }


        // GET: ProductStock
        public async Task<ActionResult> Index()
        {
            var productStocks = uow.ProductStocks
                .Include(p => p.Product)
                .Include(p => p.Warehouse);
            return View(await productStocks.ToListAsync());
        }

        // GET: ProductStock/Details/5
        public async Task<ActionResult> Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            ProductStock productStock = await uow.ProductStocks
                .Include(p => p.Product)
                .Include(p => p.Warehouse)
                .FirstOrDefaultAsync(m => m.ProductStockId == id);
            if (productStock == null)
            {
                return HttpNotFound();
            }
            return View(productStock);
        }

        // GET: ProductStock/Create
        public ActionResult Create()
        {
            ViewBag.ProductId = new SelectList(uow.Products, "ProductId", "Name");
            ViewBag.WarehouseId = new SelectList(uow.Warehouses, "WarehouseId", "Name");
            return View();
        }

        // POST: ProductStock/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Create([Bind(Include = "ProductStockId,ProductId,WarehouseId,Quantity,MinimumStock,MaximumStock,Location")] ProductStock productStock)
        {
            if (ModelState.IsValid)
            {
                uow.ProductStocks.Add(productStock);
                uow.Commit();
                return RedirectToAction("Index");
            }

            ViewBag.ProductId = new SelectList(uow.Products, "ProductId", "Name", productStock.ProductId);
            ViewBag.WarehouseId = new SelectList(uow.Warehouses, "WarehouseId", "Name", productStock.WarehouseId);
            return View(productStock);
        }

        // GET: ProductStock/Edit/5
        public async Task<ActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            ProductStock productStock = await uow.ProductStocks.FindAsync(id);
            if (productStock == null)
            {
                return HttpNotFound();
            }
            ViewBag.ProductId = new SelectList(uow.Products, "ProductId", "Name", productStock.ProductId);
            ViewBag.WarehouseId = new SelectList(uow.Warehouses, "WarehouseId", "Name", productStock.WarehouseId);
            return View(productStock);
        }

        // POST: ProductStock/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Edit([Bind(Include = "ProductStockId,ProductId,WarehouseId,Quantity,MinimumStock,MaximumStock,Location")] ProductStock productStock)
        {
            if (ModelState.IsValid)
            {
                uow.ProductStocks.AddOrUpdate(productStock);
                uow.Commit();
                return RedirectToAction("Index");
            }
            ViewBag.ProductId = new SelectList(uow.Products, "ProductId", "Name", productStock.ProductId);
            ViewBag.WarehouseId = new SelectList(uow.Warehouses, "WarehouseId", "Name", productStock.WarehouseId);
            return View(productStock);
        }

        // GET: ProductStock/Delete/5
        public async Task<ActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            ProductStock productStock = await uow.ProductStocks
                .Include(p => p.Product)
                .Include(p => p.Warehouse)
                .FirstOrDefaultAsync(m => m.ProductStockId == id);
            if (productStock == null)
            {
                return HttpNotFound();
            }
            return View(productStock);
        }

        // POST: ProductStock/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DeleteConfirmed(int id)
        {
            ProductStock productStock = await uow.ProductStocks.FindAsync(id);
            uow.ProductStocks.Remove(productStock);
            uow.Commit();
            return RedirectToAction("Index");
        }

        // GET JSON data for DataTables
        public async Task<JsonResult> GetData()
        {
            var productStocks = await uow.ProductStocks
                .Include(p => p.Product)
                .Include(p => p.Warehouse)
                .Select(p => new {
                    id = p.ProductStockId,
                    product = p.Product.Name,
                    warehouse = p.Warehouse.Name,
                    quantity = p.Quantity,
                    minimumStock = p.MinimumStock,
                    maximumStock = p.MaximumStock,
                    location = p.Location
                })
                .ToListAsync();

            return Json(new { data = productStocks }, JsonRequestBehavior.AllowGet);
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