using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;
using Web.Infrastructure;

using EDMS_Scheduler.Web.Controllers;
using EDMS_Scheduler.Web.Models;

namespace EDMS_Scheduler.Web.Controllers
{
    public class LaboratoryController : Controller
    {
        private IEDMSUnitOfWork uow;
        public LaboratoryController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }
        public ActionResult LabList()
        {
            List<LabViewModel> labs = new List<LabViewModel>();
            GridLabViewModel g = new GridLabViewModel();
            var laboratories = uow.Laboratori;//.Where(p=>p.IsActive);
            var query = from p in laboratories.OrderBy(p => p.Position)
                        select
                            new LabViewModel
                            {
                                Id = p.idLaboratorio,
                                Descrizione = p.Descrizione,
                                Active = p.isActive,
                                Position = p.Position
                            };
            IEnumerable<LabViewModel> lista = query.ToList();
            g.labList = lista;
            return View(g);
        }

        public ActionResult Create()
        {

            return View();
        }
        [HttpPost]
        public ActionResult Create(Laboratorio l)
        {
            Message m = new Message()
            {
                color = "Green",
                message = "Laboratory CREATED successfully."
            };
            if (ModelState.IsValid)
            {
                Laboratorio lab = new Laboratorio()
                {
                    Descrizione = l.Descrizione,
                    isActive = l.isActive,
                    Position = l.Position
                };
                uow.Laboratori.Add(lab);
                try
                {
                    uow.Commit();

                }
                catch (Exception ex)
                {
                    m.color = "Red";
                    m.message = "Laboratory UNSAVED, error while saving!";
                }
            }
            return Json(m);
        }


        public ActionResult Edit(int idLaboratorio)
        {
            Laboratorio lab = uow.Laboratori.Where(p => p.idLaboratorio == idLaboratorio).SingleOrDefault();

            //SelectList listalabs = new SelectList(labs, "Idlab", "Descrizione", prj.idLaboratorio);
            //ViewBag.Laboratori = listalabs;

            //var stati = from stato in uow.Stati
            //            select new { IdStato = stato.idStato, Descrizione = stato.Descrizione };
            //SelectList Stati = new SelectList(stati, "IdStato", "Descrizione");
            //ViewBag.Stati = Stati;


            return PartialView(lab);
        }
        [HttpPost]
        public ActionResult Edit(Laboratorio p)
        {
            Message m = new Message()
            {
                color = "Green",
                message = "Laboratory CREATED successfully."
            };
            Laboratorio lab = uow.Laboratori.Where(pr => pr.idLaboratorio == p.idLaboratorio).SingleOrDefault();
            if (ModelState.IsValid)
            {
                try
                {
                    lab.idLaboratorio = p.idLaboratorio;
                    lab.Descrizione = p.Descrizione;
                    lab.isActive = p.isActive;
                    uow.Commit();
                }
                catch (Exception ex)
                {
                    m.color = "Red";
                    m.message = "Laboratory UNSAVED, error while saving!";
                }
            }

            return Json(m);
        }

        [HttpPost]
        public ActionResult Delete(int idLaboratorio)
        {
            string msg;
            try
            {

                Laboratorio lab = uow.Laboratori.Where(pr => pr.idLaboratorio == idLaboratorio).SingleOrDefault();
                lab.isActive = false;
                // uow.Progetti.Remove(uow.Progetti.Where(p => p.idLaboratorio == idLaboratorio).SingleOrDefault());
                uow.Commit();
                msg = "Laboratory and his events successfully deleted";
            }
            catch (Exception ex)
            {
                msg = "An error occurring while deleting Laboratory.";
            }
            return Json(msg);
        }
        [HttpPost]
        public ActionResult UnDelete(int idLaboratorio)
        {
            string msg;
            try
            {

                Laboratorio lab = uow.Laboratori.Where(pr => pr.idLaboratorio == idLaboratorio).SingleOrDefault();
                lab.isActive = true;
                // uow.Progetti.Remove(uow.Progetti.Where(p => p.idLaboratorio == idLaboratorio).SingleOrDefault());
                uow.Commit();
                msg = "Laboratory and his events successfully UNDELETED";
            }
            catch (Exception ex)
            {
                msg = "An error occurring while undeleting Laboratory.";
            }
            return Json(msg);
        }

        [HttpPost]
        public ActionResult Up(int idLaboratorio)
        {
            string msg = string.Empty;
            try
            {
                Laboratorio lab = uow.Laboratori.Where(l=>l.idLaboratorio==idLaboratorio).SingleOrDefault();


                List<Laboratorio> llab = uow.Laboratori.ToList();
                foreach (Laboratorio l in llab)
                {
                    l.Position--;
                    uow.Commit();
                }
                foreach (Laboratorio l in llab)
                {
                    if (l.idLaboratorio != idLaboratorio)
                        if (l.Position != (lab.Position - 1))
                            l.Position++;
                        else
                            l.Position=l.Position + 2;
                    uow.Commit();
                }


                 msg = "Laboratory position changed";
            }
            catch (Exception ex)
            {
                msg = "An error occurring while positioning Laboratory.";
            }
         
            return Json(msg);
        }
        [HttpPost]
        public ActionResult Down(int idLaboratorio)
        {
            string msg = string.Empty;
            try
            {
                int min = uow.Laboratori.Max(l => l.Position);

                Laboratorio lab = uow.Laboratori.Where(l => l.idLaboratorio == idLaboratorio).SingleOrDefault();
                if (lab.Position + 1 > min)
                {
                    msg = "Reached max value;";
                    return Json(msg);
                }

                List<Laboratorio> llab = uow.Laboratori.ToList();
                foreach (Laboratorio l in llab)
                {
                    l.Position++;
                    uow.Commit();
                }
                foreach (Laboratorio l in llab)
                {
                    if (l.idLaboratorio != idLaboratorio)
                        if (l.Position != (lab.Position + 1))
                            l.Position--;
                        else
                            l.Position = l.Position - 2;
                    uow.Commit();
                }


                msg = "Laboratory position changed";
            }
            catch (Exception ex)
            {
                msg = "An error occurring while positioning Laboratory.";
            }

            return Json(msg);
        }
        [AllowAnonymous]
        public JsonResult RestLablist(int idoffice)
        {
            List<LabViewModel> labs = new List<LabViewModel>();
            GridLabViewModel g = new GridLabViewModel();
            var laboratories = uow.Laboratori.Where(l=> l.isActive && l.IdOffice==idoffice && l.IsInternal && l.IdService==(int)ServiceEnum.ADR);//.Where(p=>p.IsActive);
            List<Laboratorio> l1 = uow.Laboratori.Where(l => l.isActive && l.IdOffice == idoffice).ToList();
            List<Laboratorio> l2 = l1.Where(l => l.IsInternal).ToList();
            List<Laboratorio> l3 = l2.Where(l => l.IdService == (int)ServiceEnum.ADR).ToList();


            var query = from p in laboratories.OrderBy(p => p.Position)
                        select
                            new LabViewModel
                            {
                                Id = p.idLaboratorio,
                                Descrizione = p.Descrizione,
                                Active = p.isActive,
                                Position = p.Position
                            };
         //   IEnumerable<LabViewModel> lista = query.Where( && l.Descrizione.ToUpper().Contains("ADR") && l.I).ToList();
            List<Asset> retval = query.Select(l => new Asset {Id = l.Id, Description = l.Descrizione}).ToList();
            return Json(retval, JsonRequestBehavior.AllowGet);
        }
    }
}

namespace EDMS_Scheduler.Web.Controllers
{
    public class Asset
    {
        public int Id { get; set; }
        public string Description { get; set; }
    }
}
