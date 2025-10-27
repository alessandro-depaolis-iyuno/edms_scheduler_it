using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;
using EDMS_Scheduler.Model;
using EDMS_Scheduler.Infrastructure;

namespace EDMS_Scheduler.Web.Controllers
{
    public class ProductsDataTableController : Controller
    {
        private IEDMSUnitOfWork uow;

        public ProductsDataTableController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }

        // GET: ProductsDataTable/GetData
        [HttpPost]
        public JsonResult GetData(DataTablesParameters param)
        {
            try
            {
                // Query products with includes
                var productsQuery = uow.Products
                    .Include(p => p.Supplier)
                    .Include(p => p.Category)
                    .AsQueryable();

                // Total record count
                int totalCount = productsQuery.Count();

                // Apply search
                if (!string.IsNullOrEmpty(param.Search?.Value))
                {
                    string searchValue = param.Search.Value.ToLower();
                    productsQuery = productsQuery.Where(p =>
                        p.Code.ToLower().Contains(searchValue) ||
                        p.Name.ToLower().Contains(searchValue) ||
                        (p.Category != null && p.Category.Name.ToLower().Contains(searchValue)) ||
                        (p.Supplier != null && p.Supplier.CompanyName.ToLower().Contains(searchValue)));
                }

                // Count after filtering
                int filteredCount = productsQuery.Count();

                // Apply ordering
                if (param.Order != null && param.Order.Count > 0)
                {
                    var order = param.Order[0];
                    int columnIndex = order.Column;
                    bool ascending = order.Dir.ToLower() == "asc";

                    switch (columnIndex)
                    {
                        case 0: // Code
                            productsQuery = ascending ? productsQuery.OrderBy(p => p.Code) : productsQuery.OrderByDescending(p => p.Code);
                            break;
                        case 1: // Name
                            productsQuery = ascending ? productsQuery.OrderBy(p => p.Name) : productsQuery.OrderByDescending(p => p.Name);
                            break;
                        case 2: // Category
                            productsQuery = ascending ? productsQuery.OrderBy(p => p.Category.Name) : productsQuery.OrderByDescending(p => p.Category.Name);
                            break;
                        case 3: // Supplier
                            productsQuery = ascending ? productsQuery.OrderBy(p => p.Supplier.CompanyName) : productsQuery.OrderByDescending(p => p.Supplier.CompanyName);
                            break;
                        case 4: // Purchase Price
                            productsQuery = ascending ? productsQuery.OrderBy(p => p.PurchasePrice) : productsQuery.OrderByDescending(p => p.PurchasePrice);
                            break;
                        case 5: // Selling Price
                            productsQuery = ascending ? productsQuery.OrderBy(p => p.SellingPrice) : productsQuery.OrderByDescending(p => p.SellingPrice);
                            break;
                        case 6: // Unit
                            productsQuery = ascending ? productsQuery.OrderBy(p => p.UnitOfMeasure) : productsQuery.OrderByDescending(p => p.UnitOfMeasure);
                            break;
                        case 7: // Status
                            productsQuery = ascending ? productsQuery.OrderBy(p => p.Active) : productsQuery.OrderByDescending(p => p.Active);
                            break;
                        default:
                            productsQuery = productsQuery.OrderBy(p => p.Name);
                            break;
                    }
                }
                else
                {
                    // Default order
                    productsQuery = productsQuery.OrderBy(p => p.Name);
                }

                // Apply pagination
                var products = productsQuery
                    .Skip(param.Start)
                    .Take(param.Length)
                    .ToList();

                // Transform data for DataTables
                var data = products.Select(p => new
                {
                    p.ProductId,
                    p.Code,
                    p.Name,
                    Category = p.Category?.Name,
                    Supplier = p.Supplier?.CompanyName,
                    PurchasePrice = p.PurchasePrice,
                    PurchasePriceFormatted = string.Format("{0:C}", p.PurchasePrice),
                    SellingPrice = p.SellingPrice,
                    SellingPriceFormatted = string.Format("{0:C}", p.SellingPrice),
                    p.UnitOfMeasure,
                    p.Active,
                    StatusText = p.Active ? "Active" : "Inactive"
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

    // Class to handle DataTables parameters
    public class DataTablesParameters
    {
        public int Draw { get; set; }
        public int Start { get; set; }
        public int Length { get; set; }
        public DataTablesSearch Search { get; set; }
        public List<DataTablesOrder> Order { get; set; }
        public List<DataTablesColumn> Columns { get; set; }
    }

    public class DataTablesSearch
    {
        public string Value { get; set; }
        public bool Regex { get; set; }
    }

    public class DataTablesOrder
    {
        public int Column { get; set; }
        public string Dir { get; set; }
    }

    public class DataTablesColumn
    {
        public string Data { get; set; }
        public string Name { get; set; }
        public bool Searchable { get; set; }
        public bool Orderable { get; set; }
        public DataTablesSearch Search { get; set; }
    }
}