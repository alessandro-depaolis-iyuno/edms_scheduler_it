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
    public class OrdersController : Controller
    {
        private IEDMSUnitOfWork uow;
        public OrdersController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }

        // GET: Orders
        public ActionResult Index()
        {
            var orders = uow.Orders
                .Include(o => o.Supplier)
                .OrderByDescending(o => o.OrderDate)
                .ToList();

            return View(orders);
        }

        // GET: Orders/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Order order = uow.Orders
                .Include(o => o.Supplier)
                .Include(o => o.OrderDetails.Select(od => od.Product))
                .FirstOrDefault(o => o.OrderId == id);

            if (order == null)
            {
                return HttpNotFound();
            }

            return View(order);
        }

        // GET: Orders/Create
        public ActionResult Create()
        {
            ViewBag.SupplierId = new SelectList(uow.Suppliers.Where(s => s.Active), "SupplierId", "CompanyName");

            var viewModel = new OrderCreateViewModel
            {
                OrderDate = DateTime.Now,
                OrderDetails = new List<OrderDetailViewModel>()
            };

            // Add empty order details for initial form
            for (int i = 0; i < 5; i++)
            {
                viewModel.OrderDetails.Add(new OrderDetailViewModel());
            }

            return View(viewModel);
        }

        // POST: Orders/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(OrderCreateViewModel viewModel)
        {
            if (ModelState.IsValid)
            {
                // Create new order
                var order = new Order
                {
                    OrderNumber = GenerateOrderNumber(),
                    OrderDate = viewModel.OrderDate,
                    EstimatedDeliveryDate = viewModel.EstimatedDeliveryDate,
                    SupplierId = viewModel.SupplierId,
                    OrderStatus = "Requested",
                    Notes = viewModel.Notes,
                    OrderDetails = new List<OrderDetail>()
                };

                // Calculate total amount
                decimal totalAmount = 0;

                // Add order details
                if (viewModel.OrderDetails != null && viewModel.OrderDetails.Count > 0)
                {
                    foreach (var detail in viewModel.OrderDetails.Where(d => d.ProductId > 0 && d.Quantity > 0))
                    {
                        var product = uow.Products.Find(detail.ProductId);
                        if (product != null)
                        {
                            var orderDetail = new OrderDetail
                            {
                                ProductId = detail.ProductId,
                                Quantity = detail.Quantity,
                                UnitPrice = detail.UnitPrice > 0 ? detail.UnitPrice : product.PurchasePrice,
                                Discount = detail.Discount,
                                Notes = detail.Notes
                            };

                            // Calculate line total
                            decimal lineTotal = orderDetail.Quantity * orderDetail.UnitPrice * (1 - orderDetail.Discount / 100);
                            totalAmount += lineTotal;

                            order.OrderDetails.Add(orderDetail);
                        }
                    }
                }

                order.TotalAmount = totalAmount;

                uow.Orders.Add(order);
                uow.Commit();

                TempData["SuccessMessage"] = "Order successfully created.";
                return RedirectToAction("Details", new { id = order.OrderId });
            }

            ViewBag.SupplierId = new SelectList(uow.Suppliers.Where(s => s.Active), "SupplierId", "CompanyName", viewModel.SupplierId);
            return View(viewModel);
        }

        // Helper method to generate order number
        private string GenerateOrderNumber()
        {
            string prefix = "ORD";
            string dateCode = DateTime.Now.ToString("yyyyMMdd");

            // Get the highest order number with today's date
            var latestOrder = uow.Orders
                .Where(o => o.OrderNumber.StartsWith(prefix + dateCode))
                .OrderByDescending(o => o.OrderNumber)
                .FirstOrDefault();

            int sequence = 1;
            if (latestOrder != null)
            {
                string sequencePart = latestOrder.OrderNumber.Substring((prefix + dateCode).Length);
                int.TryParse(sequencePart, out sequence);
                sequence++;
            }

            return $"{prefix}{dateCode}{sequence:D4}";
        }

        // GET: Orders/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Order order = uow.Orders
                .Include(o => o.OrderDetails.Select(od => od.Product))
                .FirstOrDefault(o => o.OrderId == id);

            if (order == null)
            {
                return HttpNotFound();
            }

            // Only allow editing for orders in "Requested" or "Confirmed" status
            if (order.OrderStatus != "Requested" && order.OrderStatus != "Confirmed")
            {
                TempData["ErrorMessage"] = "Only orders in 'Requested' or 'Confirmed' status can be edited.";
                return RedirectToAction("Details", new { id = order.OrderId });
            }

            // Create view model
            var viewModel = new OrderEditViewModel
            {
                OrderId = order.OrderId,
                OrderNumber = order.OrderNumber,
                OrderDate = order.OrderDate,
                EstimatedDeliveryDate = order.EstimatedDeliveryDate,
                ActualDeliveryDate = order.ActualDeliveryDate,
                SupplierId = order.SupplierId,
                OrderStatus = order.OrderStatus,
                Notes = order.Notes,
                OrderDetails = order.OrderDetails.Select(od => new OrderDetailViewModel
                {
                    OrderDetailId = od.OrderDetailId,
                    ProductId = od.ProductId,
                    ProductName = od.Product.Name,
                    Quantity = od.Quantity,
                    UnitPrice = od.UnitPrice,
                    Discount = od.Discount,
                    Notes = od.Notes
                }).ToList()
            };

            ViewBag.SupplierId = new SelectList(uow.Suppliers.Where(s => s.Active), "SupplierId", "CompanyName", order.SupplierId);
            ViewBag.OrderStatuses = new SelectList(new[] { "Requested", "Confirmed", "Shipped", "Delivered", "Cancelled" }, order.OrderStatus);
            ViewBag.WarehouseId = new SelectList(uow.Warehouses.Where(w => w.Active), "WarehouseId", "Name");

            return View(viewModel);
        }

        // POST: Orders/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(OrderEditViewModel viewModel)
        {
            if (ModelState.IsValid)
            {
                // Get existing order
                var order = uow.Orders
                    .Include(o => o.OrderDetails)
                    .FirstOrDefault(o => o.OrderId == viewModel.OrderId);

                if (order == null)
                {
                    return HttpNotFound();
                }

                // Update order details
                order.EstimatedDeliveryDate = viewModel.EstimatedDeliveryDate;
                order.ActualDeliveryDate = viewModel.ActualDeliveryDate;
                order.OrderStatus = viewModel.OrderStatus;
                order.Notes = viewModel.Notes;

                // Handle delivery completion
                bool wasDelivered = order.OrderStatus == "Delivered";
                bool nowDelivered = viewModel.OrderStatus == "Delivered";

                if (!wasDelivered && nowDelivered)
                {
                    // If order is being marked as delivered, set actual delivery date if not set
                    if (!order.ActualDeliveryDate.HasValue)
                    {
                        order.ActualDeliveryDate = DateTime.Now;
                    }

                    // Create warehouse movements for delivered items
                    if (viewModel.SelectedWarehouseId.HasValue)
                    {
                        int warehouseId = viewModel.SelectedWarehouseId.Value;

                        foreach (var detail in order.OrderDetails)
                        {
                            // Create incoming movement
                            var movement = new WarehouseMovement
                            {
                                ProductId = detail.ProductId,
                                WarehouseId = warehouseId,
                                MovementDate = order.ActualDeliveryDate.Value,
                                MovementType = "Incoming",
                                Quantity = detail.Quantity,
                                OrderId = order.OrderId,
                                Reason = "Order delivery: " + order.OrderNumber,
                                Operator = User.Identity.Name
                            };

                            uow.WarehouseMovements.Add(movement);

                            // Update product stock
                            var stockRecord = uow.ProductStocks
                                .FirstOrDefault(ps => ps.ProductId == detail.ProductId && ps.WarehouseId == warehouseId);

                            if (stockRecord == null)
                            {
                                // Create new stock record
                                stockRecord = new ProductStock
                                {
                                    ProductId = detail.ProductId,
                                    WarehouseId = warehouseId,
                                    Quantity = detail.Quantity,
                                    Location = "Receiving"
                                };

                                uow.ProductStocks.Add(stockRecord);
                            }
                            else
                            {
                                // Update existing stock
                                stockRecord.Quantity += detail.Quantity;
                            }
                        }
                    }
                    else
                    {
                        ModelState.AddModelError("SelectedWarehouseId", "Please select a warehouse for delivery.");

                        ViewBag.SupplierId = new SelectList(uow.Suppliers.Where(s => s.Active), "SupplierId", "CompanyName", order.SupplierId);
                        ViewBag.OrderStatuses = new SelectList(new[] { "Requested", "Confirmed", "Shipped", "Delivered", "Cancelled" }, viewModel.OrderStatus);
                        ViewBag.WarehouseId = new SelectList(uow.Warehouses.Where(w => w.Active), "WarehouseId", "Name");

                        return View(viewModel);
                    }
                }

                // Update the order details
                if (viewModel.OrderDetails != null)
                {
                    // Only allow updating order details for non-delivered orders
                    if (order.OrderStatus != "Delivered" && order.OrderStatus != "Cancelled")
                    {
                        // Update existing details or add new ones
                        foreach (var detailVM in viewModel.OrderDetails.Where(d => d.ProductId > 0 && d.Quantity > 0))
                        {
                            if (detailVM.OrderDetailId > 0)
                            {
                                // Update existing detail
                                var existingDetail = order.OrderDetails.FirstOrDefault(od => od.OrderDetailId == detailVM.OrderDetailId);
                                if (existingDetail != null)
                                {
                                    existingDetail.Quantity = detailVM.Quantity;
                                    existingDetail.UnitPrice = detailVM.UnitPrice;
                                    existingDetail.Discount = detailVM.Discount;
                                    existingDetail.Notes = detailVM.Notes;
                                }
                            }
                            else
                            {
                                // Add new detail
                                var newDetail = new OrderDetail
                                {
                                    ProductId = detailVM.ProductId,
                                    Quantity = detailVM.Quantity,
                                    UnitPrice = detailVM.UnitPrice,
                                    Discount = detailVM.Discount,
                                    Notes = detailVM.Notes
                                };

                                order.OrderDetails.Add(newDetail);
                            }
                        }

                        // Recalculate total
                        order.TotalAmount = order.OrderDetails.Sum(od => od.Quantity * od.UnitPrice * (1 - od.Discount / 100));
                    }
                }

                uow.Commit();

                TempData["SuccessMessage"] = "Order successfully updated.";
                return RedirectToAction("Details", new { id = order.OrderId });
            }

            ViewBag.SupplierId = new SelectList(uow.Suppliers.Where(s => s.Active), "SupplierId", "CompanyName", viewModel.SupplierId);
            ViewBag.OrderStatuses = new SelectList(new[] { "Requested", "Confirmed", "Shipped", "Delivered", "Cancelled" }, viewModel.OrderStatus);
            ViewBag.WarehouseId = new SelectList(uow.Warehouses.Where(w => w.Active), "WarehouseId", "Name");

            return View(viewModel);
        }

        // GET: Orders/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Order order = uow.Orders
                .Include(o => o.Supplier)
                .Include(o => o.OrderDetails.Select(od => od.Product))
                .FirstOrDefault(o => o.OrderId == id);

            if (order == null)
            {
                return HttpNotFound();
            }

            // Only allow deletion for orders in "Requested" status
            ViewBag.CanDelete = order.OrderStatus == "Requested";

            return View(order);
        }

        // POST: Orders/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Order order = uow.Orders.Find(id);

            if (order.OrderStatus != "Requested")
            {
                TempData["ErrorMessage"] = "Only orders in 'Requested' status can be deleted.";
                return RedirectToAction("Details", new { id = id });
            }

            // Delete order details first
            var details = uow.OrderDetails.Where(od => od.OrderId == id).ToList();
            foreach (var detail in details)
            {
                uow.OrderDetails.Remove(detail);
            }

            // Then delete the order
            uow.Orders.Remove(order);
            uow.Commit();

            TempData["SuccessMessage"] = "Order successfully deleted.";
            return RedirectToAction("Index");
        }

        // GET: Orders/AddProduct
        [HttpGet]
        public ActionResult AddProduct()
        {
            ViewBag.ProductId = new SelectList(uow.Products.Where(p => p.Active), "ProductId", "Name");
            return PartialView("_OrderDetailRow", new OrderDetailViewModel());
        }

        // POST: Orders/GetProductDetails
        [HttpPost]
        public ActionResult GetProductDetails(int productId)
        {
            var product = uow.Products.Find(productId);
            if (product == null)
            {
                return Json(new { success = false });
            }

            return Json(new
            {
                success = true,
                name = product.Name,
                price = product.PurchasePrice,
                unitOfMeasure = product.UnitOfMeasure
            });
        }

        // GET: Orders/Cancel/5
        public ActionResult Cancel(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Order order = uow.Orders.Find(id);
            if (order == null)
            {
                return HttpNotFound();
            }

            // Only allow cancellation for orders not in "Delivered" or "Cancelled" status
            if (order.OrderStatus == "Delivered" || order.OrderStatus == "Cancelled")
            {
                TempData["ErrorMessage"] = "This order cannot be cancelled.";
                return RedirectToAction("Details", new { id = id });
            }

            ViewBag.Order = order;
            return View();
        }

        // POST: Orders/CancelConfirmed
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CancelConfirmed(int id, string cancellationReason)
        {
            Order order = uow.Orders.Find(id);

            if (order == null)
            {
                return HttpNotFound();
            }

            if (order.OrderStatus == "Delivered" || order.OrderStatus == "Cancelled")
            {
                TempData["ErrorMessage"] = "This order cannot be cancelled.";
                return RedirectToAction("Details", new { id = id });
            }

            order.OrderStatus = "Cancelled";
            order.Notes = (order.Notes + "\nCancellation reason: " + cancellationReason).Trim();

            uow.Commit();

            TempData["SuccessMessage"] = "Order successfully cancelled.";
            return RedirectToAction("Details", new { id = id });
        }

        // GET: Orders/Receive/5
        public ActionResult Receive(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Order order = uow.Orders
                .Include(o => o.Supplier)
                .Include(o => o.OrderDetails.Select(od => od.Product))
                .FirstOrDefault(o => o.OrderId == id);

            if (order == null)
            {
                return HttpNotFound();
            }

            // Only allow receiving for orders in "Shipped" status
            if (order.OrderStatus != "Shipped")
            {
                TempData["ErrorMessage"] = "Only orders in 'Shipped' status can be received.";
                return RedirectToAction("Details", new { id = id });
            }

            ViewBag.WarehouseId = new SelectList(uow.Warehouses.Where(w => w.Active), "WarehouseId", "Name");

            var viewModel = new OrderReceiveViewModel
            {
                OrderId = order.OrderId,
                OrderNumber = order.OrderNumber,
                SupplierName = order.Supplier.CompanyName,
                ReceiveDate = DateTime.Now,
                OrderDetails = order.OrderDetails.Select(od => new OrderReceiveDetailViewModel
                {
                    OrderDetailId = od.OrderDetailId,
                    ProductId = od.ProductId,
                    ProductName = od.Product.Name,
                    OrderedQuantity = od.Quantity,
                    ReceivedQuantity = od.Quantity // Default to ordered quantity
                }).ToList()
            };

            return View(viewModel);
        }

        // POST: Orders/Receive
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Receive(OrderReceiveViewModel viewModel)
        {
            if (ModelState.IsValid)
            {
                // Get order
                var order = uow.Orders.Find(viewModel.OrderId);
                if (order == null)
                {
                    return HttpNotFound();
                }

                // Only allow receiving for orders in "Shipped" status
                if (order.OrderStatus != "Shipped")
                {
                    TempData["ErrorMessage"] = "Only orders in 'Shipped' status can be received.";
                    return RedirectToAction("Details", new { id = viewModel.OrderId });
                }

                // Update order status
                order.OrderStatus = "Delivered";
                order.ActualDeliveryDate = viewModel.ReceiveDate;

                // Process received items
                foreach (var detail in viewModel.OrderDetails)
                {
                    if (detail.ReceivedQuantity > 0)
                    {
                        // Create warehouse movement
                        var movement = new WarehouseMovement
                        {
                            ProductId = detail.ProductId,
                            WarehouseId = viewModel.WarehouseId,
                            MovementDate = viewModel.ReceiveDate,
                            MovementType = "Incoming",
                            Quantity = detail.ReceivedQuantity,
                            OrderId = order.OrderId,
                            Reason = "Order received: " + order.OrderNumber,
                            Operator = User.Identity.Name
                        };

                        uow.WarehouseMovements.Add(movement);

                        // Update product stock
                        var stockRecord = uow.ProductStocks
                            .FirstOrDefault(ps => ps.ProductId == detail.ProductId && ps.WarehouseId == viewModel.WarehouseId);

                        if (stockRecord == null)
                        {
                            // Create new stock record
                            stockRecord = new ProductStock
                            {
                                ProductId = detail.ProductId,
                                WarehouseId = viewModel.WarehouseId,
                                Quantity = detail.ReceivedQuantity,
                                Location = viewModel.LocationNotes
                            };

                            uow.ProductStocks.Add(stockRecord);
                        }
                        else
                        {
                            // Update existing stock
                            stockRecord.Quantity += detail.ReceivedQuantity;
                        }
                    }
                }

                // Add notes if any
                if (!string.IsNullOrEmpty(viewModel.Notes))
                {
                    order.Notes = (order.Notes + "\nReceiving notes: " + viewModel.Notes).Trim();
                }

                uow.Commit();

                TempData["SuccessMessage"] = "Order successfully received.";
                return RedirectToAction("Details", new { id = viewModel.OrderId });
            }

            ViewBag.WarehouseId = new SelectList(uow.Warehouses.Where(w => w.Active), "WarehouseId", "Name", viewModel.WarehouseId);
            return View(viewModel);
        }

        // GET: Orders/Print/5
        public ActionResult Print(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Order order = uow.Orders
                .Include(o => o.Supplier)
                .Include(o => o.OrderDetails.Select(od => od.Product))
                .FirstOrDefault(o => o.OrderId == id);

            if (order == null)
            {
                return HttpNotFound();
            }

            return View(order);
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