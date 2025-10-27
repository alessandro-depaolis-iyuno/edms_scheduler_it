using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using EDMS_Scheduler.Model;
using EDMS_Scheduler.Infrastructure;
using System.Data.Entity.Migrations;

namespace EDMS_Scheduler.Web.Controllers
{
    public class CategoriesController : Controller
    {
        private IEDMSUnitOfWork uow;

        public CategoriesController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }

        // GET: Categories
        public ActionResult Index()
        {
            return View();
        }

        // GET: Categories/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Category category = uow.Categories.Find(id);
            if (category == null)
            {
                return HttpNotFound();
            }

            // Get products in this category
            var productsInCategory = uow.Products
                .Where(p => p.CategoryId == id)
                .OrderBy(p => p.Name)
                .ToList();

            ViewBag.ProductsInCategory = productsInCategory;

            return View(category);
        }

        // GET: Categories/Create
        public ActionResult Create()
        {
            return View();
        }

        // POST: Categories/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "CategoryId,Name,Description,Active")] Category category)
        {
            if (ModelState.IsValid)
            {
                // Check if category name already exists
                if (uow.Categories.Any(c => c.Name == category.Name))
                {
                    ModelState.AddModelError("Name", "Category name already exists.");
                    return View(category);
                }

                uow.Categories.Add(category);
                uow.Commit();

                TempData["SuccessMessage"] = "Category successfully created.";
                return RedirectToAction("Index");
            }

            return View(category);
        }

        // GET: Categories/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Category category = uow.Categories.Find(id);
            if (category == null)
            {
                return HttpNotFound();
            }

            return View(category);
        }

        // POST: Categories/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "CategoryId,Name,Description,Active")] Category category)
        {
            if (ModelState.IsValid)
            {
                // Check if category name already exists (for another category)
                if (uow.Categories.Any(c => c.Name == category.Name && c.CategoryId != category.CategoryId))
                {
                    ModelState.AddModelError("Name", "Category name already exists.");
                    return View(category);
                }

                uow.Categories.AddOrUpdate(category);
                uow.Commit();

                TempData["SuccessMessage"] = "Category successfully updated.";
                return RedirectToAction("Index");
            }

            return View(category);
        }

        // GET: Categories/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Category category = uow.Categories.Find(id);
            if (category == null)
            {
                return HttpNotFound();
            }

            // Check if category has products
            bool hasProducts = uow.Products.Any(p => p.CategoryId == id);
            ViewBag.HasProducts = hasProducts;

            return View(category);
        }

        // POST: Categories/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            // Check if category has products
            bool hasProducts = uow.Products.Any(p => p.CategoryId == id);

            if (hasProducts)
            {
                // Instead of deleting, mark as inactive
                Category category = uow.Categories.Find(id);
                category.Active = false;
                uow.Commit();

                TempData["WarningMessage"] = "Category has products and can't be deleted. It has been marked as inactive instead.";
            }
            else
            {
                // If no products, delete the category
                Category category = uow.Categories.Find(id);
                uow.Categories.Remove(category);
                uow.Commit();

                TempData["SuccessMessage"] = "Category successfully deleted.";
            }

            return RedirectToAction("Index");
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