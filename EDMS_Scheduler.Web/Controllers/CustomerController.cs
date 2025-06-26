using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;
using EDMS_Scheduler.Web.Models;


namespace EDMS_Scheduler.Web.Controllers
{
    public class CustomerController : Controller
    {
        private IEDMSUnitOfWork uow;
        public CustomerController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }

        public ActionResult CustList()
        {
            List<CustomerViewModel> labs = new List<CustomerViewModel>();
            GridCustomerViewModel g = new GridCustomerViewModel();
            var customers = uow.Clienti;//.Where(p=>p.IsActive);
            var query = from p in customers.OrderBy(p => p.DescrizioneCliente)
                        select
                            new CustomerViewModel
                            {
                                Id = p.idClient,
                                Descrizione = p.DescrizioneCliente
                                
                            };
            IEnumerable<CustomerViewModel> lista = query.ToList();
            g.custList = lista;
            return View(g);
        }
        
        
        //
        // GET: /Customer/

        public ActionResult Index()
        {
            return View();
        }

        //
        // GET: /Customer/Details/5

        public ActionResult Details(int id)
        {
            return View();
        }

        //
        // GET: /Customer/Create

        public ActionResult Create()
        {
            return View();
        }

        //
        // POST: /Customer/Create

        [HttpPost]
        public ActionResult Create(Client c)
        {
            Message m = new Message()
            {
                color = "Green",
                message = "Customer CREATED successfully."
            };
            if (ModelState.IsValid)
            {
                Client cust = new Client()
                {
                    DescrizioneCliente = c.DescrizioneCliente,
                    
                };
                uow.Clienti.Add(cust);
                try
                {
                    uow.Commit();

                }
                catch (Exception ex)
                {
                    m.color = "Red";
                    m.message = "Customer UNSAVED, error while saving!";
                }
            }
            return Json(m);
        }

        //
        // GET: /Customer/Edit/5

        public ActionResult Edit(int idCliente)
        {
            var query = uow.Clienti.Where(c => c.idClient == idCliente).SingleOrDefault();
            CustomerViewModel cvm = new CustomerViewModel()
            {
                Id = query.idClient,
                Descrizione = query.DescrizioneCliente,
                Active = true
            };
            return View(cvm);
        }

        //
        // POST: /Customer/Edit/5

        [HttpPost]
        public ActionResult Edit(int id, CustomerViewModel collection)
        {
            Message m = new Message()
            {
                color = "Green",
                message = "Customer CREATED successfully."
            };
           
            if (ModelState.IsValid)
            {
                Client cust = uow.Clienti.Where(c=>c.idClient==id).SingleOrDefault();

                cust.DescrizioneCliente = collection.Descrizione;

                try
                {
                    uow.Commit();

                }
                catch (Exception ex)
                {
                    m.color = "Red";
                    m.message = "Customer UNSAVED, error while saving!";
                }
            }
            return Json(m);
        }

        //
        // GET: /Customer/Delete/5

        public ActionResult Delete(int id)
        {
            return View();
        }

        //
        // POST: /Customer/Delete/5

        [HttpPost]
        public ActionResult Delete(int id, FormCollection collection)
        {
            try
            {
                // TODO: Add delete logic here

                return RedirectToAction("Index");
            }
            catch
            {
                return View();
            }
        }
    }
}
