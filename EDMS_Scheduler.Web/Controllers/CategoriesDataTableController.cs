using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;

namespace EDMS_Scheduler.Web.Controllers
{
    public class CategoriesDataTableController : Controller
    {
        private IEDMSUnitOfWork uow;

        public CategoriesDataTableController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }

        // GET: CategoriesDataTable/GetData
        public JsonResult GetData(DataTablesParameters param)
        {
            try
            {
                // Query categories
                var categoriesQuery = uow.Categories.AsQueryable();

                // Total record count
                int totalCount = categoriesQuery.Count();

                // Apply search
                if (!string.IsNullOrEmpty(param.Search?.Value))
                {
                    string searchValue = param.Search.Value.ToLower();
                    categoriesQuery = categoriesQuery.Where(c =>
                        c.Name.ToLower().Contains(searchValue) ||
                        (c.Description != null && c.Description.ToLower().Contains(searchValue)));
                }

                // Count after filtering
                int filteredCount = categoriesQuery.Count();

                // Apply ordering
                if (param.Order != null && param.Order.Count > 0)
                {
                    var order = param.Order[0];
                    int columnIndex = order.Column;
                    bool ascending = order.Dir!=null &&  order.Dir.ToLower() == "asc";

                    switch (columnIndex)
                    {
                        case 0: // Name
                            categoriesQuery = ascending ? categoriesQuery.OrderBy(c => c.Name) : categoriesQuery.OrderByDescending(c => c.Name);
                            break;
                        case 1: // Description
                            categoriesQuery = ascending ? categoriesQuery.OrderBy(c => c.Description) : categoriesQuery.OrderByDescending(c => c.Description);
                            break;
                        case 2: // Status
                            categoriesQuery = ascending ? categoriesQuery.OrderBy(c => c.Active) : categoriesQuery.OrderByDescending(c => c.Active);
                            break;
                        case 3: // Product Count
                            // This is computed later, so default to ordering by name
                            categoriesQuery = ascending ? categoriesQuery.OrderBy(c => c.Name) : categoriesQuery.OrderByDescending(c => c.Name);
                            break;
                        default:
                            categoriesQuery = categoriesQuery.OrderBy(c => c.Name);
                            break;
                    }
                }
                else
                {
                    // Default order
                    categoriesQuery = categoriesQuery.OrderBy(c => c.Name);
                }

                // Apply pagination
                var categories = categoriesQuery
                    .Skip(param.Start)
                    .Take(param.Length)
                    .ToList();

                // Transform data for DataTables
                var data = categories.Select(c => new
                {
                    c.CategoryId,
                    c.Name,
                    c.Description,
                    c.Active,
                    StatusText = c.Active ? "Active" : "Inactive",
                    ProductCount = uow.Products.Count(p => p.CategoryId == c.CategoryId)
                });

                // Return JSON result expected by DataTables
                return Json(new
                {
                    draw = param.Draw,
                    recordsTotal = totalCount,
                    recordsFiltered = filteredCount,
                    data = data
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                // Log the error
                System.Diagnostics.Debug.WriteLine(ex.Message);

                // Return empty result to avoid client-side error
                return Json(new
                {
                    draw = param.Draw,
                    recordsTotal = 0,
                    recordsFiltered = 0,
                    data = new object[0],
                    error = "Error retrieving data"
                }, JsonRequestBehavior.AllowGet);
            }
        }
    }
}