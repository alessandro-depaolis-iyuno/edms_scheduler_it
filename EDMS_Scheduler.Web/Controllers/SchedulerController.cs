using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Migrations;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Remoting.Messaging;
using System.Web;
using System.Web.Mvc;
using System.Web.Script.Serialization;
using System.Web.UI.WebControls;

using DayPilot.Web.Mvc;
using DayPilot.Web.Mvc.Enums;
using DayPilot.Web.Mvc.Events.Common;
using DayPilot.Web.Mvc.Events.Scheduler;
using DayPilot.Web.Ui.Enums;
using DayPilot.Web.Ui.Events.Scheduler;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;
using EDMS_Scheduler.Web.ResourcesForDayRome;

using OfficeOpenXml.FormulaParsing.Excel.Functions.Logical;
using EDMS_Scheduler.Web.GetResourcesFromEDMS;
using EDMS_Scheduler.Web.Controllers;
using EDMS_Scheduler.Web.Models;

using CallBackUpdateType = DayPilot.Web.Mvc.Enums.CallBackUpdateType;
using Year = DayPilot.Web.Mvc.Utils.Year;
using DayPilot.Web.Ui.Events;
using Web.Infrastructure;
using DayPilotScheduler = DayPilot.Web.Mvc.DayPilotScheduler;
using TimeScale = DayPilot.Web.Ui.Enums.Scheduler.TimeScale;
using EDMS_Scheduler.Web.Infrastructure;
using System.Reflection;

namespace EDMS_Scheduler.Web.Controllers
{


    public class SchedulerController : Controller
    {
        public static DateTime s_date;
        public static DateTime e_date;
        public static int days;
        private static bool viewdeleted = false;
        private IEDMSUnitOfWork uow;
        private static ResourceCollection resultres;
        public SchedulerController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }


        public ActionResult Index(string Days)
        {

            Days = Request.QueryString.Count == 0 ? "1" : Request.QueryString["Days"];
            viewdeleted = false;
            var services = uow.Service.ToList();
            ViewBag.Services = services;
            //SelectList services = new SelectList(uow.Service.ToList().Select(x => new SelectListItem()
            //{
            //    Text = x.Description,
            //    Value = x.IdService.ToString()
            //}));
            SelectList Servlist = new SelectList(uow.Service.ToList(), "IdService", "Description");
            ViewBag.ServicesList = Servlist;
            User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
            Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();
            resultres = new ResourceCollection();
            ViewBag.Labmenu = uow.Laboratori.Where(l => l.IdParent != null && l.isActive).ToList();
            if (Session["ViewType"] != null)
            {


                switch (Session["ViewType"].ToString())
                {
                    case "1":
                        List<Laboratorio> laboratori = office == null ? uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList() : uow.Laboratori.Where(l => l.isActive && l.IdOffice == user.IdOffice).OrderBy(l => l.Position).ToList();
                        foreach (Laboratorio l in laboratori)
                        {
                            resultres.Add(new Resource { Name = l.Descrizione, Id = l.idLaboratorio.ToString() });
                        }
                        ViewBag.ListaLabs = laboratori;
                        break;
                    case "2":
                        DateTime dtstart1 = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);
                        DateTime dtend1 = dtstart1.AddDays(1);
                        List<Risorsa> resources = uow.Risorse.OrderBy(x => x.Cognome).ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();
                        var tlines =
                            uow.TimeLines.Where(t => t.StartDate >= dtstart1 && t.StartDate < dtend1 && !t.Deleted)
                                //.Select(t => t.idRisorsa)
                                .ToList();
                        var idres = tlines.Select(x => x.idRisorsa).ToList();
                        resources = resources.Where(x => idres.Contains(x.idRisorsa)).ToList();
                        foreach (Risorsa l in resources)
                        {
                            resultres.Add(new Resource { Name = string.Format("{0} {1}", l.Cognome, l.Nome), Id = l.idRisorsa.ToString() });
                        }

                        break;
                    case "3":
                        //int? idproject = System.Web.HttpContext.Current.Session["Idproject"] != null
                        //      ? Convert.ToInt32(System.Web.HttpContext.Current.Session["Idproject"])
                        //      : (int?)null;
                        DateTime dtstart = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);
                        DateTime dtend = dtstart.AddDays(1);
                        var test = uow.Progetti.Where(p => p.TimeLines.Any(t => t.StartDate >= dtstart && t.StartDate < dtend && !t.Deleted)).OrderBy(x => x.Titolo);//.ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();
                        List<Progetto> projects = uow.Progetti.Where(p => p.TimeLines.Any(t => t.StartDate >= dtstart && t.StartDate < dtend && !t.Deleted)).OrderBy(x => x.Titolo).ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();

                        foreach (Progetto l in projects)
                        {
                            resultres.Add(new Resource { Name = l.Titolo, Id = l.idProgetto.ToString() });
                        }

                        break;

                }
            }
            else
            {
                //   List<Laboratorio> laboratori = uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList();
                List<Laboratorio> laboratori = office == null ? uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList() : uow.Laboratori.Where(l => l.isActive && l.IdOffice == user.IdOffice).OrderBy(l => l.Position).ToList();
                foreach (Laboratorio l in laboratori)
                {
                    resultres.Add(new Resource { Name = l.Descrizione, Id = l.idLaboratorio.ToString() });
                }
                ViewBag.ListaLabs = laboratori;

            }
            List<Laboratorio> laboratori1 = office == null ? uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList() : uow.Laboratori.Where(l => l.isActive && l.IdOffice == user.IdOffice).OrderBy(l => l.Position).ToList();

            ViewBag.ListaLabs = laboratori1;//laboratori1.Select(l => new { Descrizione = l.Descrizione, Id = l.idLaboratorio.ToString() });
            days = Request.QueryString["Days"] != null && !string.IsNullOrEmpty(Request.QueryString["Days"]) ? Convert.ToInt32(Request.QueryString["Days"]) : 1;

            //List<Laboratorio> laboratori = uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList();
            //ViewBag.ListaLabs = resultres;
            //   ResourceCollection listares = new ResourceCollection();
            //foreach (Laboratorio l in laboratori)
            //{
            //    listares.Add(new Resource { Name = l.Descrizione, Id = l.idLaboratorio.ToString() });
            //}
            ViewBag.Litarisorse = resultres;
            ViewBag.ListaStati = uow.Stati.Where(x => x.idStato < 7).ToList();
            Dictionary<int, string> ZoomTo = new Dictionary<int, string>();

            ZoomTo.Add(1, "1 day");
            ZoomTo.Add(2, "2 days");
            ZoomTo.Add(3, "3 days");
            ZoomTo.Add(4, "4 days");
            ZoomTo.Add(5, "5 days");
            ZoomTo.Add(7, "1 week");
            ZoomTo.Add(14, "2 weeks");
            ZoomTo.Add(21, "3 weeks");
            ZoomTo.Add(28, "4 weeks");
            var zooms = ZoomTo.ToList().Select(x => new { IdZoom = x.Key, Descrizione = x.Value });

            SelectList Zooms = new SelectList(zooms, "IdZoom", "Descrizione", days);
            //var selected = Zooms.Where(x => x.Value == days.ToString()).First();
            //selected.Selected = true;
            ViewBag.ZoomTo = Zooms;
            ViewBag.Days = days;
            ViewBag.CellDuration = days == 1 ? 30 : days < 5 ? 60 : days < 8 ? 90 : 180;
            ViewBag.CellWidth = 0;

            switch (days)
            {
                case 1:
                    ViewBag.CellWidth = 55;
                    break;
                case 2:
                    ViewBag.CellWidth = 50;
                    break;
                case 3:
                    ViewBag.CellWidth = 35;
                    break;
                case 4:
                    ViewBag.CellWidth = 35;
                    break;
                case 5:
                    ViewBag.CellWidth = 35;
                    break;
                case 7:
                    ViewBag.CellWidth = 35;
                    break;
                case 14:
                    ViewBag.CellWidth = 30;
                    break;
                case 21:
                    ViewBag.CellWidth = 20;
                    break;
                default:
                    ViewBag.CellWidth = 20;
                    break;
            }

            return View();
            //User user = uow.Utenti.Where(u => u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
            //Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();
            //resultres = new ResourceCollection();
            //ViewBag.Services = uow.Service.ToList();
            ////Session["Idproject"] = Idproject;

            //if (Session["ViewType"] != null)
            //{


            //    switch (Session["ViewType"].ToString())
            //    {
            //        case "1":
            //            List<Laboratorio> laboratori = office == null ? uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList() : uow.Laboratori.Where(l => l.isActive && l.IdOffice == user.IdOffice).OrderBy(l => l.Position).ToList();
            //            foreach (Laboratorio l in laboratori)
            //            {
            //                resultres.Add(new Resource { Name = l.Descrizione, Id = l.idLaboratorio.ToString() });
            //            }
            //            ViewBag.ListaLabs = laboratori;
            //            break;
            //        case "2":
            //            DateTime dtstart1 = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);
            //            DateTime dtend1 = dtstart1.AddDays(1);
            //            List<Risorsa> resources = uow.Risorse.OrderBy(x => x.Cognome).ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();
            //            var tlines =
            //                uow.TimeLines.Where(t => t.StartDate >= dtstart1 && t.StartDate < dtend1 && !t.Deleted)
            //                //.Select(t => t.idRisorsa)
            //                    .ToList();
            //            var idres = tlines.Select(x => x.idRisorsa).ToList();
            //            resources = resources.Where(x => idres.Contains(x.idRisorsa)).ToList();
            //            foreach (Risorsa l in resources)
            //            {
            //                resultres.Add(new Resource { Name = string.Format("{0} {1}", l.Cognome, l.Nome), Id = l.idRisorsa.ToString() });
            //            }

            //            break;
            //        case "3":
            //            DateTime dtstart = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);
            //            DateTime dtend = dtstart.AddDays(1);
            //      //      var test = uow.Progetti.Where(p => p.TimeLines.Any(t => t.StartDate >= dtstart && t.StartDate < dtend && !t.Deleted)).OrderBy(x => x.Titolo);//.ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();
            //           // List<Progetto> projects = uow.Progetti.Where(p => p.TimeLines.Any(t => t.StartDate >= dtstart && t.StartDate < dtend && !t.Deleted)).OrderBy(x => x.Titolo).ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();
            //             List<Progetto> projects = uow.Progetti.Where(p => p.TimeLines.Any(t => t.StartDate >= dtstart && t.StartDate < dtend && !t.Deleted)).OrderBy(x => x.Titolo).ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();
            //            foreach (Progetto l in projects)
            //            {
            //                resultres.Add(new Resource { Name = l.Titolo, Id = l.idProgetto.ToString() });
            //            }

            //            break;

            //    }
            //}
            //else
            //{
            //    //   List<Laboratorio> laboratori = uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList();
            //    List<Laboratorio> laboratori = office == null ? uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList() : uow.Laboratori.Where(l => l.isActive && l.IdOffice == user.IdOffice).OrderBy(l => l.Position).ToList();
            //    foreach (Laboratorio l in laboratori)
            //    {
            //        resultres.Add(new Resource { Name = l.Descrizione, Id = l.idLaboratorio.ToString() });
            //    }
            //    ViewBag.ListaLabs = laboratori;

            //}
            //List<Laboratorio> laboratori1 = office == null ? uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList() : uow.Laboratori.Where(l => l.isActive && l.IdOffice == user.IdOffice).OrderBy(l => l.Position).ToList();

            ////ViewBag.ListaLabs = laboratori1.Select(l => new  { Name = l.Descrizione, Id = l.idLaboratorio.ToString() });
            //ViewBag.ListaLabs = laboratori1;
            //days = string.IsNullOrEmpty(Days) ? 1 : Convert.ToInt32(Days);
            ////   List<Laboratorio> laboratori = uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList();

            ////ResourceCollection listares = new ResourceCollection();
            ////foreach (Laboratorio l in laboratori)
            ////{
            ////    listares.Add(new Resource { Name = l.Descrizione, Id = l.idLaboratorio.ToString() });
            ////}
            //ViewBag.Litarisorse = resultres;
            //ViewBag.ListaStati = uow.Stati.Where(x => x.idStato < 7).ToList();
            //Dictionary<int, string> ZoomTo = new Dictionary<int, string>();

            //ZoomTo.Add(1, "1 day");
            //ZoomTo.Add(2, "2 days");
            //ZoomTo.Add(3, "3 days");
            //ZoomTo.Add(4, "4 days");
            //ZoomTo.Add(5, "5 days");
            //ZoomTo.Add(7, "1 week");
            //ZoomTo.Add(14, "2 weeks");
            //ZoomTo.Add(21, "3 weeks");
            //ZoomTo.Add(28, "4 weeks");
            //var zooms = ZoomTo.ToList().Select(x => new { IdZoom = x.Key, Descrizione = x.Value });

            //SelectList Zooms = new SelectList(zooms, "IdZoom", "Descrizione");
            //var selected = Zooms.Where(x => x.Value == Days).First();
            //selected.Selected = true;

            //ViewBag.ZoomTo = Zooms;
            //SelectList services = new SelectList(uow.Service.ToList().Select(x => new SelectListItem()
            //{
            //    Text = x.Description,
            //    Value = x.IdService.ToString()
            //}));
            //ViewBag.Services = services;
            //return View();
        }
        //public ActionResult Index(string Dayss)
        //{
        //    viewdeleted = false;
        //    var services = uow.Service.ToList();
        //    ViewBag.Services = services;
        //    //SelectList services = new SelectList(uow.Service.ToList().Select(x => new SelectListItem()
        //    //{
        //    //    Text = x.Description,
        //    //    Value = x.IdService.ToString()
        //    //}));
        //    SelectList Servlist = new SelectList(uow.Service.ToList(), "IdService", "Description");
        //    ViewBag.ServicesList = Servlist;
        //    User user = uow.Utenti.Where(u => u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
        //    Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();
        //    resultres = new ResourceCollection();
        //    if (Session["ViewType"] != null)
        //    {


        //        switch (Session["ViewType"].ToString())
        //        {
        //            case "1":
        //                List<Laboratorio> laboratori = office == null ? uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList() : uow.Laboratori.Where(l => l.isActive && l.IdOffice == user.IdOffice).OrderBy(l => l.Position).ToList();
        //                foreach (Laboratorio l in laboratori)
        //                {
        //                    resultres.Add(new Resource { Name = l.Descrizione, Id = l.idLaboratorio.ToString() });
        //                }
        //                ViewBag.ListaLabs = laboratori;
        //                break;
        //            case "2":
        //                DateTime dtstart1 = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);
        //                DateTime dtend1 = dtstart1.AddDays(1);
        //                List<Risorsa> resources = uow.Risorse.OrderBy(x => x.Cognome).ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();
        //                var tlines =
        //                    uow.TimeLines.Where(t => t.StartDate >= dtstart1 && t.StartDate < dtend1 && !t.Deleted)
        //                    //.Select(t => t.idRisorsa)
        //                        .ToList();
        //                var idres = tlines.Select(x => x.idRisorsa).ToList();
        //                resources = resources.Where(x => idres.Contains(x.idRisorsa)).ToList();
        //                foreach (Risorsa l in resources)
        //                {
        //                    resultres.Add(new Resource { Name = string.Format("{0} {1}", l.Cognome, l.Nome), Id = l.idRisorsa.ToString() });
        //                }

        //                break;
        //            case "3":
        //                //int? idproject = System.Web.HttpContext.Current.Session["Idproject"] != null
        //                //      ? Convert.ToInt32(System.Web.HttpContext.Current.Session["Idproject"])
        //                //      : (int?)null;
        //                DateTime dtstart = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);
        //                DateTime dtend = dtstart.AddDays(1);
        //                var test = uow.Progetti.Where(p => p.TimeLines.Any(t => t.StartDate >= dtstart && t.StartDate < dtend && !t.Deleted)).OrderBy(x => x.Titolo);//.ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();
        //                List<Progetto> projects = uow.Progetti.Where(p => p.TimeLines.Any(t => t.StartDate >= dtstart && t.StartDate < dtend && !t.Deleted)).OrderBy(x => x.Titolo).ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();

        //                foreach (Progetto l in projects)
        //                {
        //                    resultres.Add(new Resource { Name = l.Titolo, Id = l.idProgetto.ToString() });
        //                }

        //                break;

        //        }
        //    }
        //    else
        //    {
        //        //   List<Laboratorio> laboratori = uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList();
        //        List<Laboratorio> laboratori = office == null ? uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList() : uow.Laboratori.Where(l => l.isActive && l.IdOffice == user.IdOffice).OrderBy(l => l.Position).ToList();
        //        foreach (Laboratorio l in laboratori)
        //        {
        //            resultres.Add(new Resource { Name = l.Descrizione, Id = l.idLaboratorio.ToString() });
        //        }
        //        ViewBag.ListaLabs = laboratori;

        //    }
        //    List<Laboratorio> laboratori1 = office == null ? uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList() : uow.Laboratori.Where(l => l.isActive && l.IdOffice == user.IdOffice).OrderBy(l => l.Position).ToList();

        //    ViewBag.ListaLabs = laboratori1;//laboratori1.Select(l => new { Descrizione = l.Descrizione, Id = l.idLaboratorio.ToString() });
        //    days = Request.QueryString["Days"] != null && !string.IsNullOrEmpty(Request.QueryString["Days"]) ? Convert.ToInt32(Request.QueryString["Days"]) : 1;

        //    //List<Laboratorio> laboratori = uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList();
        //    //ViewBag.ListaLabs = resultres;
        //    //   ResourceCollection listares = new ResourceCollection();
        //    //foreach (Laboratorio l in laboratori)
        //    //{
        //    //    listares.Add(new Resource { Name = l.Descrizione, Id = l.idLaboratorio.ToString() });
        //    //}
        //    ViewBag.Litarisorse = resultres;
        //    ViewBag.ListaStati = uow.Stati.Where(x => x.idStato < 7).ToList();
        //    Dictionary<int, string> ZoomTo = new Dictionary<int, string>();

        //    ZoomTo.Add(1, "1 day");
        //    ZoomTo.Add(2, "2 days");
        //    ZoomTo.Add(3, "3 days");
        //    ZoomTo.Add(4, "4 days");
        //    ZoomTo.Add(5, "5 days");
        //    ZoomTo.Add(7, "1 week");
        //    ZoomTo.Add(14, "2 weeks");
        //    ZoomTo.Add(21, "3 weeks");
        //    ZoomTo.Add(28, "4 weeks");
        //    var zooms = ZoomTo.ToList().Select(x => new { IdZoom = x.Key, Descrizione = x.Value });

        //    SelectList Zooms = new SelectList(zooms, "IdZoom", "Descrizione", days);
        //    //var selected = Zooms.Where(x => x.Value == days.ToString()).First();
        //    //selected.Selected = true;
        //    ViewBag.ZoomTo = Zooms;
        //    ViewBag.Days = days;
        //    ViewBag.CellDuration = days == 1 ? 30 : days < 5 ? 60 : days < 8 ? 90 : 180;
        //    ViewBag.CellWidth = 0;

        //    switch (days)
        //    {
        //        case 1:
        //            ViewBag.CellWidth = 55;
        //            break;
        //        case 2:
        //            ViewBag.CellWidth = 50;
        //            break;
        //        case 3:
        //            ViewBag.CellWidth = 35;
        //            break;
        //        case 4:
        //            ViewBag.CellWidth = 35;
        //            break;
        //        case 5:
        //            ViewBag.CellWidth = 35;
        //            break;
        //        case 7:
        //            ViewBag.CellWidth = 35;
        //            break;
        //        case 14:
        //            ViewBag.CellWidth = 30;
        //            break;
        //        case 21:
        //            ViewBag.CellWidth = 20;
        //            break;
        //        default:
        //            ViewBag.CellWidth = 20;
        //            break;
        //    }

        //    return View();
        //}

        public ActionResult Backend()
        {
            return new Dps(uow).CallBack(this);
        }

        [AcceptVerbs(HttpVerbs.Get)]
        public JsonResult GetProgetti(string query)
        {

            //using (var client = new EDMS_WS.WebServiceEdmsSoapClient("EDMS_WSSoap"))
            //{
            //    var test = client.AutocompletaListaProgetti(query);
            //}



            var quaryBase = from p in uow.Progetti
                            where p.Titolo.Contains(query) && p.IsActive
                            select new { Id = p.idProgetto, Description = p.Titolo };

            var response = quaryBase.Select(r => new
            {
                Text = r.Description,
                ID = r.Id
            });

            return Json(response, JsonRequestBehavior.AllowGet);
        }
        [AcceptVerbs(HttpVerbs.Get)]
        public JsonResult GetRisorse(string query)
        {

            var quaryBase = from p in uow.Risorse
                            where (p.Cognome.Contains(query) || p.Nome.Contains(query)) && p.Active
                            select new { Id = p.idRisorsa, Description = p.Cognome + " " + p.Nome };

            var response = quaryBase.Select(r => new
            {
                Text = r.Description,
                ID = r.Id
            });

            return Json(response, JsonRequestBehavior.AllowGet);
        }

        public JsonResult GetEventsSoundEngineer(int idrisorsa, string datetime)
        {

            DateTime date = Convert.ToDateTime(datetime);//DateTime.Now);
            var firstDayOfMonth = new DateTime(date.Year, date.Month, 1);
            var lastDayOfMonth = firstDayOfMonth.AddMonths(1).AddDays(-1);
            Risorsa risorsa = uow.Risorse.Where(x => x.idEdms == idrisorsa).SingleOrDefault();
            var eventListq = from e in uow.TimeLines
                             where e.idRisorsa == risorsa.idRisorsa && (e.StartDate >= firstDayOfMonth && e.EndDate <= lastDayOfMonth)
                             select new
                             {
                                 id = e.idTimeLine,
                                 title = e.Progetto.Titolo,
                                 start = e.StartDate,
                                 end = e.EndDate,
                                 allDay = false
                             };
            List<DiaryEvent> eventList = new List<DiaryEvent>();
            foreach (var item in eventListq)
            {
                //DiaryEvent rec = new DiaryEvent();
                //rec.Id = item.id; //we dont link this back to anything as its a group summary
                //// but the fullcalendar needs unique IDs for each event item (unless its a repeating event)

                //rec.SomeImportantKeyID = -1;
                //string StringDate = string.Format("{0:yyyy-MM-dd}", item.start);
                //rec.StartDateString = StringDate + "T00:00:00"; //ISO 8601 format
                //StringDate = string.Format("{0:yyyy-MM-dd}", item.end);
                //rec.EndDateString = StringDate + "T23:59:59";
                //rec.Title = item.title;
                //eventList.Add(rec);
                //  item.start = item.start.ToShortDateString();


            }
            var rows = eventListq.ToArray();
            return Json(rows, JsonRequestBehavior.AllowGet);
        }


        public bool soundEngineerBusy(int idrisorsa, DateTime data)
        {

            DateTime date = Convert.ToDateTime(data);//DateTime.Now);
            var firstDayOfMonth = new DateTime(date.Year, date.Month, 1);
            var lastDayOfMonth = firstDayOfMonth.AddMonths(1).AddDays(-1);
            var timeline = uow.TimeLines.Any(x => x.Risorsa.idEdms == idrisorsa && (x.StartDate <= data && x.EndDate >= data));

            return timeline;
        }

        private DateTime ConvertFromUnixTimestamp(double timestamp)
        {
            var origin = new DateTime(1970, 1, 1, 0, 0, 0, 0);
            return origin.AddSeconds(timestamp);
        }
        public ActionResult Create(DateTime start, DateTime end, string resource)
        {
            EventViewModel events = new EventViewModel
            {

                datastart = start,
                dataend = start.AddHours(3),

                Resource = Convert.ToInt32(resource)

            };

            var colors = from stato in uow.Stati.Where(x => x.idStato < 7)
                         select new { IdStato = stato.idStato, Descrizione = stato.Descrizione };
            SelectList Stati = new SelectList(colors, "IdStato", "Descrizione");
            ViewBag.Stati = Stati;

            //var soundengineers =
            //    GetSoundEngineers()
            //        .AsEnumerable()
            //        .Select(x => new { id = x.Field<int>("id"), Nominativo = x.Field<string>("Nominativo") });
            var soundengineers = uow.Risorse.Where(x => x.idEdms != null).OrderBy(x => x.Cognome).Select(x => new
            {
                Nominativo = x.Cognome + " " + x.Nome,
                Id = x.idRisorsa
            });



            ViewBag.Fonici = new SelectList(soundengineers, "Id", "Nominativo");
            return View(events);
        }
        [HttpPost]
        public ActionResult Create(EventViewModel evento)
        {

            Message m = new Message()
            {
                color = "Green",
                message = "WO CREATE successfully."
            };
            if (ModelState.IsValid)
            {

                try
                {
                    TimeLine t = new TimeLine();
                    t.idProgetto = evento.idProgetto;
                    t.StartDate = evento.datastart.Value;
                    t.EndDate = evento.dataend.Value;
                    t.idStato = evento.Stato;
                    t.idLaboratorio = evento.Resource;
                    t.idRisorsa =
                        this.uow.Risorse.Where(x => x.idEdms == evento.idRisorsa)
                            .Select(x => x.idRisorsa)
                            .SingleOrDefault();
                    t.Note = evento.Note;
                    t.Continuous = evento.continuous;
                    uow.TimeLines.Add(t);
                    uow.Commit();
                }
                catch (Exception ex)
                {
                    Logger.Instance.Error($"{System.Web.HttpContext.Current.Request.Url} {ex.Message}");
                    m.color = "Red";
                    m.message = "Error updating event. WO NOT CREATED";
                }
                return Json(m);

            }
            var colors = from stato in uow.Stati.Where(x => x.idStato < 7)
                         select new { IdStato = stato.idStato, Descrizione = stato.Descrizione };
            SelectList Stati = new SelectList(colors, "IdStato", "Descrizione");
            ViewBag.Stati = Stati;
            m.color = "Red";
            m.message = "Some fields are missing. Event NOT UPDATED";
            return Json(m);

        }
        public ActionResult Edit(string idEvent)
        {
            try
            {
                int idtimeline = Convert.ToInt32(idEvent);
                int? ris = null;
                var timelines = uow.TimeLines.Where(tm => tm.idTimeLine == idtimeline).FirstOrDefault();
                EventViewModel events = new EventViewModel
                {
                    id = timelines.idTimeLine,
                    datastart = timelines.StartDate,
                    dataend = timelines.EndDate,
                    DescrizioneCliente = timelines.Progetto.Cliente.DescrizioneCliente,
                    Direttore = timelines.Progetto.Director,
                    Titolo = timelines.Progetto.Titolo,
                    Resource = timelines.idLaboratorio,
                    color = timelines.Stato.Colore,
                    Stato = timelines.idStato,
                    idProgetto = timelines.Progetto.idProgetto,
                    idRisorsa = timelines.Risorsa != null ? timelines.Risorsa.idRisorsa : ris,
                    Risorsa = timelines.Risorsa != null ? timelines.Risorsa.Cognome + " " + timelines.Risorsa.Nome : string.Empty,
                    Note = timelines.Note,
                    continuous = timelines.Continuous

                };
                var labs = from lab in uow.Laboratori
                           select new { Idlab = lab.idLaboratorio, Descrizione = lab.Descrizione };
                SelectList listalabs = new SelectList(labs, "Idlab", "Descrizione", timelines.idLaboratorio);
                ViewBag.Laboratori = listalabs;

                var stati = from stato in uow.Stati.Where(x => x.idStato < 7)
                            select new { IdStato = stato.idStato, Descrizione = stato.Descrizione };
                SelectList Stati = new SelectList(stati, "IdStato", "Descrizione", timelines.idStato);
                ViewBag.Stati = Stati;

                var clients = from cli in uow.Clienti.OrderBy(x => x.DescrizioneCliente)
                              select new { IdCliente = cli.idClient, Descrizione = cli.DescrizioneCliente };
                SelectList Committenti = new SelectList(clients, "IdCliente", "Descrizione", timelines.Progetto.idClient);
                ViewBag.Committente = Committenti;


                return View(events);
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"{System.Web.HttpContext.Current.Request.Url} {ex.Message}");


            }
            return View(new EventViewModel());
        }
        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult Edit(EventViewModel form)
        {

            Message m = new Message()
            {
                color = "Green",
                message = "Event UPDATE successfully."
            };
            try
            {
                int? risid = null;
                DateTime tempdt;

                //new EventManager(this).EventEdit(form["Id"], form["Text"]);
                DateTime dt_start = form.datastart.Value;// Convert.ToDateTime(form["datastart"]);
                DateTime dt_end = form.dataend.Value;// Convert.ToDateTime(form["dataend"]);
                //dt_sart.DayOfWeek == DayOfWeek.Sunday
                DateTime d_start = new DateTime();
                DateTime d_end = new DateTime();
                int i = 0;
                int idTimeLine = form.id;// Convert.ToInt32(form["id"]);

                TimeLine t = uow.TimeLines.Where(tl => tl.idTimeLine == idTimeLine).SingleOrDefault();
                DateTime appo_dt_start = dt_start;

                t.StartDate = dt_start;
                t.EndDate = dt_end;
                t.idStato = form.Stato;
                //t.Progetto.Titolo = form.Titolo;// (string)form["Titolo"];
                t.idProgetto = form.idProgetto;
                t.Progetto.idClient = Convert.ToInt32(form.Committente);
                t.Progetto.Director = form.Direttore;
                t.Note = form.Note;
                t.idLaboratorio = Convert.ToInt32(form.Resource);
                t.idRisorsa = form.idRisorsa != null ? Convert.ToInt32(form.idRisorsa.Value) : risid.Value;
                t.Continuous = form.continuous;
                uow.Commit();

                //if ((dt_end - dt_start).Hours > 0 && (dt_end - dt_start).Hours <= 24)
                //{
                //    t.StartDate = dt_start;
                //    t.EndDate = dt_end;
                //    t.idStato = form.Stato;
                //    //t.Progetto.Titolo = form.Titolo;// (string)form["Titolo"];
                //    t.idProgetto = form.idProgetto;
                //    t.Progetto.idClient = Convert.ToInt32(form.Committente);
                //    t.Progetto.Director = form.Direttore;
                //    t.Note = form.Note;
                //    t.idLaboratorio = Convert.ToInt32(form.Resource);
                //    t.idRisorsa = form.idRisorsa != null ? Convert.ToInt32(form.idRisorsa) : risid;
                //    uow.Commit();
                //}
                //else
                //{
                //    for (DateTime dt = dt_start; dt <= dt_end; dt = dt.AddDays(i))
                //    {
                //        if (!getFeriale(dt))
                //        {
                //            TimeLine new_t = new TimeLine();
                //            new_t.idProgetto = form.idProgetto;
                //            //new_t.Progetto = t.Progetto;
                //            new_t.StartDate = dt;
                //            new_t.EndDate = dt.AddHours(24 - dt.Hour);
                //            new_t.idLaboratorio = form.Resource;
                //            new_t.idStato = form.Stato;
                //            t.Progetto.idClient = Convert.ToInt32(form.Committente);
                //            t.Progetto.Director = form.Direttore;
                //            new_t.Note = form.Note;
                //            uow.TimeLines.Add(new_t);
                //            uow.Commit();
                //        }

                //        i++;

                //    }
                //}
                if (i > 0)
                {
                    uow.TimeLines.Remove(t);
                    uow.Commit();
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"{System.Web.HttpContext.Current.Request.Url} {ex.Message}");
                m.color = "Red";
                m.message = "Error updating event. Event NOT UPDATED";
            }
            return Json(m);
        }

        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult Copy(EventViewModel form)
        {
            Message m = new Message()
            {
                color = "Green",
                message = "Event UPDATE successfully."
            };
            try
            {
                //new EventManager(this).EventEdit(form["Id"], form["Text"]);
                DateTime dt_start = form.datastart.Value;// Convert.ToDateTime(form["datastart"]);
                DateTime dt_end = form.dataend.Value;// Convert.ToDateTime(form["dataend"]);
                //dt_sart.DayOfWeek == DayOfWeek.Sunday
                DateTime d_start = new DateTime();
                DateTime d_end = new DateTime();
                int i = 0;
                int idTimeLine = form.id;// Convert.ToInt32(form["id"]);

                TimeLine t = uow.TimeLines.Where(tl => tl.idTimeLine == idTimeLine).SingleOrDefault();
                TimeLine new_t = new TimeLine();
                DateTime appo_dt_start = dt_start;

                if ((dt_end - dt_start).Hours > 0 && (dt_end - dt_start).Hours <= 24)
                {
                    new_t.StartDate = dt_start;
                    new_t.EndDate = dt_end;
                    new_t.idStato = form.Stato;
                    new_t.idLaboratorio = form.Resource;
                    new_t.idProgetto = form.idProgetto;
                    new_t.Note = form.Note;
                    new_t.idRisorsa = form.idRisorsa.Value;
                    t.Progetto.idClient = Convert.ToInt32(form.Committente);
                    t.Progetto.Director = form.Direttore;
                    uow.TimeLines.Add(new_t);
                    uow.Commit();
                }
                else
                {
                    for (DateTime dt = dt_start; dt <= dt_end; dt = dt.AddDays(i))
                    {
                        if (!getFeriale(dt))
                        {
                            new_t = new TimeLine();
                            new_t.StartDate = dt;
                            new_t.EndDate = dt.AddHours(24 - dt.Hour);
                            new_t.idStato = form.Stato;
                            new_t.idLaboratorio = form.Resource;
                            new_t.idProgetto = form.idProgetto;
                            t.Progetto.idClient = Convert.ToInt32(form.Committente);
                            t.Progetto.Director = form.Direttore;
                            uow.TimeLines.Add(new_t);

                            uow.Commit();
                        }

                        i++;

                    }
                }

            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"{System.Web.HttpContext.Current.Request.Url} {ex.Message}");
                m.color = "Red";
                m.message = "Error updating event. Event NOT UPDATED";
            }
            return Json(m);
        }

        protected bool getFeriale(DateTime dt)
        {

            if (dt.DayOfWeek == DayOfWeek.Saturday || dt.DayOfWeek == DayOfWeek.Sunday)
            {
                return true;
            }
            else
                return false;
        }

        public ActionResult NewPrint(string datastart, int ndays, int idService)
        {
            var englishCulture = new CultureInfo("en-US");
            //Logger.Instance.Info($"englishCulture {englishCulture.Name}");
            //string[] dt = Request.QueryString[0].Split('/');
            //ViewBag.dt = Request.QueryString[0];
            //string dts = new JavaScriptSerializer().Deserialize<string>(datastart);
            DateTime newdate = Convert.ToDateTime(datastart);// Convert.ToDateTime(Request.QueryString[0]);// new DateTime(Convert.ToInt32(dt[2]), Convert.ToInt32(dt[1]), Convert.ToInt32(dt[0]));
            //ViewBag.datastart =  Convert.ToDateTime(Request.QueryString[0]);
            ViewBag.datastart = newdate;
            ViewBag.days = ndays;//Request.QueryString[1];
            ViewBag.idService = idService;//Request.QueryString[1];
            ViewBag.Dataprint = string.Format("{0} {1} {2} {3}",
               newdate.DayOfWeek,
               newdate.Day,
               englishCulture.DateTimeFormat.GetMonthName(newdate.Month), newdate.Year);
            return View();
        }

        [HttpGet]
        public ActionResult Print(string datastart, int ndays, int idService)
        {
            try
            {
                DayPilot.Web.Ui.DayPilotScheduler DayPilotScheduler1 = new DayPilot.Web.Ui.DayPilotScheduler();
                DateTime input = Convert.ToDateTime(datastart);
                DateTime StartDate = Convert.ToDateTime(datastart);
                DayPilotScheduler1.StartDate = DayPilotScheduler1.DynamicLoading ? DayPilotScheduler1.ViewPort.Start : StartDate;
                DayPilotScheduler1.ScrollX = 0;
                DayPilotScheduler1.ScrollY = 0;
                DayPilotScheduler1.Resources.Clear();
                List<Laboratorio> laboratori = uow.Laboratori.Where(l => l.isActive && l.IdService == idService /*&& l.IsInternal */&& l.IdOffice == 1 && l.IdParent.HasValue).OrderBy(l => l.Position).ToList();
                DayPilot.Web.Ui.ResourceCollection listares = new DayPilot.Web.Ui.ResourceCollection();
                foreach (Laboratorio l in laboratori)
                {
                    DayPilotScheduler1.Resources.Add(l.Descrizione, l.idLaboratorio.ToString());
                }
                DayPilotScheduler1.CssOnly = true;
                DayPilotScheduler1.Width = Unit.Percentage(100);
                DayPilotScheduler1.DurationBarVisible = false;
                DayPilotScheduler1.DurationBarColor = ColorTranslator.FromHtml("#ccc");


                DayPilotScheduler1.Theme = "iyuno";
                DayPilotScheduler1.HourNameBackColor = ColorTranslator.FromHtml("#F0F0F0");
                DayPilotScheduler1.BackColor = Color.White;
                DayPilotScheduler1.BorderColor = ColorTranslator.FromHtml("#ccc");
                DayPilotScheduler1.HeaderFontColor = ColorTranslator.FromHtml("#666");
                DayPilotScheduler1.CellBorderColor = ColorTranslator.FromHtml("#F0F0F0");
                DayPilotScheduler1.EventFontColor = ColorTranslator.FromHtml("#ffffff");
                DayPilotScheduler1.EventFontSize = "14pt";

                DayPilotScheduler1.EventBorderColor = ColorTranslator.FromHtml("#F0F0F0");
                DayPilotScheduler1.EventBackColor = ColorTranslator.FromHtml("#fafafa");
                DayPilotScheduler1.EventHeight = 120;
                DayPilotScheduler1.CellWidth = 120;
                //DayPilotScheduler1.RowHeaderWidth = 100;
                // DayPilotScheduler1.DurationBarVisible = true;
                DayPilotScheduler1.Layout = DayPilot.Web.Ui.Enums.LayoutEnum.Auto;
                DayPilotScheduler1.ShowNonBusiness = false;
                DayPilotScheduler1.CellDuration = ndays == 1 ? 30 : ndays < 5 ? 60 : ndays < 8 ? 90 : 180;
                DayPilotScheduler1.Days = ndays;
                //DayPilotScheduler1.CellGroupBy = DayPilot.Web.Ui.Enums.GroupByEnum.Hour;
                DayPilotScheduler1.BusinessBeginsHour = 8;
                DayPilotScheduler1.BusinessEndsHour = 23;
                //DayPilotScheduler1.Scale = TimeScale.CellDuration;
                DateTime dataend = StartDate.AddDays(days + 1);

                var timelines = uow.TimeLines
                    .Where(x => !x.Deleted && x.Stato.Descrizione != "PICK UP"
                    && x.Progetto.Titolo.ToUpper() != "FERIE" && x.StartDate >= StartDate && x.EndDate < dataend
                    && !x.Deleted && x.Laboratorio.IdService == idService && x.Laboratorio.IsInternal && x.Laboratorio.IdOffice == 1);//.ToList();
                List<TimeLine> tls = timelines.ToList();
                var events = from e in tls
                             select new EventViewModel
                             {
                                 id = e.idTimeLine,
                                 datastart = e.StartDate,
                                 dataend = e.EndDate,
                                 Testo = string.Format("{0}\nD: {1}\nF:{2}",
                                          e.StartDate.ToString("HH:mm") + "-" + e.EndDate.ToString("HH:mm") + "\n" + e.Progetto.Cliente.DescrizioneCliente + "\n" +
                                          (!string.IsNullOrEmpty(e.Progetto.DisplayName) ? e.Progetto.DisplayName : e.Progetto.Titolo),
                                            e.Progetto.Director,
                                            (e.Risorsa != null ? e.Risorsa.Cognome + " " + e.Risorsa.Nome : "")),

                                 DescrizioneCliente = e.Progetto.Cliente.DescrizioneCliente,
                                 Direttore = e.Progetto.Director,
                                 Titolo = e.Progetto.Titolo,
                                 Resource = e.idLaboratorio,
                                 color = e.Stato.Colore,
                                 coloreHtml = ColorTranslator.FromHtml(e.Stato.Colore),
                                 Stato = e.idStato
                             };
                DayPilotScheduler1.BusinessBeginsHour = 8;
                DayPilotScheduler1.BusinessEndsHour = 23;
                DayPilotScheduler1.DataTagFields = "id, Testo, Resource";

                DayPilotScheduler1.DataSource = events;
                DayPilotScheduler1.DataStartField = "datastart";
                DayPilotScheduler1.DataEndField = "dataend";
                DayPilotScheduler1.DataIdField = "id";
                DayPilotScheduler1.DataTextField = "Testo";
                DayPilotScheduler1.DataResourceField = "Resource";
                //TimeHeaderCollection theaders = new TimeHeaderCollection();

                DayPilot.Web.Ui.TimeHeader th = new DayPilot.Web.Ui.TimeHeader();
                // First header - Day name and number
                th = new DayPilot.Web.Ui.TimeHeader();
                th.GroupBy = GroupByEnum.Day;
                th.Format = "dddd dd"; // This will show "Monday 28" (day name and number)
                DayPilotScheduler1.TimeHeaders.Add(th);

                // Second header - Hours
                th = new DayPilot.Web.Ui.TimeHeader();
                th.GroupBy = GroupByEnum.Hour;
                th.Format = "HH";
                DayPilotScheduler1.TimeHeaders.Add(th);

                // Third header - Minutes (half-hour intervals)
                th = new DayPilot.Web.Ui.TimeHeader();
                th.GroupBy = GroupByEnum.Cell;
                th.Format = "mm";
                DayPilotScheduler1.TimeHeaders.Add(th);

                // Make sure cell duration is set to 30 minutes to show half-hour intervals
                // DayPilotScheduler1.CellDuration = days == 1 ? 30 : days < 5 ? 60 : days < 8 ? 90 : 180;



                //   DayPilotScheduler1.BeforeCellRender += new BeforeCellRenderEventHandler(DayPilotCalendar1_BeforeCellRender);
                DayPilotScheduler1.BeforeEventRender += new BeforeEventRenderEventHandler(DayPilotScheduler1_BeforeEventRender);
                DayPilotScheduler1.BeforeTimeHeaderRender += new BeforeTimeHeaderRenderEventHandler(DayPilotScheduler2_OnBeforeTimeHeaderRender);
                DayPilotScheduler1.BeforeResHeaderRender += new BeforeResHeaderRenderEventHandler(DayPilotScheduler1_OnBeforeResHeaderRender);
                DayPilotScheduler1.HeaderFontSize = "16";
                DayPilotScheduler1.DataBind();
                MemoryStream img = DayPilotScheduler1.Export(ImageFormat.Png);
                return Json(new { base64imgage = Convert.ToBase64String(img.ToArray()) }
                    , JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"{System.Web.HttpContext.Current.Request.Url} {ex.Message}");
                throw;
            }

        }
        private void DayPilotScheduler1_OnBeforeResHeaderRender(object sender, BeforeResHeaderRenderEventArgs e)
        {
            //e.Html = "<span style=\"clor:red;\"" + e.Html + "</span>";
            e.CssClass = "resourcefont";
        }
        private void DayPilotScheduler2_OnBeforeTimeHeaderRender(object sender, BeforeTimeHeaderRenderEventArgs e)
        {
            days = 1;
            var englishCulture = new CultureInfo("en-US");
            if (e.Level == 0)
            {
                e.InnerHTML = String.Format("{0} {1} {2} {3}", e.Start.DayOfWeek, e.Start.Day,
                    englishCulture.DateTimeFormat.GetMonthName(e.Start.Month), e.Start.Year);
                //  e.InnerHTML = String.Format("<span \">{0} {1} {2}</span>", e.Start.DayOfWeek, e.Start.Day, CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(e.Start.Month));
            }
            //if (e.Level == 2 && e.InnerHTML == e.Start.Hour.ToString())
            //{
            //    e.InnerHTML = e.Start.Minute.ToString();
            //}

            //if (e.Level == 0)
            //{
            //    e.InnerHTML = String.Format("{0} {1} {2} {3}", e.Start.DayOfWeek, e.Start.Day,
            //        CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(e.Start.Month), e.Start.Year);

            //}

            //if (e.Level == 0 && days > 1)
            //{

            //    e.InnerHTML = string.Format("{0} {1}", e.Start.DayOfWeek.ToString().Substring(0, 3),
            //        e.Start.ToString("MMMM dd,yyyy"));// e.Start.ToString("D"); //e.Start.ToString("MMMM DD dd, yyyy");
            //}
            if (days <= 5)
            {
                if (days <= 2)
                {
                    if (e.Level == 2 && e.InnerHTML == e.Start.Hour.ToString())
                    {
                        e.InnerHTML = e.Start.Minute.ToString();
                    }
                }
                else
                {
                    if (e.Level == 2)
                    {
                        e.InnerHTML = "<span style=\"font-size=5px !important;\">" + e.Start.Minute.ToString() + "</span>";
                    }
                }
                if (e.Level == 2 && e.InnerHTML == e.Start.Hour.ToString())
                {
                    e.InnerHTML = e.Start.Minute.ToString();
                }

            }

            //if (e.Level == 0)
            //{
            //    e.InnerHTML = String.Format("{0} {1} {2} {3}", e.Start.DayOfWeek, e.Start.Day,
            //        CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(e.Start.Month), e.Start.Year);

            //}
            //if (e.Level == 0 && days > 1)
            //{

            //    e.InnerHTML = string.Format("{0} {1}", e.Start.DayOfWeek.ToString().Substring(0, 3),
            //        e.Start.ToString("MMMM dd,yyyy"));// e.Start.ToString("D"); //e.Start.ToString("MMMM DD dd, yyyy");
            //}
            //if (days == 1)
            //{

            //    //if (e.Level == 2 && e.InnerHTML == e.Start.Hour.ToString())
            //    //{
            //    //    e.InnerHTML = e.Start.Minute.ToString();
            //    //}
            //    if (e.Level == 1)
            //    {
            //        if (((DayPilot.Web.Ui.DayPilotScheduler)sender).CellDuration < 60)
            //        {
            //            e.InnerHTML = String.Format("{0}-{1}", e.Start.ToString("HH:mm"), e.End.ToString("HH:mm"));

            //        }
            //        if (((DayPilot.Web.Ui.DayPilotScheduler)sender).CellDuration > 60)
            //        {
            //            e.InnerHTML = String.Format("{0}-{1}", e.Start.Hour,
            //            e.Start.AddMinutes(((DayPilot.Web.Ui.DayPilotScheduler)sender).CellDuration).Hour, e.Start.ToString("HH:mm"), e.Start.AddMinutes(((DayPilot.Web.Ui.DayPilotScheduler)sender).CellDuration).ToString("HH:mm"));

            //        }
            //        if (((DayPilot.Web.Ui.DayPilotScheduler)sender).CellDuration == 60)
            //        {
            //            e.InnerHTML = String.Format("{0}", e.Start.Hour,
            //           e.Start.AddMinutes(((DayPilot.Web.Ui.DayPilotScheduler)sender).CellDuration).Hour, e.Start.ToString("HH:mm"), e.Start.AddMinutes(((DayPilot.Web.Ui.DayPilotScheduler)sender).CellDuration).ToString("HH:mm"));
            //        }
            //    }
            //if (e.Level == 2)
            //{
            //    if (((DayPilot.Web.Ui.DayPilotScheduler)sender).CellDuration > 60)
            //    {
            //        e.InnerHTML = String.Format("{0}-{1}", e.Start.Hour,
            //        e.Start.AddMinutes(((DayPilot.Web.Ui.DayPilotScheduler)sender).CellDuration).Hour, e.Start.ToString("HH:mm"), e.Start.AddMinutes(((DayPilot.Web.Ui.DayPilotScheduler)sender).CellDuration).ToString("HH:mm"));

            //    }
            //    if (((DayPilot.Web.Ui.DayPilotScheduler)sender).CellDuration == 60)
            //    {
            //        e.InnerHTML = String.Format("{0}", e.Start.Hour,
            //       e.Start.AddMinutes(((DayPilot.Web.Ui.DayPilotScheduler)sender).CellDuration).Hour, e.Start.ToString("HH:mm"), e.Start.AddMinutes(((DayPilot.Web.Ui.DayPilotScheduler)sender).CellDuration).ToString("HH:mm"));
            //    }


            //}
            //}
            //else
            //{
            //    if (e.Level > 0)
            //    {
            //        if (((DayPilot.Web.Ui.DayPilotScheduler)sender).CellDuration > 60)
            //        {
            //            e.InnerHTML = String.Format("{0}-{1}", e.Start.Hour,
            //            e.Start.AddMinutes(((DayPilot.Web.Ui.DayPilotScheduler)sender).CellDuration).Hour, e.Start.ToString("HH:mm"), e.Start.AddMinutes(((DayPilot.Web.Ui.DayPilotScheduler)sender).CellDuration).ToString("HH:mm"));

            //        }
            //        if (((DayPilot.Web.Ui.DayPilotScheduler)sender).CellDuration == 60)
            //        {
            //            e.InnerHTML = String.Format("{0}", e.Start.Hour,
            //           e.Start.AddMinutes(((DayPilot.Web.Ui.DayPilotScheduler)sender).CellDuration).Hour, e.Start.ToString("HH:mm"), e.Start.AddMinutes(((DayPilot.Web.Ui.DayPilotScheduler)sender).CellDuration).ToString("HH:mm"));
            //        }


            //    }
            //}

        }


        private void DayPilotScheduler1_BeforeEventRender(object sender, BeforeEventRenderEventArgs e)
        {
            e.Html = e.Text;
            e.DurationBarColor = "#000000";
            e.DurationBarVisible = true;

            e.BackgroundColor = e.DataItem["color"] == DBNull.Value ? "" : e.DataItem["color"].ToString();// (string)e.DataItem["color"];
            e.FontColor = "#FFFFFF";
            if (e.BackgroundColor == "#ffdd00" || e.BackgroundColor == "#7ec3ff" || e.BackgroundColor == "#eeeeee")
            {
                e.FontColor = "#000000";
            }
        }


        protected void DayPilotScheduler1_BeforeCellRender(object sender, DayPilot.Web.Ui.Events.BeforeCellRenderEventArgs e)
        {

            //   e.IsBusiness = false;
            //e.Html = "<span>ciao</span>";


        }



        class Dps : DayPilotScheduler
        {
            //private bool useViewPort;
            Random random = new Random();
            private IEDMSUnitOfWork uow;
            public Dps(IEDMSUnitOfWork uow)
            {
                this.uow = uow;
            }
            protected override void OnInit(InitArgs ea)
            {
                User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();

                if (System.Web.HttpContext.Current.Session["ViewType"] != null)
                {

                    switch (System.Web.HttpContext.Current.Session["ViewType"].ToString())
                    {
                        case "1":
                            List<Laboratorio> laboratori = office == null ? uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList() : uow.Laboratori.Where(l => l.isActive && l.IdOffice == user.IdOffice).OrderBy(l => l.Position).ToList();
                            foreach (Laboratorio l in laboratori)
                            {
                                resultres.Add(new Resource { Name = l.Descrizione, Id = l.idLaboratorio.ToString() });
                            }

                            break;
                        case "2":
                            DateTime dtstart1 = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);
                            DateTime dtend1 = dtstart1.AddDays(1);
                            List<Risorsa> resources = uow.Risorse.OrderBy(x => x.Cognome).ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();
                            var tlines =
                                uow.TimeLines.Where(t => t.StartDate >= dtstart1 && t.StartDate < dtend1 && !t.Deleted)
                                    //.Select(t => t.idRisorsa)
                                    .ToList();
                            var idres = tlines.Select(x => x.idRisorsa).ToList();
                            resources = resources.Where(x => idres.Contains(x.idRisorsa)).ToList();
                            foreach (Risorsa l in resources)
                            {
                                resultres.Add(new Resource { Name = string.Format("{0} {1}", l.Cognome, l.Nome), Id = l.idRisorsa.ToString() });
                            }

                            break;
                        case "3":
                            DateTime dtstart = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);
                            DateTime dtend = dtstart.AddDays(1);
                            var test = uow.Progetti.Where(p => p.TimeLines.Any(t => t.StartDate >= dtstart && t.StartDate < dtend && !t.Deleted)).OrderBy(x => x.Titolo);//.ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();
                            List<Progetto> projects = uow.Progetti.Where(p => p.TimeLines.Any(t => t.StartDate >= dtstart && t.StartDate < dtend && !t.Deleted)).OrderBy(x => x.Titolo).ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();

                            foreach (Progetto l in projects)
                            {
                                resultres.Add(new Resource { Name = l.Titolo, Id = l.idProgetto.ToString() });
                            }

                            break;

                    }
                }
                else
                {
                    //   List<Laboratorio> laboratori = uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList();
                    List<Laboratorio> laboratori = office == null ? uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList() : uow.Laboratori.Where(l => l.isActive && l.IdOffice == user.IdOffice).OrderBy(l => l.Position).ToList();
                    foreach (Laboratorio l in laboratori)
                    {
                        resultres.Add(new Resource { Name = l.Descrizione, Id = l.idLaboratorio.ToString() });
                    }


                }
                ScrollTo(DateTime.Today.ToUniversalTime());
                Update(CallBackUpdateType.Full);
                // UpdateWithMessage("Welcome!", CallBackUpdateType.Full);
            }
            protected virtual void OnInclueCell(BeforeResHeaderRenderArgs e)
            {
            }
            protected override void OnBeforeTimeHeaderRender(BeforeTimeHeaderRenderArgs e)
            {

                var englishCulture = new CultureInfo("en-US");
                if (e.Level == 0)
                {
                    e.InnerHtml = String.Format("{0} {1} {2} {3}", e.Start.DayOfWeek, e.Start.Day,
                        englishCulture.DateTimeFormat.GetMonthName(e.Start.Month), e.Start.Year);
                    //  e.InnerHTML = String.Format("<span \">{0} {1} {2}</span>", e.Start.DayOfWeek, e.Start.Day, CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(e.Start.Month));
                }

                //if (e.Level == 0)
                //{
                //    e.InnerHtml = e.Start.ToString("MMMM dd, yyyy");
                //}
                if (e.Level > 0 && e.Start.Hour >= 9)
                {
                    e.InnerHtml = String.Format("<span title=\"{0}\" \">{0} - {1}</span>", e.Start.Hour, e.Start.AddHours(3).Hour);
                    e.ToolTip = e.Start.ToString("HH:mm") + " - " + e.Start.AddHours(3).ToString("HH:mm");

                }



            }
            protected override void OnBeforeCellRender(BeforeCellRenderArgs e)
            {

            }
            protected override void OnBeforeEventRender(BeforeEventRenderArgs e)
            {
                //e.BackgroundColor = e.DataItem["color"] == DBNull.Value ? "" : e.DataItem["color"].ToString();// (string)e.DataItem["color"];
                //e.Html = e.Text;
                e.BackgroundColor = e.DataItem["color"] == DBNull.Value ? "" : e.DataItem["color"].ToString();// (string)e.DataItem["color"];
                if (Convert.ToInt32(e.DataItem["Stato"].ToString()) == (int)StatusEnum.CLOSED)
                {
                    e.FontColor = "#000000";
                }
                if (Convert.ToBoolean(e.DataItem["deleted"]))
                {
                    e.BackgroundColor = "#000000";
                    e.FontColor = "#FFFFFF";

                }
                e.Html = e.Text;
                e.EventClickEnabled = Convert.ToInt32(e.DataItem["Stato"].ToString()) != (int)StatusEnum.CLOSED;
                e.EventMoveEnabled = Convert.ToInt32(e.DataItem["Stato"].ToString()) != (int)StatusEnum.CLOSED;
                e.EventResizeEnabled = Convert.ToInt32(e.DataItem["Stato"].ToString()) != (int)StatusEnum.CLOSED;
                e.EventRightClickEnabled = Convert.ToInt32(e.DataItem["Stato"].ToString()) != (int)StatusEnum.CLOSED;
            }


            protected override void OnEventMove(EventMoveArgs e)
            {
                //if (new EventManager(Controller).Get(e.Id) != null)
                //{
                //    new EventManager(Controller).EventMove(e.Id, e.NewStart, e.NewEnd, e.NewResource);
                //}
                //else // external drag&drop
                //{
                //    new EventManager(Controller).EventCreate(e.NewStart, e.NewEnd, e.Text, e.NewResource, e.Id);
                //}

                int id = Convert.ToInt32(e.Id);
                TimeLine t = uow.TimeLines.Where(tm => tm.idTimeLine == id).FirstOrDefault();

                t.StartDate = (DateTime)e.NewStart;
                t.EndDate = (DateTime)e.NewEnd;
                t.idLaboratorio = Convert.ToInt32(e.NewResource);
                uow.Commit();
                UpdateWithMessage("Event moved.");


            }

            protected override void OnEventResize(EventResizeArgs ea)
            {
                //new EventManager(Controller).EventMove(ea.Id, ea.NewStart, ea.NewEnd, ea.Resource);
                int id = Convert.ToInt32(ea.Id);
                TimeLine t = uow.TimeLines.Where(tm => tm.idTimeLine == id).FirstOrDefault();
                t.StartDate = (DateTime)ea.NewStart;
                t.EndDate = (DateTime)ea.NewEnd;

                uow.Commit();

                Update();
            }

            protected override void OnEventBubble(EventBubbleArgs e)
            {
                int id = Convert.ToInt32(e.Id);
                TimeLine timeline = uow.TimeLines.Where(t => t.idTimeLine == id).SingleOrDefault();

                //e.BubbleHtml = string.Format("<span style=\"color:#FFF\">{0}<br/>{1} - {2}<br/>Direttore: {3}<br/>{4}<br/>{5}</span>", timeline.Progetto.Cliente.DescrizioneCliente, timeline.StartDate.ToShortTimeString(), timeline.EndDate.ToShortTimeString(), timeline.Progetto.Director, timeline.Progetto.Titolo, 
                //    timeline.Note != null ? "<b>-- Special Instruction --</b> <br/> " + timeline.Note : "");
                e.BubbleHtml = string.Format("<span style=\"color:#FFF\">{0}<br/>{1} - {2}<br/><b><u>Sala: {3}</u></b><br/>Direttore: {4}<br/>{5}<br/>Risorsa: {6}<br/>{7}</span>",
                                            timeline.Progetto.Cliente.DescrizioneCliente,
                                            timeline.StartDate.ToShortTimeString(),
                                            timeline.EndDate.ToShortTimeString(),
                                            timeline.Laboratorio.Descrizione,
                                            timeline.Progetto.Director,
                                            timeline.Progetto.Titolo,
                                            timeline.Risorsa != null ? timeline.Risorsa.Cognome + " " + timeline.Risorsa.Nome : "",
                                             timeline.Note != null ? "<b>-- Special Instruction --</b> <br/> " + timeline.Note : "");
                //e.BubbleHtml = "Event details for id: " + e.Id;
            }

            protected override void OnTimeRangeSelected(TimeRangeSelectedArgs e)
            {

                TimeLine tl = new TimeLine();
                tl.StartDate = e.Start;
                tl.EndDate = e.End;
                Progetto p = new Progetto();
                int idlab = Convert.ToInt32(e.Resource);
                Laboratorio lab = uow.Laboratori.Where(la => la.idLaboratorio == idlab).Single();
                // p.Laboratorio = lab;
                tl.idLaboratorio = idlab;
                tl.Progetto = p;

                uow.TimeLines.Add(tl);
                uow.Commit();
                UpdateWithMessage("New event created", CallBackUpdateType.EventsOnly);
            }

            protected override void OnFinish()
            {
                // only load the data if an update was requested by an Update() call
                if (UpdateType == CallBackUpdateType.None)
                {
                    return;
                }
                switch (UpdateType)
                {
                    case CallBackUpdateType.None:
                        return;
                        break;
                    case CallBackUpdateType.Auto:
                        break;
                    default:
                        if (HeaderColumns.Count == 0)
                        {
                            CornerHtml = String.Format("<div style='padding:5px; font-weight: bold; font-size:22px; text-align:center'>{0}</div>", Calendar.GetYear(StartDate));
                        }
                        int? idproject = System.Web.HttpContext.Current.Session["Idproject"] != null
                              ? Convert.ToInt32(System.Web.HttpContext.Current.Session["Idproject"])
                              : (int?)null;
                        DateTime start = DynamicLoading ? ViewPort.Start : StartDate;
                        DateTime end = start.AddDays(days);//AddHours(23).AddMinutes(59);//DynamicLoading ? ViewPort.End.AddDays(1) : EndDate);


                        var timelines = viewdeleted ? uow.TimeLines.AsNoTracking().Include(x => x.Risorsa).Include(x => x.Progetto).Where(x => x.StartDate >= start && x.EndDate <= end) : uow.TimeLines.Include(x => x.Risorsa).Include(x => x.Progetto).Where(x => x.StartDate >= start && x.EndDate <= end && !x.Deleted);//.ToList();
                        List<TimeLine> tls = timelines.ToList();
                        if ((string)ClientState["filter"] != null)
                        {
                            tls = tls.Where(t => t.Progetto.Titolo.Contains((string)ClientState["filter"])).ToList();
                        }

                        var events = from e in tls
                                     select new EventViewModel
                                     {
                                         deleted = e.Deleted,
                                         id = e.idTimeLine,
                                         datastart = e.StartDate,
                                         dataend = e.EndDate,
                                         Testo = string.Format("<span style=\"color:#FFF\">{0}<br/>{1} - {2}<br/>Direttore: {3}<br/>{4}{5}<br/>{6}</span>",
                                                    e.Progetto.Cliente.DescrizioneCliente,


                                                    e.StartDate.ToShortTimeString(),
                                                    e.EndDate.ToShortTimeString(),
                                                    e.Progetto.Director,
                                                     //e.Progetto.Titolo,
                                                     System.Web.HttpContext.Current.Session["ViewType"] != null ?
                                                        System.Web.HttpContext.Current.Session["ViewType"].ToString() == "1" ?
                                                            e.Progetto.Titolo :
                                                                e.Laboratorio.Descrizione : e.Progetto.Titolo,
                                                                  System.Web.HttpContext.Current.Session["ViewType"] != null ?
                                                        System.Web.HttpContext.Current.Session["ViewType"].ToString() == "1" ?
                                                    e.Risorsa != null ? "<br/>Resource:  " + e.Risorsa.Cognome + " " + e.Risorsa.Nome : "" :
                                                    System.Web.HttpContext.Current.Session["ViewType"].ToString() == "2" ?
                                                    "<br/>Project:  " + e.Progetto.Titolo + " " :

                                                                e.Risorsa != null ? "<br/>Resource:  " + e.Risorsa.Cognome + " " + e.Risorsa.Nome : "" : e.Risorsa != null ? "<br/>Resource:  " + e.Risorsa.Cognome + " " + e.Risorsa.Nome : "",

                                                    e.Note != null ? "-- Special Instruction -- " : ""),
                                         DescrizioneCliente = e.Progetto.Cliente.DescrizioneCliente,
                                         Direttore = e.Progetto.Director,
                                         Titolo = e.Progetto.Titolo,
                                         Resource = System.Web.HttpContext.Current.Session["ViewType"] != null ?
                                                                System.Web.HttpContext.Current.Session["ViewType"].ToString() == "1" ?
                                                                e.idLaboratorio :
                                                                    System.Web.HttpContext.Current.Session["ViewType"].ToString() == "2" ?
                                                                    (e.idRisorsa.HasValue ? e.idRisorsa.Value : 0) :
                                                                        System.Web.HttpContext.Current.Session["ViewType"].ToString() == "3" ? e.idProgetto :
                                                                        e.idLaboratorio
                                                : e.idLaboratorio,
                                         color = e.Stato.Colore,
                                         Stato = e.idStato,
                                         idProgetto = e.idProgetto,
                                         idRisorsa = e.idRisorsa

                                     };
                        Events = events;

                        DataStartField = "datastart";
                        DataEndField = "dataend";
                        DataTextField = "Testo";
                        DataIdField = "id";
                        DataResourceField = "Resource";
                        BusinessBeginsHour = 9;
                        BusinessEndsHour = 23;
                        DataTagFields = "id, Testo, Resource";
                        break;
                }





            }

            protected override void OnCommand(CommandArgs e)
            {
                switch (e.Command)
                {
                    case "viewdeleted":
                        viewdeleted = ((bool)e.Data);
                        UpdateWithMessage("Loading, wait.....", CallBackUpdateType.Full);
                        break;
                    case "filter":
                        Update();
                        break;

                    case "refresh":
                        StartDate = new DateTime(((DateTime)e.Data).Year, ((DateTime)e.Data).Month, ((DateTime)e.Data).Day);
                        //UpdateWithMessage("Refreshed");
                        Update(CallBackUpdateType.Full);
                        break;
                    case "refreshall":
                        // StartDate = new DateTime(((DateTime)e.Data).Year, ((DateTime)e.Data).Month, ((DateTime)e.Data).Day);
                        //UpdateWithMessage("Refreshed");
                        Update(CallBackUpdateType.Full);
                        break;
                    case "next":
                        StartDate = StartDate.AddYears(1);
                        Days = Year.Days(StartDate);
                        Update(CallBackUpdateType.Full);
                        break;
                    case "previous":
                        StartDate = StartDate.AddYears(-1);
                        Days = Year.Days(StartDate);
                        Update(CallBackUpdateType.Full);
                        break;
                    case "this":
                        StartDate = Year.First(DateTime.Today);
                        Days = Year.Days(StartDate);
                        Update(CallBackUpdateType.Full);
                        break;
                    case "selected":
                        if (SelectedEvents.Count > 0)
                        {
                            DayPilot.Web.Mvc.Events.Common.EventInfo ei = SelectedEvents[0];
                            SelectedEvents.RemoveAt(0);
                            UpdateWithMessage("Event removed from selection: " + ei.Text, CallBackUpdateType.Full);
                        }

                        break;
                    case "delete":
                        string id = (string)e.Data["id"];
                        int delid = Convert.ToInt32((string)e.Data["id"]);
                        TimeLine tln = uow.TimeLines.Where(tl => tl.idTimeLine == delid).SingleOrDefault();
                        tln.Deleted = true;
                        //uow.TimeLines.Remove(tln);
                        uow.TimeLines.AddOrUpdate(tln);
                        uow.Commit();
                        UpdateWithMessage("Loading, wait.....", CallBackUpdateType.Full);
                        break;
                    case "navigate":


                        DateTime parsedate = new DateTime();


                        //bool dt = DateTime.TryParse(e.Data.ToString(), out parsedate);
                        //if (dt)
                        //{
                        StartDate = new DateTime(((DateTime)e.Data).Year, ((DateTime)e.Data).Month, ((DateTime)e.Data).Day);
                        //}
                        //else
                        //{
                        //    string dt1 = string.Format("{0}-{1}-{2}", e.Data.ToString().Substring(6, 4), e.Data.ToString().Substring(0, 2), e.Data.ToString().Substring(3, 2));
                        //    StartDate = DateTime.Parse(dt1);
                        //}

                        UpdateWithMessage("Loading, wait.....", CallBackUpdateType.Full);
                        //Update(CallBackUpdateType.Full);
                        break;
                    case "navigate_next":



                        parsedate = Convert.ToDateTime(e.Data.ToString().Split('T')[0]).AddDays(days);

                        StartDate = new DateTime(parsedate.Year, parsedate.Month, parsedate.Day);

                        UpdateWithMessage("Loading, wait.....", CallBackUpdateType.Full);
                        //Update(CallBackUpdateType.Full);
                        break;
                    case "navigate_to":


                        //Redirect("../../Scheduler/Index?Days="+e.Data.ToString());

                        parsedate = StartDate.AddDays(Convert.ToInt32(e.Data.ToString()));
                        DateTime start = StartDate;
                        DateTime end = StartDate.AddDays(Convert.ToInt32(e.Data.ToString()));

                        //Separators.Clear();
                        //Separators.Add(DateTime.Now, Color.Red);
                        //start, end, (string)ClientState["filter"]

                        var timelines = uow.TimeLines.Where(t => t.StartDate >= start && t.StartDate <= end).OrderBy(t => t.StartDate).ToList();
                        //var timelines = uow.TimeLines.Where(t => t.StartDate >= monday).ToList();
                        if ((string)ClientState["filter"] != null)
                        {
                            timelines = timelines.Where(t => t.Progetto.Titolo.Contains((string)ClientState["filter"])).ToList();
                        }

                        var events = from evs in timelines
                                     select new EventViewModel
                                     {
                                         id = evs.idTimeLine,
                                         datastart_str = evs.StartDate.ToShortDateString(),
                                         dataend_str = evs.EndDate.ToShortDateString(),
                                         Testo = string.Format("<span style=\"color:#FFF\">{0}<br/>{1} - {2}<br/>Direttore: {3}<br/>{4}<br/>{5}</span>", evs.Progetto.Cliente.DescrizioneCliente, evs.StartDate.ToShortTimeString(), evs.EndDate.ToShortTimeString(), evs.Progetto.Director, evs.Progetto.Titolo, evs.Note != null ? "-- Special Instruction -- " : ""),
                                         DescrizioneCliente = evs.Progetto.Cliente.DescrizioneCliente,
                                         Direttore = evs.Progetto.Director,
                                         Titolo = evs.Progetto.Titolo,
                                         Resource = evs.idLaboratorio,
                                         color = evs.Stato.Colore
                                     };

                        Events = events;

                        DataStartField = "datastart_str";
                        DataEndField = "dataend_str";
                        DataTextField = "Testo";
                        DataIdField = "id";
                        DataResourceField = "Resource";

                        DataTagFields = "id, Testo, Resource";

                        UpdateWithMessage("Loading, wait.....", CallBackUpdateType.None);
                        break;
                    case "edit":
                        id = (string)e.Data["id"];
                        //new EventManager(Controller).EventDelete(id);
                        Update(CallBackUpdateType.EventsOnly);
                        break;

                }
            }

            protected override void OnEventMenuClick(EventMenuClickArgs e)
            {
                int id = Convert.ToInt32(e.Id);
                switch (e.Command)
                {
                    case "Delete":
                        StartDate = e.Start;
                        TimeLine t = uow.TimeLines.Where(tl => tl.idTimeLine == id).SingleOrDefault();
                        uow.TimeLines.Remove(t);
                        uow.Commit();
                        Update(CallBackUpdateType.Full);
                        //UpdateWithMessage("Item deleted successfully");
                        break;

                }
            }



        }


        public DataTable GetSoundEngineers()
        {
            //ADO.Net
            SqlConnection cn = new SqlConnection((string)ConfigurationManager.AppSettings["ConnectionString"]);// DatabaseUtil.getConnection();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();

            SqlCommand cmd = new SqlCommand();
            cmd.Connection = cn;
            cmd.CommandType = CommandType.Text;


            cmd.CommandText = "select r.id, Upper(r.cognome + ' ' + r.nome) as Nominativo from risorsa r where r.soundengineer = 1 order by cognome,nome";//"and LOWER(r.cognome) like @cognome";


            //   cmd.Parameters.AddWithValue("@cognome", "%" + prefixText + "%");
            List<MyClass> result = new List<MyClass>();
            try
            {
                cn.Open();
                cmd.ExecuteNonQuery();
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(ds);
                return ds.Tables[0];




            }
            catch (Exception ex)
            {
                return null;
            }
            finally
            {
                cn.Close();
            }


        }




        public JsonResult GetLiveData()
        {
            List<Recordreader> result = new List<Recordreader>();
            List<DailyData> ddatas = new List<DailyData>();
            EDMSDbContext db = new EDMSDbContext();
            try
            {
                using (var context = new EDMSDbContext())
                {
                    var connection = context.Database.Connection;

                    connection.Open();
                    using (var command = connection.CreateCommand())
                    {
                        command.CommandText = @"select distinct 
                    r.id as idresource,
                    p.idScheduler,
                    p.titolo,
                    r.cognome as lastname,
                    r.nome as name,
                    t.giorno,DATEADD(hour,DatePart(hour,tt.inizio),DATEADD(minute,DatePart(minute,tt.inizio),t.giorno))					 
	                as fromdate,
	                DATEADD(hour,DatePart(hour,tt.fine),DATEADD(minute,DatePart(minute,tt.fine),t.giorno)) 					 
	                as todate ,
					tl.StartDate,
                    tl.EndDate,
					--DATEADD(hour,DatePart(hour,tt.inizio),DATEADD(minute,DatePart(minute,tt.inizio-30),t.giorno)),
                    coalesce(lab.Floor,0) as floor,
	                coalesce(lab.Descrizione,'') as studio,
	                p.titolo as progetto,
                    tl.idprogetto,
                    p.id,
                    p.idScheduler,
                    tl.Deleted,
                    tl.idTimeLine,
	                c.qualifica_enpals as ruolo,
                    case  when r.ProDubResource = 1 then 'Y' else 'N' end as IsProDub,
					coalesce((select top(1) Description from EDMS_SCHEDULER.dbo.Offices o where o.IdOffice=lab.IdOffice),'') as facility
                    from edms.dbo.cast c 
                    join edms.dbo.risorsa r on c.risorsa=r.id
                    left join edms.dbo.progetto p on p.id=c.progetto
                    left join edms.dbo.turno t on t.personaggio=c.personaggio
                    LEFT JOIN edms.dbo.tipo_turno TT ON TT.tipo_turno=T.numero_turno
                    left join edms_scheduler.dbo.progetti pp on (pp.idprogetto=p.idscheduler or pp.wo_number=p.codice)
                    left join edms_scheduler.dbo.Timelines tl on ( tl.idProgetto=pp.idProgetto 
                    and 
                    (tl.StartDate between  DATEADD(hour,DatePart(hour,tt.inizio),DATEADD(minute,DatePart(minute,tt.inizio-30),t.giorno))
                    and DATEADD(hour,DatePart(hour,tt.inizio),DATEADD(minute,DatePart(minute,tt.fine+30),t.giorno)))
                    and
                    (tl.EndDate between  DATEADD(hour,DatePart(hour,tt.fine),DATEADD(minute,DatePart(minute,tt.inizio-30),t.giorno))
                    and DATEADD(hour,DatePart(hour,tt.fine),DATEADD(minute,DatePart(minute,tt.fine+30),t.giorno)))

                    )
                    left join  EDMS_SCHEDULER.dbo.Laboratori lab on lab.idLaboratorio=tl.idLaboratorio
                   -- left join  EDMS_SCHEDULER.dbo.Offices o on lab.idoffice=o.idoffice
	                left join EDMS_SCHEDULER.dbo.Services s on s.IdService=lab.IdService
					--join  EDMS_SCHEDULER.dbo.Offices o on lab.idoffice=o.idoffice
                    where  
                    year(t.giorno)=year(getdate()) and
                    month(t.giorno)=month(getdate()) and
                    day(t.giorno)=day(getdate())
                    
                    order by r.cognome,r.nome
";
                        //command.Parameters.AddWithValue("@param", "myValue");
                        var reader = command.ExecuteReader();
                        var cols = new Dictionary<string, System.Type>();
                        for (int i = 0; i < reader.FieldCount; i++)
                        {
                            if (!cols.ContainsKey(reader.GetName(i)))
                            { cols.Add(reader.GetName(i), reader.GetFieldType(i)); }

                        }
                        while (reader.Read())
                        {
                            Recordreader rec = new Recordreader();
                            PropertyInfo[] properties = rec.GetType().GetProperties();
                            foreach (var col in cols)
                            {
                                foreach (var item in properties)
                                {
                                    if (col.Key == item.Name)
                                    {

                                        item.SetValue(rec, reader[col.Key] == null ? string.Empty : reader[col.Key]);
                                    }
                                }


                            }
                            result.Add(rec);


                        }
                    }
                }

                foreach (var item in result)
                {
                    DailyData df = new DailyData();
                    df.IdResource = item.idresource;
                    df.From = item.fromdate;
                    df.To = item.todate;
                    df.Name = item.name.ToUpper();
                    df.LastName = item.lastname.ToUpper();

                    df.Studio = item.studio;
                    df.floor = item.floor;
                    df.Titolo = item.titolo;
                    df.Ruolo = item.ruolo;
                    df.IsProDub = item.IsProDub == "Y";
                    df.Facility = item.facility;
                    //string firsthash = string.Format("{0}{1}", item.lastname, DateTime.Now.ToString("yyyyMMdd"));
                    // result.Resource;
                    //usare dopo
                    //string hash = Hash(firsthash + "GrcYYp3yRFdaRp55YZpNbG7k").Substring(0, 8);
                    //df.QRCode = hash;
                    //if (!ddatas.Any(x => x.Name + x.LastName == df.Name + df.LastName && x.From == df.From && x.To == df.To && x.Studio == df.Studio && x.Ruolo == df.Ruolo))
                    //{
                    //    if (!db.DailyData.Any(x => x.Name + x.LastName == df.Name + df.LastName && x.From == df.From && x.To == df.To && x.Studio == df.Studio && x.Ruolo == df.Ruolo))
                    //    {
                    //        ddatas.Add(df);
                    //    }

                    //}
                    ddatas.Add(df);
                }
            }
            catch (Exception ex)
            {


            }


            return Json(ddatas.Distinct().ToList());

        }
        public ActionResult DailyDubbingShifts()
        {
            Dictionary<string, List<DayInfoVM>> vm = new Dictionary<string, List<DayInfoVM>>();
            ////Dictionary<string, List<DayInfo>> vm = new Dictionary<string, List<DayInfo>>();
            //User user = uow.Utenti.Where(u => u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
            //Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();
            //var worders = uow.TimeLines.Where(t => !t.Deleted && t.StartDate.Year == DateTime.Now.Year && t.StartDate.Month == DateTime.Now.Month && t.StartDate.Day == DateTime.Now.Day);
            //if (office == null || office.Description.ToUpper().Contains("ROME"))
            //{

            //    ResourcesForDay infos = new ResourcesForDay();
            //    //Web.Resourcefordaytest.ResourcesForDay infos = new Resourcefordaytest.ResourcesForDay();
            //    var result = infos.GetData(DateTime.Now);

            //    var sections = result.GroupBy(x => x.datastart).ToList().ToDictionary(x => x.Key.ToString(), x => x.ToList());

            //    foreach (var key in sections.Keys)
            //    {
            //        vm.Add(key, sections[key].Select(x => new DayInfoVM()
            //        {
            //            ResourceName = x.ResourceName.ToUpper(),
            //            ResourceSurname = x.ResourceSurname.ToUpper(),
            //            prjtitle = x.prjtitle.ToUpper(),
            //            Director = getDirector(x.IdPrjScheduler),
            //            SoundEngineer = getShiftSoundEng(x.IdPrjScheduler, x.datastart, x.dataend),
            //            Room = getRoom(x.IdPrjScheduler, x.datastart, x.dataend),
            //            Lines = x.Lines,
            //            Isinternal = Isinternal(x.IdPrjScheduler, x.datastart, x.dataend)
            //        }).ToList());
            //    }
            //    //Dictionary<string,List<DayInfo> vm = new List<DayInfo>();


            //    // vm = sections.ToDictionary(x => x.Key.ToString(), x => x.ToList());

            //}
            //else
            //{
            //    Dictionary<string, List<ResourcesForDayMilan.DayInfo>> vmM = new Dictionary<string, List<ResourcesForDayMilan.DayInfo>>();
            //    ResourcesForDayMilan.ResourcesForDay infos = new ResourcesForDayMilan.ResourcesForDay();
            //    //Web.Resourcefordaytest.ResourcesForDay infos = new Resourcefordaytest.ResourcesForDay();
            //    var result = infos.GetData(DateTime.Now);

            //    var sections = result.GroupBy(x => x.datastart).ToList().ToDictionary(x => x.Key.ToString(), x => x.ToList());
            //    //Dictionary<string,List<DayInfo> vm = new List<DayInfo>();


            //    // vmM = sections.ToDictionary(x => x.Key.ToString(), x => x.ToList());
            //    foreach (var key in sections.Keys)
            //    {
            //        vm.Add(key, sections[key].Select(x => new DayInfoVM()
            //        {
            //            ResourceName = x.ResourceName,
            //            ResourceSurname = x.ResourceSurname,
            //            prjtitle = x.prjtitle,
            //            Director = getDirector(x.IdPrjScheduler),
            //            SoundEngineer = getShiftSoundEng(x.IdPrjScheduler, x.datastart, x.dataend),
            //            Room = getRoom(x.IdPrjScheduler, x.datastart, x.dataend),
            //            Lines = x.Lines,
            //            Isinternal = Isinternal(x.IdPrjScheduler, x.datastart, x.dataend),

            //        }).ToList());
            //    }

            //}


            return View(vm);


            //resourcefordaytest 
            ////ResourcesForDay r = new ResourcesForDay();

            //var list =  r.GetData(DateTime.Now).ToList();
            //var grouped = list.GroupBy(x => x.datastart);

        }

        private string getDirector(int idprj)
        {
            Progetto pj = uow.Progetti.Where(p => p.idProgetto == idprj).FirstOrDefault();
            return pj != null ? pj.Director.ToUpper() : string.Empty;
        }
        private string getShiftSoundEng(int idprj, DateTime datastart, DateTime dataend)
        {
            if (datastart.Hour == 9)
            {
                //if (dataend.Hour == 12 && dataend.Minute == 0)
                //{
                //    dataend.AddMinutes(30);

                //}
                //else
                //{
                //    DateTime dt = new DateTime(dataend.Year,dataend.Month,dataend.Day,13,30,0);
                //    dataend = new DateTime(dataend.Year, dataend.Month, dataend.Day, 13, 30, 0);
                //}
                DateTime dt = new DateTime(dataend.Year, dataend.Month, dataend.Day, 13, 30, 0);
                dataend = new DateTime(dataend.Year, dataend.Month, dataend.Day, 13, 30, 0);

            }
            DateTime overdate = dataend.AddHours(3);
            Risorsa r =
                uow.TimeLines.Where(t => t.idProgetto == idprj && t.StartDate >= datastart && (t.EndDate <= dataend || t.EndDate <= overdate) && !t.Deleted && !t.Laboratorio.Descrizione.Contains("MIX"))
                    .Select(t => t.Risorsa)
                    .FirstOrDefault();

            if (r != null)
            {
                return r.Cognome.ToUpper() + " " + r.Nome.ToUpper();
            }
            else
            {

                var worders = uow.TimeLines.Where(t => !t.Deleted && t.StartDate.Year == DateTime.Now.Year && t.StartDate.Month == DateTime.Now.Month && t.StartDate.Day == DateTime.Now.Day);

                var res = worders.Where(w => w.idProgetto == idprj && w.StartDate <= datastart && (w.EndDate <= dataend || w.EndDate <= overdate) && !w.Deleted && !w.Laboratorio.Descrizione.Contains("MIX")).Select(t => t.Risorsa)
                   .FirstOrDefault();
                if (res == null)
                {
                    DateTime allday = new DateTime(datastart.Year, datastart.Month, datastart.Day, 23, 59, 0);
                    var r1 = worders.Where(w => w.idProgetto == idprj && !w.Deleted && w.StartDate >= datastart && w.EndDate <= allday).Select(w => w.Risorsa).ToList().Where(x => x != null);
                    return r1 != null && r1.FirstOrDefault() != null ? r1.FirstOrDefault().Cognome.ToUpper() + " " + r1.FirstOrDefault().Nome.ToUpper() : string.Empty;

                }
                return res != null ? res.Cognome.ToUpper() + " " + res.Nome.ToUpper() : string.Empty;
            }
        }

        private bool Isinternal(int idprj, DateTime datastart, DateTime dataend)
        {
            var worders = uow.TimeLines.Where(t => !t.Deleted && t.StartDate.Year == DateTime.Now.Year && t.StartDate.Month == DateTime.Now.Month && t.StartDate.Day == DateTime.Now.Day);
            if (datastart.Hour == 9)
            {
                DateTime dt = new DateTime(dataend.Year, dataend.Month, dataend.Day, 13, 30, 0);
                dataend = new DateTime(dataend.Year, dataend.Month, dataend.Day, 13, 30, 0);

            }
            DateTime overdate = dataend.AddHours(3);
            Laboratorio l =
             uow.TimeLines.Where(t => t.idProgetto == idprj && t.StartDate >= datastart && (t.EndDate <= dataend || t.EndDate <= overdate) && !t.Deleted)
                    .Select(t => t.Laboratorio)
                    .FirstOrDefault();

            return l == null ? false : l.IsInternal;
        }
        private string getRoom(int idprj, DateTime datastart, DateTime dataend)
        {
            var worders = uow.TimeLines.Where(t => t.idProgetto == idprj && !t.Deleted && t.StartDate.Year == DateTime.Now.Year && t.StartDate.Month == DateTime.Now.Month && t.StartDate.Day == DateTime.Now.Day);
            if (datastart.Hour == 9)
            {
                DateTime dt = new DateTime(dataend.Year, dataend.Month, dataend.Day, 13, 30, 0);
                dataend = new DateTime(dataend.Year, dataend.Month, dataend.Day, 13, 30, 0);

            }
            DateTime overdate = dataend.AddHours(3);
            Laboratorio l =
             uow.TimeLines.Where(t => t.idProgetto == idprj && t.StartDate >= datastart && (t.EndDate <= dataend || t.EndDate <= overdate) && !t.Deleted && !t.Laboratorio.Descrizione.Contains("MIX"))
                    .Select(t => t.Laboratorio)
                    .FirstOrDefault();

            if (l != null)
            {
                return l.Descrizione.ToUpper();
            }
            else
            {


                var lab = worders.Where(w => w.idProgetto == idprj && w.StartDate <= datastart && (w.EndDate <= dataend || w.EndDate <= overdate) && !w.Deleted && !w.Laboratorio.Descrizione.Contains("MIX")).Select(t => t.Laboratorio)
                    .FirstOrDefault();
                if (lab == null)
                {
                    DateTime allday = new DateTime(datastart.Year, datastart.Month, datastart.Day, 23, 59, 0);
                    var t1 = worders.Where(w => w.idProgetto == idprj && !w.Deleted && w.StartDate >= datastart && w.EndDate <= allday).Select(w => w.Laboratorio.Descrizione).Count() == 1 ? worders.Where(w => w.idProgetto == idprj && !w.Deleted && w.StartDate >= datastart && w.EndDate <= allday).Select(w => w.Laboratorio.Descrizione).SingleOrDefault() : worders.Where(w => w.idProgetto == idprj && !w.Deleted && w.StartDate >= datastart && w.EndDate <= allday).Select(w => w.Laboratorio.Descrizione).FirstOrDefault();
                    return t1 != null ? t1.ToUpper() : string.Empty;

                }
                return lab != null ? lab.Descrizione : string.Empty;
            }
        }

    }


}



namespace EDMS_Scheduler.Web.Controllers
{
    public class DayInfoVM
    {
        public string ResourceName { get; set; }
        public string ResourceSurname { get; set; }
        public string prjtitle { get; set; }
        public int IdPrjScheduler { get; set; }
        public DateTime datastart { get; set; }
        public DateTime dataend { get; set; }

        public string Room { get; set; }
        public string Director { get; set; }

        public string SoundEngineer { get; set; }

        public int Lines { get; set; }

        public bool Isinternal { get; set; }
    }
}
