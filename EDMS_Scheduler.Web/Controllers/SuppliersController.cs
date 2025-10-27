using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Migrations;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using static EDMS_Scheduler.Web.Infrastructure.WharehouseVM;

namespace EDMS_Scheduler.Web.Controllers
{

    public class SuppliersController : Controller
    {
        private IEDMSUnitOfWork uow;
        public SuppliersController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }

        // GET: Suppliers
        public ActionResult Index()
        {
            return View(uow.Suppliers.OrderBy(s => s.CompanyName).ToList());
        }

        // GET: Suppliers/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Supplier supplier = uow.Suppliers.Find(id);
            if (supplier == null)
            {
                return HttpNotFound();
            }

            // Get the supplier's products
            var products = uow.Products
                .Where(p => p.SupplierId == id)
                .ToList();

            // Get recent orders
            var recentOrders = uow.Orders
                .Where(o => o.SupplierId == id)
                .OrderByDescending(o => o.OrderDate)
                .Take(5)
                .ToList();

            var viewModel = new SupplierDetailsViewModel
            {
                Supplier = supplier,
                Products = products,
                RecentOrders = recentOrders
            };

            return View(viewModel);
        }

        // GET: Suppliers/Create
        public ActionResult Create()
        {
            return View();
        }

        // POST: Suppliers/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "SupplierId,CompanyName,Address,City,PostalCode,Region,Country,Phone,Email,VatNumber,TaxCode,Active")] Supplier supplier)
        {
            if (ModelState.IsValid)
            {
                uow.Suppliers.Add(supplier);
                uow.Commit();

                TempData["SuccessMessage"] = "Supplier successfully created.";
                return RedirectToAction("Index");
            }

            return View(supplier);
        }

        // GET: Suppliers/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Supplier supplier = uow.Suppliers.Find(id);
            if (supplier == null)
            {
                return HttpNotFound();
            }

            return View(supplier);
        }

        // POST: Suppliers/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "SupplierId,CompanyName,Address,City,PostalCode,Region,Country,Phone,Email,VatNumber,TaxCode,Active")] Supplier supplier)
        {
            if (ModelState.IsValid)
            {
                uow.Suppliers.AddOrUpdate(supplier);
                //uow.Entry(supplier).State = EntityState.Modified;
                uow.Commit();

                TempData["SuccessMessage"] = "Supplier successfully updated.";
                return RedirectToAction("Index");
            }

            return View(supplier);
        }

        // GET: Suppliers/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Supplier supplier = uow.Suppliers.Find(id);
            if (supplier == null)
            {
                return HttpNotFound();
            }

            // Check if supplier has dependencies
            bool hasProducts = uow.Products.Any(p => p.SupplierId == id);
            bool hasOrders = uow.Orders.Any(o => o.SupplierId == id);

            ViewBag.HasDependencies = hasProducts || hasOrders;

            return View(supplier);
        }

        // POST: Suppliers/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            // Check if supplier has dependencies
            bool hasProducts = uow.Products.Any(p => p.SupplierId == id);
            bool hasOrders = uow.Orders.Any(o => o.SupplierId == id);

            if (hasProducts || hasOrders)
            {
                // Instead of deleting, mark as inactive
                Supplier supplier = uow.Suppliers.Find(id);
                supplier.Active = false;
                uow.Commit();

                TempData["WarningMessage"] = "Supplier has related records and can't be deleted. It has been marked as inactive instead.";
            }
            else
            {
                // If no dependencies, delete the supplier
                Supplier supplier = uow.Suppliers.Find(id);
                uow.Suppliers.Remove(supplier);
                uow.Commit();

                TempData["SuccessMessage"] = "Supplier successfully deleted.";
            }

            return RedirectToAction("Index");
        }

        // GET: Suppliers/Orders/5
        public ActionResult Orders(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Supplier supplier = uow.Suppliers.Find(id);
            if (supplier == null)
            {
                return HttpNotFound();
            }

            var orders = uow.Orders
                .Where(o => o.SupplierId == id)
                .OrderByDescending(o => o.OrderDate)
                .ToList();

            ViewBag.Supplier = supplier;
            return View(orders);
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