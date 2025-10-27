using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;

namespace EDMS_Scheduler.Web.Controllers
{
    public class SuppliersDataTableController : Controller
    {
        private IEDMSUnitOfWork uow;

        public SuppliersDataTableController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }

        // GET: SuppliersDataTable/GetData
        public JsonResult GetData(DataTablesParameters param)
        {
            try
            {
                // Query suppliers
                var suppliersQuery = uow.Suppliers.AsQueryable();

                // Total record count
                int totalCount = suppliersQuery.Count();

                // Apply search
                if (!string.IsNullOrEmpty(param.Search?.Value))
                {
                    string searchValue = param.Search.Value.ToLower();
                    suppliersQuery = suppliersQuery.Where(s =>
                        s.CompanyName.ToLower().Contains(searchValue) ||
                        (s.ContactName != null && s.ContactName.ToLower().Contains(searchValue)) ||
                        (s.City != null && s.City.ToLower().Contains(searchValue)) ||
                        (s.Country != null && s.Country.ToLower().Contains(searchValue)));
                }

                // Count after filtering
                int filteredCount = suppliersQuery.Count();

                // Apply ordering
                if (param.Order != null && param.Order.Count > 0)
                {
                    var order = param.Order[0];
                    int columnIndex = order.Column;
                    bool ascending = order!=null && order.Dir!=null &&  order.Dir.ToLower() == "asc";

                    switch (columnIndex)
                    {
                        case 0: // Company Name
                            suppliersQuery = ascending ? suppliersQuery.OrderBy(s => s.CompanyName) : suppliersQuery.OrderByDescending(s => s.CompanyName);
                            break;
                        case 1: // Contact Name
                            suppliersQuery = ascending ? suppliersQuery.OrderBy(s => s.ContactName) : suppliersQuery.OrderByDescending(s => s.ContactName);
                            break;
                        case 2: // City
                            suppliersQuery = ascending ? suppliersQuery.OrderBy(s => s.City) : suppliersQuery.OrderByDescending(s => s.City);
                            break;
                        case 3: // Country
                            suppliersQuery = ascending ? suppliersQuery.OrderBy(s => s.Country) : suppliersQuery.OrderByDescending(s => s.Country);
                            break;
                        case 4: // Phone
                            suppliersQuery = ascending ? suppliersQuery.OrderBy(s => s.Phone) : suppliersQuery.OrderByDescending(s => s.Phone);
                            break;
                        case 5: // Status
                            suppliersQuery = ascending ? suppliersQuery.OrderBy(s => s.Active) : suppliersQuery.OrderByDescending(s => s.Active);
                            break;
                        case 6: // Product Count
                            // This is computed later, so default to ordering by company name
                            suppliersQuery = ascending ? suppliersQuery.OrderBy(s => s.CompanyName) : suppliersQuery.OrderByDescending(s => s.CompanyName);
                            break;
                        default:
                            suppliersQuery = suppliersQuery.OrderBy(s => s.CompanyName);
                            break;
                    }
                }
                else
                {
                    // Default order
                    suppliersQuery = suppliersQuery.OrderBy(s => s.CompanyName);
                }

                // Apply pagination
                var suppliers = suppliersQuery
                    .Skip(param.Start)
                    .Take(param.Length)
                    .ToList();

                // Transform data for DataTables
                var data = suppliers.Select(s => new
                {
                    s.SupplierId,
                    s.CompanyName,
                    s.ContactName,
                    ContactTitle = s.ContactTitle ?? "",
                    s.City,
                    s.Country,
                    s.Phone,
                    s.Email,
                    s.Active,
                    StatusText = s.Active ? "Active" : "Inactive",
                    ProductCount = uow.Products.Count(p => p.SupplierId == s.SupplierId)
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