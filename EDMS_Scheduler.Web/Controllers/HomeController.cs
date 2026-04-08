using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Configuration;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Core;
using System.Data.Entity.Migrations;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using DayPilot.Web.Mvc.Events.Common;
using DayPilot.Web.Mvc.Events.Scheduler;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;
using System.Web.UI.WebControls;
using System.Drawing;
using System.IO;
using System.Drawing.Imaging;
using System.Globalization;
using System.Net.Mail;
using System.Text;
using System.Threading;
using DayPilot.Web.Mvc;
using DayPilot.Web.Ui.Enums;
using DayPilot.Web.Ui.Enums.Scheduler;
using DayPilot.Web.Ui.Events;
using DayPilot.Web.Ui.Events.Scheduler;
using EDMS_Scheduler.Web.Models;
using Web.Infrastructure;
using Newtonsoft.Json;

using CallBackUpdateType = DayPilot.Web.Mvc.Enums.CallBackUpdateType;
using DayPilotScheduler = DayPilot.Web.Mvc.DayPilotScheduler;
using Resource = DayPilot.Web.Mvc.Resource;
using ResourceCollection = DayPilot.Web.Mvc.ResourceCollection;
using TimeHeader = DayPilot.Web.Ui.TimeHeader;
using Year = DayPilot.Web.Mvc.Utils.Year;
//using EDMS_Scheduler.Web.Resourcefordaytest;
using System.ComponentModel;
//using EDMS_Scheduler.Web.retrievewoinfodemo;
using EDMS_Scheduler.Web.ResourcesForDayRome;
using DayPilot.Web.Mvc.Enums;
using DayPilot.Web.Mvc.Data;
using EDMS_Scheduler.Web.Infrastructure;

using EDMS_Scheduler.Web.Infrastructure.DataTableAjax;
using System.Linq.Expressions;
//using GleamTech.Util;
using System.Windows.Media.Animation;
using OfficeOpenXml.FormulaParsing.Excel.Functions.DateTime;
namespace EDMS_Scheduler.Web.Controllers
{

    [Authorize]
    public class HomeController : Controller
    {
        public static DateTime s_date;
        public static DateTime e_date;
        public static string stdate = null;
        private static ResourceCollection resultres;
        private IEDMSUnitOfWork uow;
        private static bool viewdeleted = false;
        private static bool ShowWends = false;
        public static int? _idWO;
        public HomeController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }
        public ActionResult Index(string ViewType, int? Idproject = null, bool landing = false, bool usecookies = true, string Days = "1", bool viewdel = false, bool ShowWeekends = true)
        {
            string cookiezoomHfrom = null;
            string cookiezoomHto = null;
            int? cookiesdays = null;
            ShowWends = ShowWeekends;
            viewdeleted = viewdel;
            //int days = Request.QueryString["Days"] != null && !string.IsNullOrEmpty(Request.QueryString["Days"]) && (usecookies == false) ? 
            //    Convert.ToInt32(Request.QueryString["Days"]) : cookiesdays != null ? Convert.ToInt32(cookiesdays) : 7;
            //if (Request.QueryString["Days"] == null)
            //{
            //    Days = days.ToString();
            //}

            string cookiezoomHfromStudio = Request.Cookies["PzoomHfrom"] != null ? (Request.Cookies["PzoomHfrom"].Value != "" ? Request.Cookies["PzoomHfrom"].Value : "") : null;
            string cookiezoomHtoStudio = Request.Cookies["PzoomHto"] != null ? (Request.Cookies["PzoomHto"].Value != "" ? Request.Cookies["PzoomHto"].Value : "") : null;
            int cookiesdaysStudio = Request.Cookies["PDays"] != null ? Convert.ToInt32(Request.Cookies["PDays"].Value.Replace("%2C", ",")) : 1;
            cookiezoomHfrom = cookiezoomHfromStudio;
            cookiezoomHto = cookiezoomHtoStudio;
            cookiesdays = cookiesdaysStudio;
            TempData["ViewType"] = ViewType;
            Session["ViewType"] = ViewType;


            string Roomlist = Request.Cookies["Listofrooms"] != null ? (Request.Cookies["Listofrooms"].Value != "" ? Request.Cookies["Listofrooms"].Value : "") : null; // null;
            ViewBag.coockierooms = Roomlist;
            ViewBag.Labmenu = uow.Laboratori.Where(l => l.isActive && l.IdParent.HasValue).ToList();
            var mytest = uow.Laboratori.Where(l => l.isActive && l.IdParent > 0).ToList();
            var services = uow.Service.Where(x=>!x.Description.Contains("EXTERNAL")).ToList();
            ViewBag.Services = services;
            SelectList Servlist = new SelectList(services, "IdService", "Description");
            ViewBag.ServicesList = Servlist;
            Dictionary<int, string> ViewsDic = new Dictionary<int, string>();
            ViewsDic.Add(1, "Room");
            ViewsDic.Add(2, "Resource");
            ViewsDic.Add(3, "Project");
            resultres = new ResourceCollection();
            User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
            Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();
            Session["ViewType"] = ViewType;
            Session["ViewType"] = null;
            Session["Idproject"] = Idproject;
            usecookies = Request.QueryString["usecookies"] != null ? Convert.ToBoolean(Request.QueryString["usecookies"]) : true;

            string cookiesidlab = Request.Cookies["PLabs"] != null ? Request.Cookies["PLabs"].Value.Replace("%2C", ",") : null;

            if (Request.QueryString["IdLabs"] != null && usecookies == false)
            {
                ViewBag.labsarray = Request.QueryString["IdLabs"].ToString();
            }
            else if (cookiesidlab != null)
            {
                ViewBag.labsarray = cookiesidlab;
            }
            ViewType = string.IsNullOrEmpty(ViewType) ? "1" : ViewType;
            ViewBag.ViewType = ViewType;
            if (ViewType != null)
            {

                switch (ViewType)
                {
                    case "1":
                        List<Laboratorio> laboratori = office == null ? uow.Laboratori.Where(l => l.isActive && l.IdParent == null).OrderBy(l => l.Position).ToList() :
                            uow.Laboratori.Where(l => l.isActive && l.IdOffice == user.IdOffice).OrderBy(l => l.Position).ToList();
                        foreach (Laboratorio l in laboratori)
                        {

                            var children = uow.Laboratori.Where(l1 => l1.IdParent == l.idLaboratorio).ToList();
                            ResourceCollection rc = new ResourceCollection();
                            foreach (var lc in children)
                            {
                                rc.Add(new Resource()
                                {
                                    Name = lc.Descrizione,
                                    Id = lc.idLaboratorio.ToString()
                                });
                            }

                            resultres.Add(new Resource
                            {
                                Name = l.Descrizione,
                                Id = l.idLaboratorio.ToString(),
                                Children = rc

                            });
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
                        DateTime dtstart = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);
                        DateTime dtend = dtstart.AddDays(1);
                        var test = uow.Progetti.Where(p => p.TimeLines.Any(t => t.StartDate >= dtstart && t.StartDate < dtend && !t.Deleted)).OrderBy(x => x.Titolo);//.ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();
                        List<Progetto> projects = Idproject != null ? uow.Progetti.Where(x => x.idProgetto == Idproject).ToList() :
                            uow.Progetti.Where(p => p.TimeLines.Any(t => t.StartDate >= dtstart && t.StartDate < dtend && !t.Deleted)).OrderBy(x => x.Titolo).ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();

                        foreach (Progetto l in projects)
                        {
                            resultres.Add(new Resource { Name = l.Titolo, Id = l.idProgetto.ToString() });
                        }

                        break;
                    default: // Studio
                        //string cookiezoomHfromStudio = Request.Cookies["PzoomHfrom"] != null ? (Request.Cookies["PzoomHfrom"].Value != "" ? Request.Cookies["PzoomHfrom"].Value : "") : null;
                        //string cookiezoomHtoStudio = Request.Cookies["PzoomHto"] != null ? (Request.Cookies["PzoomHto"].Value != "" ? Request.Cookies["PzoomHto"].Value : "") : null;
                        //int cookiesdaysStudio = Request.Cookies["PDays"] != null ? Convert.ToInt32(Request.Cookies["PDays"].Value.Replace("%2C", ",")) : 1;
                        //cookiezoomHfrom = cookiezoomHfromStudio;
                        //cookiezoomHto = cookiezoomHtoStudio;
                        //cookiesdays = cookiesdaysStudio;

                        break;

                }
            }
            else
            {
                //string cookiezoomHfromStudio = Request.Cookies["PzoomHfrom"] != null ? (Request.Cookies["PzoomHfrom"].Value != "" ? Request.Cookies["PzoomHfrom"].Value : "") : null;
                //string cookiezoomHtoStudio = Request.Cookies["PzoomHto"] != null ? (Request.Cookies["PzoomHto"].Value != "" ? Request.Cookies["PzoomHto"].Value : "") : null;
                //int cookiesdaysStudio = Request.Cookies["PDays"] != null ? Convert.ToInt32(Request.Cookies["PDays"].Value.Replace("%2C", ",")) : 1;
                //cookiezoomHfrom = cookiezoomHfromStudio;
                //cookiezoomHto = cookiezoomHtoStudio;
                //cookiesdays = cookiesdaysStudio;
                //   List<Laboratorio> laboratori = uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList();
                List<Laboratorio> laboratori = office == null ? uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList() : uow.Laboratori.Where(l => l.isActive && l.IdOffice == user.IdOffice).OrderBy(l => l.Position).ToList();
                foreach (Laboratorio l in laboratori)
                {
                    resultres.Add(new Resource { Name = l.Descrizione, Id = l.idLaboratorio.ToString() });
                }
                ViewBag.ListaLabs = laboratori;

            }
            if (Request.QueryString["IdLabs"] != null && usecookies == false)
            {
                ViewBag.labsarray = Request.QueryString["IdLabs"].ToString();
            }
            else if (cookiesidlab != null)
            {
                ViewBag.labsarray = cookiesidlab;
            }
            if (Request.QueryString["IdLabsEditor"] != null && usecookies == false)
            {
                ViewBag.labsEditorArray = Request.QueryString["IdLabsEditor"].ToString();
            }
            //else if (cookiesidlabEditor != null)
            //{
            //    ViewBag.labsEditorArray = cookiesidlabEditor;
            //}
            //if (Request.QueryString["IdLabsSeng"] != null && usecookies == false)
            //{
            //    ViewBag.labsSengArray = Request.QueryString["IdLabsSeng"].ToString();
            //}
            //else if (cookiesidlabSeng != null)
            //{
            //    ViewBag.labsSengArray = cookiesidlabSeng;
            //}
            stdate = null;
            if (Request.QueryString["startdate"] != null)
            {
                stdate = Request.QueryString["startdate"].ToString();
            }
            // ResourceCollection listares = new ResourceCollection();
            ViewBag.Litarisorse = resultres;
            //Session["Litarisorse"] = resultres;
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
            int days = Request.QueryString["Days"] != null && !string.IsNullOrEmpty(Request.QueryString["Days"]) && (usecookies == false) ? Convert.ToInt32(Request.QueryString["Days"]) : cookiesdays != null ? Convert.ToInt32(cookiesdays) : 7;
            if (Request.QueryString["Days"] == null)
            {
                Days = days.ToString();
                //Request.QueryString.Add("Days", days.ToString());
            }
            SelectList Zooms = new SelectList(zooms, "IdZoom", "Descrizione", Convert.ToInt32(days));
            ViewBag.ZoomTo = Zooms;
            ViewBag.Days = days;

            SelectList Views = new SelectList(ViewsDic.ToList().Select(x => new { IdView = x.Key, Descrizione = x.Value }), "IdView", "Descrizione");
            ViewBag.Views = Views;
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
            //ViewBag.CellDuration =  days == 1 ? 15 : days < 6 ? 60 : ((23 - 8) % 3) == 0 ? 60 : 60;
            ViewBag.CellDuration = days == 1 ? 30 : days < 5 ? 60 : days < 8 ? 90 : 180;
            return View();
        }


        public ActionResult IndexPrev(string DateSearch)
        {
            var services = uow.Service.ToList();
            ViewBag.Services = services;

            SelectList Servlist = new SelectList(services, "IdService", "Description");
            ViewBag.ServicesList = Servlist;
            List<Laboratorio> laboratori = uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList();

            ResourceCollection listares = new ResourceCollection();
            foreach (Laboratorio l in laboratori)
            {
                listares.Add(new Resource { Name = l.Descrizione, Id = l.idLaboratorio.ToString() });
            }
            ViewBag.ListaLabs = laboratori;
            //  Session["Litarisorse"] = listares;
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

            SelectList Zooms = new SelectList(zooms, "IdZoom", "Descrizione");
            ViewBag.ZoomTo = Zooms;

            return View();
        }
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

            User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();

            var quaryBase = user.IdOffice == 0 ? from p in uow.Progetti
                                                 where p.Titolo.Contains(query) && p.IsActive
                                                 select new { Id = p.idProgetto, Description = p.Titolo } :
                            from p in uow.Progetti
                            where p.Titolo.Contains(query) && p.IsActive && p.IdOffice == user.IdOffice
                            select new { Id = p.idProgetto, Description = p.Titolo };

            var response = quaryBase.Select(r => new
            {
                Name = r.Description,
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

        public ActionResult GetResourcesList(string query)
        {
            var response =
                uow.Risorse.Where(r => r.Cognome.Contains(query) || r.Nome.Contains(query))
                    .Select(r => new Autocomplete()
                    {
                        Name = r.Cognome + " " + r.Nome,
                        Id = r.idRisorsa
                    });



            return Json(response, JsonRequestBehavior.AllowGet);

        }
        public ActionResult GetCreateResourcesList(string query)
        {
            var response =
                uow.Risorse.Where(r => r.Cognome.Contains(query) || r.Nome.Contains(query))
                    .Select(r => new
                    {
                        Name = r.Cognome + " " + r.Nome,
                        ID = r.idRisorsa
                    });


            return Json(response, JsonRequestBehavior.AllowGet);

        }
        public ActionResult GetUsersList(string query)
        {
            User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();

            if (user.IdOffice == 0)
            {
                var response =
                               uow.Utenti.Where(r => r.Attivo && (r.Cognome.Contains(query) || r.Nome.Contains(query)))
                                   .Select(r => new Autocomplete()
                                   {
                                       Name = r.Cognome.Substring(0, 1).ToUpper() + r.Cognome.Substring(1, r.Cognome.Length - 1) + " " + r.Nome.Substring(0, 1).ToUpper() + r.Nome.Substring(1, r.Nome.Length - 1),
                                       Id = r.IdUtente
                                   });



                return Json(response, JsonRequestBehavior.AllowGet);
            }
            else
            {
                var response =
               uow.Utenti.Where(r => r.Attivo && (r.Cognome.Contains(query) || r.Nome.Contains(query)) && r.IdOffice == user.IdOffice)
                   .Select(r => new Autocomplete()
                   {
                       Name = r.Cognome + " " + r.Nome,
                       Id = r.IdUtente
                   });



                return Json(response, JsonRequestBehavior.AllowGet);
            }
            //   Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();

        }

        public ActionResult GetTitles(string query)
        {
            User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
            // Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();

            List<Autocomplete> people = new List<Autocomplete>();
            try
            {
                var results = user.IdOffice == 0 || 1 == 1 ? (from p in uow.Progetti
                                                              where (p.Titolo).Contains(query) && p.idStato != (int)StatusEnum.CLOSED && p.IsActive
                                                              orderby p.Titolo
                                                              select p).ToList() :
                                (from p in uow.Progetti
                                 where (p.Titolo).Contains(query) && p.idStato != (int)StatusEnum.CLOSED && p.IdOffice == user.IdOffice && p.IsActive
                                 orderby p.Titolo
                                 select p).ToList();

                var result = results.OrderByDescending(p => p.idProgetto).Take(20).Select(r => new
                {


                    Name =
                        string.Format("{0}",
                            user.IdOffice != 0
                                ? r.Office != null ? r.Office.Description + " - " + r.Titolo : r.Titolo
                                : r.Titolo),
                    ID = r.idProgetto,
                    Director = r.Director,

                    Client = r.Cliente.DescrizioneCliente,
                    IdClient = r.idClient




                });

                return Json(result, JsonRequestBehavior.AllowGet);
            }
            catch (EntityCommandExecutionException eceex)
            {
                if (eceex.InnerException != null)
                {
                    throw eceex.InnerException;
                }
                throw;
            }
            catch
            {
                throw;
            }


        }
        public ActionResult GetTitleList(string query)
        {
            return Json(_GetTitles(query), JsonRequestBehavior.AllowGet);
        }

        private List<Autocomplete> _GetTitles(string query)
        {
            User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
            // Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();

            List<Autocomplete> people = new List<Autocomplete>();
            try
            {
                var results = user.IdOffice == 0 ? (from p in uow.Progetti
                                                    where (p.Titolo).Contains(query) && p.idStato != (int)StatusEnum.CLOSED && p.IsActive
                                                    orderby p.Titolo
                                                    select p).ToList() :
                                (from p in uow.Progetti
                                 where (p.Titolo).Contains(query) && p.idStato != (int)StatusEnum.CLOSED && p.IdOffice == user.IdOffice && p.IsActive
                                 orderby p.Titolo
                                 select p).ToList();
                var test = user.IdOffice == 0 ? (from p in uow.Progetti
                                                 where (p.Titolo).Contains(query) && p.IsActive
                                                 orderby p.Titolo
                                                 select p).ToList() :
                                (from p in uow.Progetti
                                 where (p.Titolo).Contains(query) && p.IdOffice == user.IdOffice && p.IsActive
                                 orderby p.Titolo
                                 select p).ToList();
                foreach (var r in results.OrderByDescending(p => p.idProgetto).Take(20))
                {
                    // create objects
                    Autocomplete person = new Autocomplete();

                    person.Name = string.Format("{0}", user.IdOffice != 0 ? r.Office != null ? r.Office.Description + " - " + r.Titolo : r.Titolo : r.Titolo);
                    person.Id = r.idProgetto;

                    people.Add(person);
                }

            }
            catch (EntityCommandExecutionException eceex)
            {
                if (eceex.InnerException != null)
                {
                    throw eceex.InnerException;
                }
                throw;
            }
            catch
            {
                throw;
            }
            return people;
        }


        public JsonResult GetEventsSoundEngineer(int idrisorsa, DateTime? datetime)
        {
            //CultureInfo ci = new System.Globalization.CultureInfo("it-IT");
            //ci.DateTimeFormat.LongTimePattern = "HH:mm";
            //Thread.CurrentThread.CurrentCulture = ci;
            DateTime date = datetime != null ? DateTime.ParseExact(datetime.Value.ToShortDateString(), "dd/MM/yyyy", null) : DateTime.Now;//datetime.Value: DateTime.Now;// DateTime.ParseExact(data, "dd/MM/yyyy", null);
            //DateTime date = Convert.ToDateTime(data);//DateTime.Now);
            var firstDayOfMonth = new DateTime(date.Year, date.Month, 1);
            var lastDayOfMonth = firstDayOfMonth.AddMonths(1).AddDays(-1);
            Risorsa risorsa = uow.Risorse.Where(x => x.idRisorsa == idrisorsa).SingleOrDefault();
            var eventListq = from e in uow.TimeLines
                             where e.idRisorsa == risorsa.idRisorsa && (e.StartDate >= firstDayOfMonth && e.EndDate <= lastDayOfMonth && !e.Deleted)

                             select new
                             {
                                 id = e.idTimeLine,
                                 title = e.Progetto.Titolo,
                                 start = e.StartDate,
                                 end = e.EndDate,
                                 allDay = false
                             };
            //List<DiaryEvent> eventList = new List<DiaryEvent>();
            var holidays = from h in uow.Holidays
                           where h.idSoundEngineer == risorsa.idRisorsa && (h.StartDate >= firstDayOfMonth && h.EndDate <= lastDayOfMonth)
                           select new
                           {
                               id = h.idHoliday,
                               title = "Holiday",
                               start = h.StartDate,
                               end = h.EndDate,
                               allDay = false
                           };
            //var result = eventListq.Union(holidays);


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
            var rows = eventListq.Union(holidays).ToArray();
            return Json(rows, JsonRequestBehavior.AllowGet);
        }
        public JsonResult SetSource(Model.TransferDetails detail)
        {
            //     public string path { get; set; }
            //public string source { get; set; }
            return Json("");
        }

        public JsonResult ChangeStatus(int stateId, bool setAll, int period, int idLab, int WOId)
        {
            DateTime start = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 0, 0, 59);
            DateTime end = setAll ? start.AddDays(period) : start;
            end = new DateTime(end.Year, end.Month, end.Day, 23, 59, 59);
            List<TimeLine> timeLines = new List<TimeLine>();
            if (WOId > 0)
            {
                timeLines = uow.TimeLines.Where(t => t.idTimeLine == WOId).ToList();
            }
            else
            {
                timeLines = uow.TimeLines.Where(t => t.StartDate >= start && t.StartDate <= end && t.idLaboratorio == idLab)
                      .OrderBy(t => t.StartDate)
                      .ToList();
            }
            try
            {
                foreach (var timeline in timeLines)
                {
                    timeline.idStato = stateId;
                    uow.TimeLines.AddOrUpdate(timeline);

                }
                uow.Commit();

            }
            catch (Exception ex)
            {
                Message m = new Message()
                {
                    color = "Red",
                    message = "Error on UPDATE."
                };
                return Json(m);

            }
            Message m1 = new Message()
            {
                color = "Green",
                message = "Event UPDATE successfully."
            };


            return Json(m1);
        }

        public ActionResult FillDivClone(int idevento)
        {
            TimeLine tl = uow.TimeLines.Where(x => x.idTimeLine == idevento).FirstOrDefault();
            //   List<Laboratorio> laboratori = uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList();
            User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
            Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();
            //List<Laboratorio> laboratori = office == null ? uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList() : 
            //    uow.Laboratori.Where(l => l.isActive && l.IdOffice == user.IdOffice && l.IdParent.HasValue).OrderBy(l => l.Position).ToList();
            var laboratori = uow.Laboratori.Where(x => x.isActive && x.IdParent.HasValue && x.IdService == tl.Laboratorio.IdService && x.IdOffice == tl.Laboratorio.IdOffice).ToList();
            //ResourceCollection listares = new ResourceCollection();
            //foreach (Laboratorio l in laboratori)
            //{
            //    listares.Add(new Resource { Name = l.Descrizione, Id = l.idLaboratorio.ToString() });
            //}
            ViewBag.ListaLabs = laboratori;
            ViewBag.IdEvento = idevento;
            return View();
        }
        public JsonResult Clone(string labs, string dates, int idTimeline)
        {
            CultureInfo ci = new System.Globalization.CultureInfo("it-IT");
            ci.DateTimeFormat.LongTimePattern = "HH:mm";
            Thread.CurrentThread.CurrentCulture = ci;

            Message m = new Message()
            {
                color = "Green",
                message = "Event UPDATE successfully."
            };
            List<Message> result = new List<Message>();
            TimeLine tl = uow.TimeLines.Where(x => x.idTimeLine == idTimeline).SingleOrDefault();
            List<int> laboratories = new List<int>();
            List<DateTime> startdates = new List<DateTime>();
            List<DateTime> enddates = new List<DateTime>();
            foreach (var l in labs.Split(','))
            {
                laboratories.Add(Convert.ToInt32(l));

            }
            foreach (string dt in dates.Replace(", ", ",").Split(','))
            {
                DateTime appodt = Convert.ToDateTime(dt);
                startdates.Add(new DateTime(appodt.Year, appodt.Month, appodt.Day, 9, 0, 0));
                enddates.Add(new DateTime(appodt.Year, appodt.Month, appodt.Day, 23, 59, 59));
            }
            DateTime stdt = startdates[0];
            DateTime enddt = enddates[enddates.Count - 1];
            var busy = uow.TimeLines.Where(x => laboratories.Contains(x.idLaboratorio) && x.StartDate >= stdt && x.EndDate <= enddt && !x.Deleted).ToList();// && startdates.Contains(x.StartDate) && enddates.Contains(x.EndDate));
            List<TimeLine> busytl = new List<TimeLine>();
            foreach (TimeLine t in busy.ToList())
            {
                foreach (DateTime d in startdates)
                {
                    if (t.StartDate == d)
                    {
                        result.Add(new Message()
                        {
                            color = "Red",
                            message = string.Format("Warning Laboratory {0} is busy on date {1} from {2} to {3}", t.Laboratorio.Descrizione, t.StartDate.ToShortDateString(), t.StartDate.ToShortTimeString(), t.EndDate.ToShortTimeString())

                        });
                    }
                }

            }
            //if (result.Count() == 0)
            //{
            try
            {
                User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();

                foreach (int lab in laboratories)
                {
                    Laboratorio laboratorio = uow.Laboratori.Where(x => x.idLaboratorio == lab).SingleOrDefault();
                    foreach (DateTime d in startdates)
                    {

                        TimeLine newt = new TimeLine()
                        {
                            Continuous = false,
                            EndDate = d.AddHours(3),
                            StartDate = d,
                            idLaboratorio = lab,
                            idProgetto = tl.idProgetto,
                            idRisorsa = tl.idRisorsa,
                            idStato = tl.idStato,
                            Deleted = false,
                            IdUser = user.IdUtente

                        };
                        uow.TimeLines.AddOrUpdate(newt);
                        result.Add(new Message()
                        {
                            color = "Green",
                            message = string.Format("Event CREATED for Laboratory {0}  on date {1} from {2} to {3}", laboratorio.Descrizione, newt.StartDate.ToShortDateString(), newt.StartDate.ToShortTimeString(), newt.EndDate.ToShortTimeString())

                        });
                    }
                }
                uow.Commit();

            }
            catch (Exception ex)
            {
                result.Add(new Message()
                {
                    color = "Red",
                    message = "Error on creation"

                });
                Logger.Instance.Error($"{System.Web.HttpContext.Current.Request.Url} {ex.Message}");
            }



            //}
            return Json(result);
        }
        public bool soundEngineerBusy(int? idrisorsa, string datastart, string dataend, int? idWO)
        {

            if (idrisorsa == null)
            {
                return false;
            }
            //DateTime dtst = new DateTime(Convert.ToInt32(datastart.Split(' ')[0].Split('/')[2]), Convert.ToInt32(datastart.Split(' ')[0].Split('/')[1]), Convert.ToInt32(datastart.Split(' ')[0].Split('/')[0]));
            //DateTime dtend = new DateTime(Convert.ToInt32(dataend.Split(' ')[0].Split('/')[2]), Convert.ToInt32(dataend.Split(' ')[0].Split('/')[1]), Convert.ToInt32(dataend.Split(' ')[0].Split('/')[0]));

            DateTime dtst = DateTime.ParseExact(datastart.Split(' ')[0], "dd/MM/yyyy", null);
            DateTime dtend = DateTime.ParseExact(dataend.Split(' ')[0], "dd/MM/yyyy", null);
            if (datastart.Split(' ').Length > 1)
            {
                int hh = Convert.ToInt32(datastart.Split(' ')[1].Split(':')[0]);
                int mm = Convert.ToInt32(datastart.Split(' ')[1].Split(':')[1]);
                dtst = dtst.AddHours(hh).AddMinutes(mm);
                hh = Convert.ToInt32(dataend.Split(' ')[1].Split(':')[0]);
                mm = Convert.ToInt32(dataend.Split(' ')[1].Split(':')[1]);
                dtend = dtend.AddHours(hh).AddMinutes(mm);
            }
            else
            {
                dtend = dtend.AddHours(23).AddMinutes(59);
            }
            //DateTime date = Convert.ToDateTime(data);//DateTime.Now);
            //var firstDayOfMonth = new DateTime(date.Year, date.Month, 1);
            //var lastDayOfMonth = firstDayOfMonth.AddMonths(1).AddDays(-1);
            var timeline =
                uow.TimeLines.Where(x => x.Risorsa.idRisorsa == idrisorsa && (x.StartDate >= dtst && x.EndDate <= dtend && !x.Deleted));
            if (idWO != null)
            {
                timeline = timeline.Where(x => x.idTimeLine != idWO);

            }
            var holidays = uow.Holidays.Any(x => x.Risorsa.idRisorsa == idrisorsa && (x.StartDate >= dtst && x.EndDate <= dtend));

            if (timeline.Count() > 0)
            {
                return true;
            }
            if (holidays)
            {
                return true;
            }
            return false;
        }
        public bool soundEngineerBusy2(int? idrisorsa, string datastart, string dataend, int? idWO)
        {

            if (idrisorsa == null)
            {
                return false;
            }
            //DateTime dtst = new DateTime(Convert.ToInt32(datastart.Split(' ')[0].Split('/')[2]), Convert.ToInt32(datastart.Split(' ')[0].Split('/')[1]), Convert.ToInt32(datastart.Split(' ')[0].Split('/')[0]));
            //DateTime dtend = new DateTime(Convert.ToInt32(dataend.Split(' ')[0].Split('/')[2]), Convert.ToInt32(dataend.Split(' ')[0].Split('/')[1]), Convert.ToInt32(dataend.Split(' ')[0].Split('/')[0]));

            DateTime dtst = DateTime.ParseExact(datastart.Split(' ')[0], "dd/MM/yyyy", null);
            DateTime dtend = DateTime.ParseExact(dataend.Split(' ')[0], "dd/MM/yyyy", null);
            if (datastart.Split(' ').Length > 1)
            {
                int hh = Convert.ToInt32(datastart.Split(' ')[1].Split(':')[0]);
                int mm = Convert.ToInt32(datastart.Split(' ')[1].Split(':')[1]);
                dtst = dtst.AddHours(hh).AddMinutes(mm);
                hh = Convert.ToInt32(dataend.Split(' ')[1].Split(':')[0]);
                mm = Convert.ToInt32(dataend.Split(' ')[1].Split(':')[1]);
                dtend = dtend.AddHours(hh).AddMinutes(mm);
            }

            //DateTime date = Convert.ToDateTime(data);//DateTime.Now);
            //var firstDayOfMonth = new DateTime(date.Year, date.Month, 1);
            //var lastDayOfMonth = firstDayOfMonth.AddMonths(1).AddDays(-1);
            if (idrisorsa != null)
            {
                var timeline =
                  uow.TimeLines.Where(x => x.Risorsa.idRisorsa == idrisorsa && (x.StartDate >= dtst && x.EndDate <= dtend && !x.Deleted));
                if (idWO != null)
                {
                    timeline = timeline.Where(x => x.idTimeLine != idWO);

                }
                var holidays = uow.Holidays.Any(x => x.Risorsa.idRisorsa == idrisorsa && (x.StartDate >= dtst && x.EndDate <= dtend));

                if (timeline.Count() > 0)
                {
                    return true;
                }
                if (holidays)
                {
                    return true;
                }

            }
            //if (idrisorsa2 != null)
            //{
            //    var timeline =
            //      uow.TimeLines.Where(x => x.Risorsa.idRisorsa == idrisorsa2 && (x.StartDate >= dtst && x.EndDate <= dtend));
            //    if (idWO != null)
            //    {
            //        timeline = timeline.Where(x => x.idTimeLine != idWO);

            //    }
            //    var holidays = uow.Holidays.Any(x => x.Risorsa.idRisorsa == idrisorsa2 && (x.StartDate >= dtst && x.EndDate <= dtend));

            //    if (timeline.Count() > 0)
            //    {
            //        return true;
            //    }
            //    if (holidays)
            //    {
            //        return true;
            //    }

            //}
            return false;
        }
        private DateTime ConvertFromUnixTimestamp(double timestamp)
        {
            var origin = new DateTime(1970, 1, 1, 0, 0, 0, 0);
            return origin.AddSeconds(timestamp);
        }
        [Authorize(Roles = "SuperUser,Administrator,Client Manager")]
        public ActionResult Create(string dtstart, string timestart, string dtend, string timeend, string resource)
        {
            System.Globalization.CultureInfo cultureinfo =
       new System.Globalization.CultureInfo("it-IT");

            //double appo = Convert.ToDouble(timestart.Split(':')[0]);
            //dtst.AddHours(appo);
            //dtst.AddMinutes(Convert.ToDouble(timestart.Split(':')[1]));
            //dtnd.AddHours(Convert.ToDouble(timeend.Split(':')[0]));
            //dtnd.AddMinutes(Convert.ToDouble(timeend.Split(':')[1]));

            //EventViewModel events = new EventViewModel
            //{

            //    datastart = Convert.ToDateTime(dtst.ToString(), System.Globalization.CultureInfo.GetCultureInfo("it-IT").DateTimeFormat), //DateTime.Parse(dtst.ToString(), cultureinfo),
            //    dataend = Convert.ToDateTime(dtnd.ToString(), System.Globalization.CultureInfo.GetCultureInfo("it-IT").DateTimeFormat), //dtnd,// DateTime.Parse(dtnd.AddHours(3).ToString(), cultureinfo),
            //    //start.AddHours(3),

            //    Resource = Convert.ToInt32(resource)

            //};
            CultureInfo ci = new System.Globalization.CultureInfo("it-IT");
            ci.DateTimeFormat.LongTimePattern = "HH:mm";
            Thread.CurrentThread.CurrentCulture = ci;
            DateTime dtst = Convert.ToDateTime(dtstart + " " + timestart);
            DateTime dtnd = Convert.ToDateTime(dtend + " " + timeend);
            EventViewModel events = new EventViewModel();
            events.datastart = dtst;// Convert.ToDateTime(dtst.ToString());
            events.dataend = dtnd;// Convert.ToDateTime(dtnd.ToString());


            events.Resource = Convert.ToInt32(resource);
            var format = "dd/MM/yyyy hh:mm:ss tt";
            //EventViewModel events = new EventViewModel
            //{

            //    datastart =  DateTime.ParseExact(dtstart.ToString(), "dd MMM yyyy HH\\:mm", new CultureInfo("it-IT")),
            //    dataend = DateTime.ParseExact(dtnd.ToString(), "dd MMM yyyy HH\\:mm", new CultureInfo("it-IT")),
            //   // dataend = DateTime.ParseExact(dtnd.ToString(), format, System.Globalization.CultureInfo.GetCultureInfo("it-IT")),
            //    //start.AddHours(3),

            //    Resource = Convert.ToInt32(resource)

            //};
            var colors = from stato in uow.Stati.Where(x => x.idStato < 7)
                         select new { IdStato = stato.idStato, Descrizione = stato.Descrizione };
            SelectList Stati = new SelectList(colors, "IdStato", "Descrizione");
            ViewBag.Stati = Stati;

            //var soundengineers =
            //    GetSoundEngineers()
            //        .AsEnumerable()
            //        .Select(x => new { id = x.Field<int>("id"), Nominativo = x.Field<string>("Nominativo") });
            //var soundengineers = uow.Risorse.Where(x => x.idEdms != null).OrderBy(x => x.Cognome).Select(x => new
            //{
            //    Nominativo = x.Cognome + " " + x.Nome,
            //    Id = x.idRisorsa
            //});
            var soundengineers = uow.Risorse.Where(x => x.Active == true).OrderBy(x => x.Cognome).Select(x => new
            {
                Nominativo = x.Cognome + " " + x.Nome,
                Id = x.idRisorsa
            });


            ViewBag.Fonici = new SelectList(soundengineers, "Id", "Nominativo");
            ViewBag.Service = uow.Laboratori.Where(x => x.idLaboratorio == events.Resource)
                    .SingleOrDefault()
                    .Descrizione.ToUpper();
            ViewBag.IsMix =
                uow.Laboratori.Where(x => x.idLaboratorio == events.Resource)
                    .SingleOrDefault()
                    .Descrizione.ToUpper()
                    .Contains("MIX");
            return View(events);
        }


        [Authorize(Roles = "SuperUser,Administrator,Client Manager")]
        [HttpPost]
        public JsonResult Create(EventViewModel posteddata)
        {
            EventViewModel evento = posteddata;

            List<Turni> TurniList = uow.Turni.Where(x => x.Descrizione.ToUpper() != "FOURTH").ToList();
            CultureInfo ci = new System.Globalization.CultureInfo("it-IT");

            //   ci.DateTimeFormat.LongTimePattern = "HH:mm";
            Thread.CurrentThread.CurrentCulture = ci;
            var colors = from stato in uow.Stati.Where(x => x.idStato < 7)
                         select new { IdStato = stato.idStato, Descrizione = stato.Descrizione };
            SelectList Stati = new SelectList(colors, "IdStato", "Descrizione");


            ViewBag.Stati = Stati;
            Message m = new Message();
            //{
            //    color = "Green",
            //    message = "WO CREATE successfully."
            //};
            List<TimeLine> toadd = new List<TimeLine>();
            if (ModelState.IsValid)
            {
                try
                {
                    User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                    var medialocation = uow.Progetti.Find(evento.idProgetto).MediaLocation;
                    TimeLine t = new TimeLine();
                    //  DateTime datastart = string.IsNullOrEmpty(evento.datastart_str) ? evento.datastart.Value : Convert.ToDateTime(evento.datastart_str);
                    //  DateTime dataend = string.IsNullOrEmpty(evento.dataend_str) ? evento.dataend.Value : Convert.ToDateTime(evento.dataend_str);
                    //var datastart = evento.datastart.Value; //string.IsNullOrEmpty(evento.datastart) ? evento.datastart.Value : Convert.ToDateTime(evento.datastart_str);
                    //var dataend = evento.dataend.Value;
                    //DateTime datastart = ParseDate(evento.datastart, evento.datastart_str, evento.hhstart, evento.mmstart, ci);
                    //DateTime dataend = ParseDate(evento.dataend, evento.dataend_str, evento.hhend, evento.mmend, ci);
                    //Logger.Instance.Info("evento.datastart:" + datastart.ToString());
                    //Logger.Instance.Info("evento.dataend:" + dataend.ToString());
                    DateTime datastart = ParseDate(evento.datastart, evento.datastart_str, evento.hhstart, evento.mmstart, ci);
                    DateTime dataend = ParseDate(evento.dataend, evento.dataend_str, evento.hhend, evento.mmend, ci);
                    Logger.Instance.Info("evento.datastart:" + datastart.ToString());
                    Logger.Instance.Info("evento.dataend:" + dataend.ToString());

                    if (datastart == DateTime.MinValue || dataend == DateTime.MinValue)
                    {
                        m.color = "Red";
                        m.message = "Invalid date values received. WO NOT CREATED";
                        return Json(m);
                    }
                    if (datastart > dataend)
                    {
                        m.color = "Red";
                        m.message = "Start Date cannot be greater than end date. WO NOT CREATED";
                        throw new Exception("Date");
                    }
                    TimeSpan tstart = evento.hhstart.HasValue ? new TimeSpan(evento.hhstart.Value, evento.mmstart.Value, 0) : new TimeSpan(datastart.Hour, datastart.Minute, 0);
                    TimeSpan tsend = evento.hhend.HasValue ? new TimeSpan(evento.hhend.Value, evento.mmend.Value, 0) : new TimeSpan(dataend.Hour, dataend.Minute, 0);
                    var hoursdiff = tsend - tstart;
                    TimeSpan limitedown = new TimeSpan();
                    TimeSpan limiteup = new TimeSpan();

                    limitedown = new TimeSpan(19, 30, 0);
                    var ciclo = TurniList.Where(x => x.Stop <= limitedown && x.Start >= limiteup).ToList();

                    int conta = 1;
                    var ciclo1 = ciclo.Where(c => c.Start >= tstart).ToList();
                    var shifts = (dataend - datastart).TotalDays <= 1 ? 1 : (dataend - datastart).TotalDays;// / 3;
                    var hours = (dataend - datastart).TotalHours;
                    List<Turni> myloop = new List<Turni>();
                    DateTime endloop = DateTime.MinValue;
                    DateTime startloop = datastart;
                    
                    if (shifts ==1 && hours > 3 && hours < 20)
                    {
                        int adde = 3;
                        TimeSpan checkstart = datastart.TimeOfDay;
                        TimeSpan checkend = datastart.TimeOfDay.Add(new TimeSpan(3, 0, 0));
                        bool isFirstItem = true;
                        Turni lastItem = null;

                        foreach (var item in TurniList)
                        {
                            // Skip 1P items if continuous is false
                            if (item.Descrizione == "1P" && !evento.continuous)
                            {
                                // Just update the time tracking and continue
                                checkstart = item.Stop;
                                checkend = item.Stop.Add(new TimeSpan(adde, 0, 0));
                                continue;
                            }

                            // The main condition to include an item
                            if (checkstart <= item.Stop && checkend >= item.Start)
                            {
                                Turni adjustedItem = new Turni();
                                adjustedItem.Descrizione = item.Descrizione;
                                adjustedItem.idTurno = item.idTurno;

                                // Special handling for first item
                                if (isFirstItem && checkstart < item.Start)
                                {
                                    adjustedItem.Start = checkstart;
                                    isFirstItem = false;
                                }
                                else
                                {
                                    adjustedItem.Start = item.Start;
                                }

                                adjustedItem.Stop = item.Stop;
                                myloop.Add(adjustedItem);
                                lastItem = adjustedItem;

                                // Update time windows for next iteration
                                checkstart = item.Stop;
                                checkend = item.Stop.Add(new TimeSpan(adde, 0, 0));
                            }
                        }

                        // After processing all items, check if we need to extend the last item
                        if (lastItem != null && lastItem.Stop < dataend.TimeOfDay)
                        {
                            lastItem.Stop = dataend.TimeOfDay;
                        }

                        // Debug output
                        Logger.Instance.Info($"Created {myloop.Count} items in myloop");
                        foreach (var item in myloop)
                        {
                            Logger.Instance.Info($"Item: {item.Descrizione}, Start: {item.Start}, Stop: {item.Stop}");
                        }
                    }
                    if (shifts == 1)
                    {
                        if (hours > 3 && hours < 20)
                        {
                            foreach (var item in myloop)
                            {
                                t = new TimeLine();
                                t.idProgetto = evento.idProgetto;
                                t.StartDate = startloop.Date.AddHours(item.Start.Hours).AddMinutes(item.Start.Minutes); //new DateTime(dataend.Year, dataend.Month, dataend.Day, tt.Start.Hours, tt.Start.Minutes, 0);
                                t.EndDate = startloop.Date.AddHours(item.Stop.Hours).AddMinutes(item.Stop.Minutes);//new DateTime(dataend.Year, dataend.Month, dataend.Day, tt.Stop.Hours, tt.Stop.Minutes, 0);
                                Logger.Instance.Info("Start Date:" + t.StartDate.ToString());
                                Logger.Instance.Info("EndDate:" + t.EndDate.ToString());
                                t.idStato = evento.Stato;
                                t.idLaboratorio = evento.Resource;
                                t.idRisorsa = evento.idRisorsa;
                                t.idQualityChecker = evento.idQualityChecker;

                                t.Note = evento.Note;
                                t.Continuous = evento.continuous;
                                t.Deleted = false;
                                t.IdUser = user.IdUtente;
                                t.Director = evento.Direttore;
                                if (evento.DeliveryDate != null)
                                {

                                    t.DeliverDate = Convert.ToDateTime(evento.DeliveryDate);// DateTime.ParseExact(evento.DeliveryDateYMD, "MM/dd/yyyy", null);

                                }
                                //if (!string.IsNullOrEmpty(medialocation))
                                //{
                                if (posteddata.TransferDetails != null && posteddata.TransferDetails.Count() > 0)
                                {
                                    foreach (var det in posteddata.TransferDetails)
                                    {
                                        if (toadd.Any(x => x.TransferDetails.Any(dtt => dtt.episodes == det.episodes)))
                                        {
                                            continue;
                                        }
                                        t.TransferDetails.Add(new Model.TransferDetails()
                                        {
                                            Notes = det.Notes,
                                            episodes = det.episodes,
                                            idStatus = det.idStatus,

                                        });
                                    }
                                }
                                // }
                                toadd.Add(t);
                                //uow.TimeLines.Add(t);

                            }


                        }
                        else
                        {
                            t = new TimeLine();
                            t.idProgetto = evento.idProgetto;
                            t.StartDate = evento.datastart.Value;// new DateTime(datastart.Year, datastart.Month, datastart.Day, tt.Start.Hours, tt.Start.Minutes, 0);
                            t.EndDate = evento.dataend.Value;// new DateTime(dataend.Year, dataend.Month, dataend.Day, tt.Stop.Hours, tt.Stop.Minutes, 0);

                            t.idStato = evento.Stato;
                            t.idLaboratorio = evento.Resource;
                            t.idRisorsa = evento.idRisorsa;
                            t.idQualityChecker = evento.idQualityChecker;

                            t.Note = evento.Note;
                            t.Continuous = evento.continuous;
                            t.Deleted = false;
                            t.IdUser = user.IdUtente;
                            t.Director = evento.Direttore;

                            if (evento.DeliveryDate != null)
                            {
                                //Logger.Instance.Info()
                                t.DeliverDate = Convert.ToDateTime(evento.DeliveryDate);// DateTime.ParseExact(evento.DeliveryDateYMD, "MM/dd/yyyy", null);

                            }
                            if (posteddata.TransferDetails != null && posteddata.TransferDetails.Count() > 0)
                            {
                                foreach (var det in posteddata.TransferDetails)
                                {
                                    if (toadd.Any(x => x.TransferDetails.Any(dtt => dtt.episodes == det.episodes)))
                                    {
                                        continue;
                                    }
                                    t.TransferDetails.Add(new Model.TransferDetails()
                                    {
                                        Notes = det.Notes,
                                        episodes = det.episodes,
                                        idStatus = det.idStatus,

                                    });
                                }
                            }
                            toadd.Add(t);

                        }
                    }
                    if (shifts > 1)
                    {

                        do
                        {
                            endloop = startloop.AddHours(3);

                            var turni = myloop.Count() > 0 ? myloop.Where(x => x.Start <= startloop.TimeOfDay && x.Stop >= endloop.TimeOfDay).ToList() :
                                TurniList.Where(x => x.Start <= limitedown && x.Start <= startloop.TimeOfDay && x.Stop >= startloop.TimeOfDay).ToList();
                            var myshifts = new Turni();
                            if (turni.Any(x => x.Descrizione == "1P" && evento.continuous))
                            {
                                myshifts = turni.Where(x => x.Descrizione == "1P").FirstOrDefault();
                            }
                            else
                            {
                                myshifts = turni.Any(x => x.Descrizione == "1P" && !evento.continuous) ? null : turni.Where(x => x.Descrizione != "1P").FirstOrDefault();

                            }
                            if (myshifts != null)
                            {
                                t = new TimeLine();
                                t.idProgetto = evento.idProgetto;
                                t.StartDate = startloop.Date.AddHours(myshifts.Start.Hours).AddMinutes(myshifts.Start.Minutes); //new DateTime(dataend.Year, dataend.Month, dataend.Day, tt.Start.Hours, tt.Start.Minutes, 0);
                                t.EndDate = startloop.Date.AddHours(myshifts.Stop.Hours).AddMinutes(myshifts.Stop.Minutes);//new DateTime(dataend.Year, dataend.Month, dataend.Day, tt.Stop.Hours, tt.Stop.Minutes, 0);

                                t.idStato = evento.Stato;
                                t.idLaboratorio = evento.Resource;
                                t.idRisorsa = evento.idRisorsa;
                                t.idQualityChecker = evento.idQualityChecker;

                                t.Note = evento.Note;
                                t.Continuous = evento.continuous;
                                t.Deleted = false;
                                t.IdUser = user.IdUtente;
                                t.Director = evento.Direttore;

                                if (evento.DeliveryDate != null)
                                {

                                    t.DeliverDate = Convert.ToDateTime(evento.DeliveryDate);// DateTime.ParseExact(evento.DeliveryDateYMD, "MM/dd/yyyy", null);

                                }
                                if (posteddata.TransferDetails != null && posteddata.TransferDetails.Count() > 0)
                                {
                                    foreach (var det in posteddata.TransferDetails)
                                    {
                                        if (toadd.Any(x => x.TransferDetails.Any(dtt => dtt.episodes == det.episodes)))
                                        {
                                            continue;
                                        }
                                        t.TransferDetails.Add(new Model.TransferDetails()
                                        {
                                            Notes = det.Notes,
                                            episodes = det.episodes,
                                            idStatus = det.idStatus,

                                        });
                                    }
                                }
                                toadd.Add(t);
                                //if (posteddata.TransferDetails != null && posteddata.TransferDetails.Count() > 0)
                                //{
                                //    foreach (var item in posteddata.TransferDetails)
                                //    {
                                //        t.TransferDetails.Add(new TransferDetails()
                                //        {
                                //            Notes = item.Notes,
                                //            episodes = item.episodes,
                                //            idStatus = item.idStatus,

                                //        });
                                //    }
                                //}
                                //uow.TimeLines.Add(t);
                            }
                            startloop = endloop;

                        } while (endloop <= dataend);
                    }

                    uow.TimeLines.AddRange(toadd.ToList());

                    uow.Commit();
                    m.color = "Green";
                    m.message = " WO CREATE successfully. ";
                }
                catch (Exception ex)
                {
                    var message = ex.InnerException != null && !string.IsNullOrEmpty(ex.InnerException.Message) ? ex.InnerException.Message : ex.Message;
                    Logger.Instance.Info("Error in create wo: " + message);
                    Logger.Instance.Info("Error in create wo: " + ex.StackTrace);
                    if (ex.Message != "Date")
                    {
                        Logger.Instance.Error($"{System.Web.HttpContext.Current.Request.Url} {message}");
                        m.color = "Red";
                        m.message = "Error updating event. WO NOT CREATED";
                    }

                }
                return Json(m);

            }

            if (!ModelState.IsValid)
            {
                string res = string.Empty;
                foreach (ModelState modelState in ViewData.ModelState.Values)
                {
                    foreach (ModelError error in modelState.Errors)
                    {
                        res += ";" + error.ErrorMessage;
                    }
                }
                //Elmah.ErrorLog.GetDefault(System.Web.HttpContext.Current).Log(new Elmah.Error(new ValidationException(res)));
                Logger.Instance.Info("Error in create wo: " + res);
                m.color = "Red";
                m.message = res;//"Some fields are missing. Event NOT UPDATED";
                return Json(m);
            }


            return Json(m);

        }


        [Authorize(Roles = "SuperUser,Administrator,Client Manager,User")]
        public ActionResult Edit(string idEvent, bool editmode = true)
        {
            CultureInfo ci = new System.Globalization.CultureInfo("it-IT");
            ci.DateTimeFormat.LongTimePattern = "HH:mm";
            Thread.CurrentThread.CurrentCulture = ci;
            ViewBag.EditMode = editmode;
            try
            {

                int idtimeline = Convert.ToInt32(idEvent);
                int? ris = null;
                var timelines = uow.TimeLines.Include(x => x.TransferDetails.Select(t => t.Status)).Where(tm => tm.idTimeLine == idtimeline).FirstOrDefault();
                EventViewModel events = new EventViewModel
                {
                    id = timelines.idTimeLine,
                    datastart = timelines.StartDate,
                    dataend = timelines.EndDate,
                    hhstart = timelines.StartDate.Hour,
                    mmstart = timelines.StartDate.Minute,
                    hhend = timelines.EndDate.Hour,
                    mmend = timelines.EndDate.Minute,

                    DescrizioneCliente = timelines.Progetto.Cliente.DescrizioneCliente,
                    Direttore = string.IsNullOrEmpty(timelines.Director) ? timelines.Progetto.Director : timelines.Director,
                    Titolo = timelines.Progetto.Titolo,
                    Resource = timelines.idLaboratorio,
                    color = timelines.Stato.Colore,
                    Stato = timelines.idStato,
                    idProgetto = timelines.Progetto.idProgetto,
                    idRisorsa = timelines.Risorsa != null ? timelines.Risorsa.idRisorsa : ris,
                    Risorsa = timelines.Risorsa != null ? timelines.Risorsa.Cognome + " " + timelines.Risorsa.Nome : string.Empty,
                    Note = timelines.Note,
                    continuous = timelines.Continuous,
                    idQualityChecker = timelines.QualityChecker != null ? timelines.QualityChecker.IdUtente : (int?)null,
                    QualityChecker = timelines.QualityChecker != null ? timelines.QualityChecker.Cognome + " " + timelines.QualityChecker.Nome : string.Empty,
                    DeliveryDate = timelines.DeliverDate.HasValue ? timelines.DeliverDate.Value.ToShortDateString() : string.Empty,
                    TransferDetails = timelines.TransferDetails.Select(t => new Model.TransferDetails()
                    {
                        IdTransferDetails = t.IdTransferDetails,
                        episodes = t.episodes,
                        Status = t.Status,
                        Notes = t.Notes,
                    }).ToList()
                    //TransferDetailsVMs = timelines.TransferDetails.Select(t => new TransferDetailsVM()
                    //{
                    //    Episode = t.episodes,
                    //    Status = t.Status.Descrizione,
                    //}).ToList()
                };

                User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();
                //List<Laboratorio> laboratori = office == null ? uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList() : uow.Laboratori.Where(l => l.isActive && l.IdOffice == user.IdOffice).OrderBy(l => l.Position).ToList();
                //var labs = from lab in laboratori
                //           select new { Idlab = lab.idLaboratorio, Descrizione = lab.Descrizione };
                //SelectList listalabs = new SelectList(labs, "Idlab", "Descrizione", timelines.idLaboratorio);
                //ViewBag.Laboratori = listalabs;
                List<Laboratorio> laboratori = office == null ? uow.Laboratori.Where(l => l.isActive && l.IdParent != null).OrderBy(l => l.Position).ToList() : uow.Laboratori.Where(l => l.isActive && l.IdOffice == user.IdOffice && l.IdParent != null).OrderBy(l => l.Position).ToList();
                ViewBag.Labmenu = uow.Laboratori.Where(l => l.IdParent != null && l.isActive && l.IdService == timelines.Laboratorio.IdService).ToList();
                var stati = from stato in uow.Stati.Where(x => x.idStato < 7)
                            select new { IdStato = stato.idStato, Descrizione = stato.Descrizione };
                SelectList Stati = new SelectList(stati, "IdStato", "Descrizione", timelines.idStato);
                ViewBag.Stati = Stati;

                var clients = from cli in uow.Clienti.OrderBy(x => x.DescrizioneCliente)
                              select new { IdCliente = cli.idClient, Descrizione = cli.DescrizioneCliente };
                SelectList Committenti = new SelectList(clients, "IdCliente", "Descrizione", timelines.Progetto.idClient);
                ViewBag.Committente = Committenti;
                ViewBag.IsMix =
              uow.Laboratori.Where(x => x.idLaboratorio == events.Resource)
                  .SingleOrDefault()
                  .Descrizione.ToUpper()
                  .Contains("MIX");
                ViewBag.Service = timelines.Laboratorio.Service.Description;
                return View(events);
            }
            catch (Exception exception)
            {
                string message = exception != null ? exception.InnerException != null && !string.IsNullOrEmpty(exception.InnerException.Message) ? exception.InnerException.Message : exception.Message : "";
                string stacktrace = exception != null ? exception.StackTrace : "";
                Logger.Instance.Error($"Error getting WO (Edit) {message}");
                Logger.Instance.Error($"Error getting WO (Edit) {stacktrace}");


            }
            return View(new EventViewModel());
        }
        private DateTime ParseDate(DateTime? dateValue, string dateString, int? hours, int? minutes, CultureInfo culture)
        {
            DateTime result;

            if (dateValue.HasValue)
            {
                result = dateValue.Value;
                // Apply hours/minutes if provided, overriding whatever time is in dateValue
                if (hours.HasValue && minutes.HasValue)
                {
                    return new DateTime(result.Year, result.Month, result.Day, hours.Value, minutes.Value, 0);
                }
                return result;
            }

            if (!string.IsNullOrEmpty(dateString))
            {
                string[] formats = { "dd/MM/yyyy", "yyyy-MM-dd", "dd-MM-yyyy", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss" };

                if (DateTime.TryParseExact(dateString, formats, culture, DateTimeStyles.None, out result))
                {
                    if (hours.HasValue && minutes.HasValue)
                    {
                        return new DateTime(result.Year, result.Month, result.Day, hours.Value, minutes.Value, 0);
                    }
                    return result;
                }
                else
                {
                    Logger.Instance.Error($"Failed to parse date string: {dateString}");
                    throw new FormatException($"Invalid date format: {dateString}. Expected dd/MM/yyyy or yyyy-MM-dd");
                }
            }

            return DateTime.MinValue;
        }
        private DateTime OLD_ParseDate(DateTime? dateValue, string dateString, int? hours, int? minutes, CultureInfo culture)
        {
            DateTime result;

            // If DateTime value is provided, use it
            if (dateValue.HasValue)
            {
                return dateValue.Value;
            }

            // If string is provided, parse it with explicit format
            if (!string.IsNullOrEmpty(dateString))
            {
                string[] formats = { "dd/MM/yyyy", "yyyy-MM-dd", "dd-MM-yyyy" };

                if (DateTime.TryParseExact(dateString, formats, culture,
                                           DateTimeStyles.None, out result))
                {
                    // Add time if provided
                    if (hours.HasValue && minutes.HasValue)
                    {
                        return new DateTime(result.Year, result.Month, result.Day,
                                           hours.Value, minutes.Value, 0);
                    }
                    return result;
                }
                else
                {
                    Logger.Instance.Error($"Failed to parse date string: {dateString}");
                    throw new FormatException($"Invalid date format: {dateString}. Expected dd/MM/yyyy or yyyy-MM-dd");
                }
            }

            return DateTime.MinValue;
        }
        // Helper method for parsing dates without time
        private DateTime? ParseDateOnly(string dateString, CultureInfo culture)
        {
            if (string.IsNullOrEmpty(dateString))
                return null;

            string[] formats = { "dd/MM/yyyy", "yyyy-MM-dd", "dd-MM-yyyy", "MM/dd/yyyy" };

            if (DateTime.TryParseExact(dateString, formats, culture,
                                       DateTimeStyles.None, out DateTime result))
            {
                return result;
            }

            Logger.Instance.Warning($"Failed to parse delivery date: {dateString}");
            return null;
        }
        [Authorize(Roles = "SuperUser,Administrator,Client Manager")]
        [AcceptVerbs(HttpVerbs.Post)]
        public JsonResult Edit(EventViewModel form)
        {
            CultureInfo ci = new CultureInfo("it-IT");
            Thread.CurrentThread.CurrentCulture = ci;
            Thread.CurrentThread.CurrentUICulture = ci;

            Message m = new Message()
            {
                color = "Green",
                message = "Event UPDATE successfully. "
            };

            try
            {
                int? risid = null;

                // Parse dates with explicit format and culture
                DateTime datastart = ParseDate(form.datastart, form.datastart_str, form.hhstart, form.mmstart, ci);
                DateTime dataend = ParseDate(form.dataend, form.dataend_str, form.hhend, form.mmend, ci);

                int idTimeLine = form.id;
                TimeLine t = uow.TimeLines.Include(tl => tl.Progetto.Stato)
                                .Where(tl => tl.idTimeLine == idTimeLine)
                                .SingleOrDefault();

                t.StartDate = datastart;
                t.EndDate = dataend;

                Logger.Instance.Info($"EDIT DATASTART {t.StartDate:yyyy-MM-dd HH:mm:ss}");
                Logger.Instance.Info($"EDIT dataend {t.EndDate:yyyy-MM-dd HH:mm:ss}");

                if (t.StartDate > t.EndDate)
                {
                    m.color = "Red";
                    m.message = "Start Date cannot be greater than end date. WO NOT CREATED";
                    throw new Exception("Date");
                }

                t.idStato = form.Stato;
                t.idProgetto = form.idProgetto;

                if (t.Progetto == null)
                {
                    t.Progetto = uow.Progetti.Find(t.idProgetto);
                }

                t.Note = form.Note;
                t.idLaboratorio = Convert.ToInt32(form.Resource);
                t.idRisorsa = form.idRisorsa.HasValue ? form.idRisorsa.Value : (int?)null;
                t.Continuous = form.continuous;
                t.Deleted = false;
                t.idQualityChecker = form.idQualityChecker;
                t.Director = form.Direttore;

                // Parse delivery date safely
                if (!string.IsNullOrEmpty(form.DeliveryDate))
                {
                    t.DeliverDate = ParseDateOnly(form.DeliveryDate, ci);
                }

                if (t.IdUser == null)
                {
                    User user = uow.Utenti.Where(u => u.Attivo &&
                                                     u.UserName == System.Web.HttpContext.Current.User.Identity.Name)
                                           .SingleOrDefault();
                    t.IdUser = user.IdUtente;
                    t.User = user;
                }

                // Transfer details management
                if (form.TransferDetails != null && form.TransferDetails.Any())
                {
                    var todelete = t.TransferDetails
                        .Where(td => !form.TransferDetails.Any(f => f.IdTransferDetails == td.IdTransferDetails))
                        .ToList();

                    var toadd = form.TransferDetails
                        .Where(td => !t.TransferDetails.Any(f => f.IdTransferDetails == td.IdTransferDetails))
                        .ToList();

                    // Remove dependencies first (TranfserDetailHistory)
                    foreach (var item in todelete)
                    {
                        var historiesToDelete = item.TranfserDetailHistory.ToList();
                        foreach (var his in historiesToDelete)
                        {
                            uow.TranfserDetailHistory.Remove(his);
                        }
                        uow.TransferDetails.Remove(item);
                    }

                    // Add new items
                    foreach (var item in toadd)
                    {
                        t.TransferDetails.Add(item);
                    }
                }
                uow.Commit();
            }
            catch (Exception exception)
            {
                string stacktrace = exception != null ? exception.StackTrace : "";
                var innermost = exception.InnerException;
                while (innermost?.InnerException != null)
                {
                    innermost = innermost.InnerException;
                }
                string message = innermost?.Message ?? exception.Message;
                Logger.Instance.Error($"Error saving WO (Edit) {message} WOid: {form.id}");
                Logger.Instance.Error($"Error saving WO (Edit) {stacktrace}");

                m.color = "Red";
                m.message = $"Error updating event: {message}";
            }

            return Json(m);
        }
        [Authorize(Roles = "SuperUser,Administrator,Client Manager")]
        [AcceptVerbs(HttpVerbs.Post)]
        public JsonResult OldEdit(EventViewModel form)
        {
            // Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo(string.Format("{0}-{1}", "it", "IT"));
            CultureInfo ci = new System.Globalization.CultureInfo("it-IT");
            //   ci.DateTimeFormat.LongTimePattern = "HH:mm";
            Thread.CurrentThread.CurrentCulture = ci;
            string aaaa = form.datastart.HasValue.ToString();
            Message m = new Message()
            {
                color = "Green",
                message = "Event UPDATE successfully. "
            };

            try
            {
                int? risid = null;
                DateTime dtappo;
                //DateTime datastart = new DateTime();
                //DateTime dataend=new DateTime();
                //if (DateTime.TryParse(form.datastart.Value.ToString(), out dtappo))
                //{
                //    datastart = Convert.ToDateTime(form.datastart.Value.ToString(), ci);
                //}
                //if (DateTime.TryParse(form.dataend.Value.ToString(), out dtappo))
                //{
                //    dataend = Convert.ToDateTime(form.dataend.Value.ToString(), ci);
                //}
               
                DateTime datastart = form.datastart.HasValue ? form.datastart.Value : form.datastart_str == null ? form.datastart.HasValue ? Convert.ToDateTime(form.datastart.Value, ci) : new DateTime() : Convert.ToDateTime(form.datastart_str);
                DateTime dataend = form.dataend.HasValue ? form.dataend.Value : form.dataend_str == null ? Convert.ToDateTime(form.dataend.Value, ci) : Convert.ToDateTime(form.dataend_str);



                int i = 0;
                int idTimeLine = form.id;// Convert.ToInt32(form["id"]);

                TimeLine t = uow.TimeLines.Include(tl => tl.Progetto.Stato).Where(tl => tl.idTimeLine == idTimeLine).SingleOrDefault();


                //t.StartDate = new DateTime(form.datastart.Value.Year, form.datastart.Value.Month, form.datastart.Value.Day, form.datastart.Value.Hour, form.datastart.Value.Minute, 0); //evento.datastart.Value;
                //t.EndDate = new DateTime(form.dataend.Value.Year, form.dataend.Value.Month, form.dataend.Value.Day, form.dataend.Value.Hour, form.dataend.Value.Minute, 0); // evento.dataend.Value;

                t.StartDate = form.datastart.HasValue ? form.datastart.Value : new DateTime(datastart.Year, datastart.Month, datastart.Day, form.hhstart.Value, form.mmstart.Value, 0);
                t.EndDate = form.dataend.HasValue ? form.dataend.Value : new DateTime(dataend.Year, dataend.Month, dataend.Day, form.hhend.Value, form.mmend.Value, 0); // evento.dataend.Value;

                Logger.Instance.Info($"EDIT DATASTART {t.StartDate}");
                Logger.Instance.Info($"EDIT dataend {t.EndDate}");

                if (t.StartDate > t.EndDate)
                {

                    m.color = "Red";
                    m.message = "Start Date cannot be greater than end date. WO NOT CREATED";
                    throw new Exception("Date");
                }
                //t.StartDate = dt_start;
                //t.EndDate = dt_end;

                t.idStato = form.Stato;
                //t.Progetto.Titolo = form.Titolo;// (string)form["Titolo"];
                t.idProgetto = form.idProgetto;
                if (t.Progetto == null)
                {
                    t.Progetto = uow.Progetti.Find(t.idProgetto);
                }
                //  t.Progetto.idClient = Convert.ToInt32(form.Committente);
                // t.Progetto.Director = form.Direttore;
                t.Note = form.Note;
                t.idLaboratorio = Convert.ToInt32(form.Resource);
                t.idRisorsa = form.idRisorsa != null ? Convert.ToInt32(form.idRisorsa.Value) : risid;
                t.Continuous = form.continuous;
                t.Deleted = false;
                t.idQualityChecker = form.idQualityChecker;
                t.Director = form.Direttore;
                //  t.DeliverDate = form.DeliveryDateYMD.HasValue ? Convert.ToDateTime(form.DeliveryDateYMD.Value.ToShortDateString()) : form.DeliveryDate;
                if (form.DeliveryDate != null)
                {
                    //     CultureInfo cen = new CultureInfo("en-EN");
                    //     DateTime deldate = Convert.ToDateTime(evento.DeliveryDateYMD, cen);
                    //     Elmah.ErrorLog.GetDefault(System.Web.HttpContext.Current).Log(new Elmah.Error(new JScriptException(evento.DeliveryDateYMD)));
                    ////     t.DeliverDate = deldate;
                    t.DeliverDate = Convert.ToDateTime(form.DeliveryDate);// DateTime.ParseExact(evento.DeliveryDateYMD, "MM/dd/yyyy", null);

                }
                if (t.IdUser == null)
                {
                    User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                    t.IdUser = user.IdUtente;
                    t.User = user;
                }

                //transfedetails
                if (form.TransferDetails != null && form.TransferDetails.Count() > 0)
                {
                    var todelete = t.TransferDetails.Where(td => !form.TransferDetails.Any(f => f.IdTransferDetails == td.IdTransferDetails)).ToList();
                    var toadd = form.TransferDetails.Where(td => !t.TransferDetails.Any(f => f.IdTransferDetails == td.IdTransferDetails)).ToList();

                    // Gestisci prima le dipendenze (TranfserDetailHistory)
                    foreach (var item in todelete)
                    {
                        // Crea una copia della collezione per evitare di modificarla durante l'iterazione
                        var historiesToDelete = item.TranfserDetailHistory.ToList();

                        foreach (var his in historiesToDelete)
                        {
                            // Ecco i due modi per gestire la situazione:

                            // 1. Rimuovi esplicitamente dal contesto (segnala come Deleted)
                            uow.TranfserDetailHistory.Remove(his);

                            // 2. Oppure rimuovi dalla collezione di navigazione
                            // (ma non entrambi contemporaneamente)
                            // item.TranfserDetailHistory.Remove(his);
                        }

                        // Ora rimuovi l'entità TransferDetails
                        //t.TransferDetails.Remove(item);
                        uow.TransferDetails.Remove(item);
                    }

                    // Aggiungi nuovi elementi
                    foreach (var item in toadd)
                    {
                        t.TransferDetails.Add(item);  // Usa Add invece di AddRange per maggiore controllo
                    }


                }

                uow.Commit();

                if (i > 0)
                {
                    t.Deleted = true;
                    uow.TimeLines.AddOrUpdate(t);
                    uow.Commit();
                }
            }

            catch (Exception exception)
            {
                //string message = exception != null ? exception.InnerException != null && !string.IsNullOrEmpty(exception.InnerException.Message) ? exception.InnerException.Message : exception.Message : "";
                string stacktrace = exception != null ? exception.StackTrace : "";
                var innermost = exception.InnerException;
                while (innermost?.InnerException != null)
                {
                    innermost = innermost.InnerException;
                }
                string message = innermost?.Message ?? exception.Message;
                Logger.Instance.Error($"Error saving WO (Edit) {message} WOid: {form.id}");
                Logger.Instance.Error($"Error saving WO (Edit) {stacktrace}");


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
                User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();

                if ((dt_end - dt_start).Hours > 0 && (dt_end - dt_start).Hours <= 24)
                {
                    new_t.StartDate = dt_start;
                    new_t.EndDate = dt_end;
                    new_t.idStato = form.Stato;
                    new_t.idLaboratorio = form.Resource;
                    new_t.idProgetto = form.idProgetto;
                    new_t.Note = form.Note;
                    new_t.idRisorsa = form.idRisorsa.Value;
                    new_t.Deleted = false;
                    t.Progetto.idClient = Convert.ToInt32(form.Committente);
                    t.Progetto.Director = form.Direttore;
                    t.IdUser = user.IdUtente;
                    if (new_t.StartDate == t.StartDate && new_t.EndDate == t.EndDate && new_t.idLaboratorio == t.idLaboratorio && t.idProgetto == new_t.idProgetto && t.idRisorsa == new_t.idRisorsa)
                    {
                        m.color = "Red";
                        m.message = "Event NOT UPDATED change Dates, Studio, Resource, Project to continue";
                    }
                    else
                    {
                        uow.TimeLines.Add(new_t);
                        uow.Commit();
                    }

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
                            new_t.Deleted = false;
                            t.Progetto.idClient = Convert.ToInt32(form.Committente);
                            t.Progetto.Director = form.Direttore;
                            new_t.IdUser = user.IdUtente;
                            new_t.Director = form.Direttore;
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
                m.message = "Error updating event. Event NOT UPDATED " + form.datastart.Value + " " + form.dataend.Value;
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

        public ActionResult NewPrint()
        {
            var englishCulture = new CultureInfo("en-US");
            string[] dt = Request.QueryString[0].Split('/');
            ViewBag.dt = Request.QueryString[0];
            DateTime newdate = Convert.ToDateTime(Request.QueryString[0]);// new DateTime(Convert.ToInt32(dt[2]), Convert.ToInt32(dt[1]), Convert.ToInt32(dt[0]));
            //ViewBag.datastart =  Convert.ToDateTime(Request.QueryString[0]);
            ViewBag.datastart = newdate;
            ViewBag.Dataprint = string.Format("{0} {1} {2} {3}",
               newdate.DayOfWeek,
               newdate.Day,
               englishCulture.DateTimeFormat.GetMonthName(newdate.Month), newdate.Year);
            return View();
        }

        [HttpGet]
        public ActionResult Print(DateTime datastart)
        {
            var englishCulture = new CultureInfo("en-US");
            User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
            Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();
            ViewBag.Dataprint = string.Format("{0} {1} {2} {3}",
              datastart.DayOfWeek,
              datastart.Day,
              englishCulture.DateTimeFormat.GetMonthName(datastart.Month), datastart.Year);
            DayPilot.Web.Ui.DayPilotScheduler DayPilotScheduler1 = new DayPilot.Web.Ui.DayPilotScheduler();

            DateTime input = Convert.ToDateTime(datastart);
            int delta = DayOfWeek.Monday - input.DayOfWeek;
            int deltaadd = DayOfWeek.Saturday - input.DayOfWeek;
            DateTime monday = input.AddDays(delta);
            DateTime saturday = input.AddDays(deltaadd);

            monday = s_date != DateTime.MinValue ? s_date : monday;
            saturday = e_date != DateTime.MinValue ? e_date : saturday;
            DateTime StartDate = datastart;


            DayPilotScheduler1.StartDate = DayPilotScheduler1.DynamicLoading ? DayPilotScheduler1.ViewPort.Start : StartDate;


            DayPilotScheduler1.ScrollX = 0;
            DayPilotScheduler1.ScrollY = 0;
            DayPilotScheduler1.Resources.Clear();
            //   List<Laboratorio> laboratori = uow.Laboratori.Where(l => l.isActive && l.IsInternal).OrderBy(l => l.Position).ToList();
            List<Laboratorio> laboratori = office == null ? uow.Laboratori.Where(l => l.isActive && (l.Descrizione.ToUpper().Contains("ADR") ||
            l.Descrizione.ToUpper().Contains("MIX"))).OrderBy(l => l.Position).ToList() : uow.Laboratori.Where(l => l.isActive && l.IdOffice == user.IdOffice).OrderBy(l => l.Position).ToList();
            DayPilot.Web.Ui.ResourceCollection listares = new DayPilot.Web.Ui.ResourceCollection();
            foreach (Laboratorio l in laboratori)
            {
                DayPilotScheduler1.Resources.Add(l.Descrizione, l.idLaboratorio.ToString());
            }
            DayPilotScheduler1.Width = Unit.Percentage(150);

            DayPilotScheduler1.CssOnly = true;
            DayPilotScheduler1.Theme = "scheduler_white";
            DayPilotScheduler1.HourNameBackColor = ColorTranslator.FromHtml("#F0F0F0");
            DayPilotScheduler1.BackColor = Color.White;
            DayPilotScheduler1.BorderColor = ColorTranslator.FromHtml("#ccc");
            DayPilotScheduler1.HeaderFontColor = ColorTranslator.FromHtml("#666");
            DayPilotScheduler1.CellBorderColor = ColorTranslator.FromHtml("#F0F0F0");
            DayPilotScheduler1.EventFontColor = Color.White;
            DayPilotScheduler1.EventFontSize = "11pt";

            DayPilotScheduler1.EventBorderColor = ColorTranslator.FromHtml("#F0F0F0");
            DayPilotScheduler1.EventBackColor = ColorTranslator.FromHtml("#fafafa");
            DayPilotScheduler1.EventHeight = 120;
            DayPilotScheduler1.EventFontSize = "14pt";
            DayPilotScheduler1.CellWidth = 35;
            DayPilotScheduler1.RowHeaderWidth = 100;
            DayPilotScheduler1.DurationBarVisible = true;


            DayPilotScheduler1.BusinessBeginsHour = 8;
            DayPilotScheduler1.BusinessEndsHour = 23;
            // DayPilotScheduler1.CellWidth = 100;
            DayPilotScheduler1.RowHeaderWidth = 100;
            DayPilotScheduler1.Layout = DayPilot.Web.Ui.Enums.LayoutEnum.Auto;
            DayPilotScheduler1.ShowNonBusiness = false;
            DayPilotScheduler1.CellDuration = 30;
            DayPilotScheduler1.Days = 1;

            DayPilotScheduler1.CellGroupBy = DayPilot.Web.Ui.Enums.GroupByEnum.Day;
            DayPilotScheduler1.TimeHeaders.Add(new TimeHeader(GroupByEnum.Day));
            DayPilotScheduler1.TimeHeaders.Add(new TimeHeader(GroupByEnum.Hour));
            DayPilotScheduler1.TimeHeaders.Add(new TimeHeader(GroupByEnum.Hour));
            DateTime dataend = StartDate.AddDays(1);
            var timelines =
                uow.TimeLines.Where(
                    t =>
                        t.StartDate >= StartDate && t.StartDate < dataend && !t.Deleted).OrderBy(t => t.StartDate).ToList();
            // var timelines = uow.TimeLines.Where(t => t.StartDate >= StartDate && t.StartDate < dataend).OrderBy(t => t.StartDate).ToList();

            bool viewSecret = System.Web.HttpContext.Current.User.IsInRole("ViewSecret");

            var events = from e in timelines
                         select new EventViewModel
                         {
                             id = e.idTimeLine,
                             datastart = e.StartDate,
                             dataend = e.EndDate,
                             Testo =

                                        string.Format("{0}\nD: {1} {2} {3}",

                                      !viewSecret ? e.Progetto.Titolo : string.IsNullOrEmpty(e.Progetto.DisplayName) ? e.Progetto.Titolo : e.Progetto.DisplayName,
                                        e.Progetto.Director,
                                        //e.Risorsa != null ? "\nRisorsa:  " + e.Risorsa.Cognome + " " + e.Risorsa.Nome : "") :
                                        e.Risorsa != null ? "\n" + e.Risorsa.Cognome + " " + e.Risorsa.Nome + "" : "", string.Format("\n{0} - {1}", e.StartDate.ToShortTimeString(), e.EndDate.ToShortTimeString())),

                             DescrizioneCliente = e.Progetto.Cliente.DescrizioneCliente,
                             Direttore = string.IsNullOrEmpty(e.Director) ? e.Progetto.Director : e.Director,
                             Titolo = e.Progetto.Titolo,
                             Resource = e.idLaboratorio,
                             color = e.Stato.Colore,
                             coloreHtml = ColorTranslator.FromHtml(e.Stato.Colore),
                             Stato = e.idStato
                         };

            //DayPilotScheduler1.EventBackColor 

            DayPilotScheduler1.DataSource = events;
            DayPilotScheduler1.DataStartField = "datastart";
            DayPilotScheduler1.DataEndField = "dataend";
            DayPilotScheduler1.DataIdField = "id";
            DayPilotScheduler1.DataTextField = "Testo";
            DayPilotScheduler1.DataResourceField = "Resource";
            //   DayPilotScheduler1.BeforeCellRender += new BeforeCellRenderEventHandler(DayPilotCalendar1_BeforeCellRender);
            DayPilotScheduler1.BeforeEventRender += new BeforeEventRenderEventHandler(DayPilotScheduler1_BeforeEventRender);
            DayPilotScheduler1.BeforeTimeHeaderRender += new BeforeTimeHeaderRenderEventHandler(DayPilotScheduler1_OnBeforeTimeHeaderRender);
            DayPilotScheduler1.BeforeCellRender += new BeforeCellRenderEventHandler(DayPilotScheduler1_BeforeCellRender);
            //new BeforeTimeHeaderRenderEventHandler(DayPilotScheduler1_OnBeforeTimeHeaderRender);
            DayPilotScheduler1.DataBind();
            MemoryStream img = DayPilotScheduler1.Export(ImageFormat.Png);
            //  return Convert.ToBase64String(img.ToArray());
            return Json(new { base64imgage = Convert.ToBase64String(img.ToArray()) }
                , JsonRequestBehavior.AllowGet);


        }
        [HttpGet]
        [AllowAnonymous]
        public ActionResult MailPrint()
        {
            DateTime today = DateTime.Today;
            //int mondayint = today.AddDays(((int) DayOfWeek.Monday - (int) today.DayOfWeek + 7)%7);
            DateTime StartDate = today.AddDays(1);
            DateTime enddate = StartDate.AddDays(1);
            if (StartDate.DayOfWeek == DayOfWeek.Saturday && !uow.TimeLines.Any(
               t =>
                   t.StartDate >= StartDate && t.StartDate < enddate && !t.Deleted))
            {
                StartDate = StartDate.AddDays(2);

            }
            List<Attachment> attachments = new List<Attachment>();
            //  var 64img = Convert.ToBase64String(img.ToArray());
            //ADR Roma
            MemoryStream img = Img("ADR", 1);
            System.Drawing.Image fileimg = System.Drawing.Image.FromStream(img);
            string path = String.Format("{0}\\{1}{2}", System.IO.Path.GetTempPath(), StartDate.ToShortDateString().Replace("/", "-"),
                "_planningADR_ROME.jpg");
            if (System.IO.File.Exists(path))
            { System.IO.File.Delete(path); }
            fileimg.Save(path, ImageFormat.Jpeg);
            Attachment att = new Attachment(path);
            attachments.Add(att);
            //Mix roma
            img = Img("MIX", 1);
            fileimg = System.Drawing.Image.FromStream(img);


            path = String.Format("{0}\\{1}{2}", System.IO.Path.GetTempPath(), StartDate.ToShortDateString().Replace("/", "-"),
                "_planningMIX_ROME.jpg");
            if (System.IO.File.Exists(path))
            { System.IO.File.Delete(path); }
            fileimg.Save(path, ImageFormat.Jpeg);
            att = new Attachment(path);
            attachments.Add(att);

            //Mix roma
            img = Img("ADR", 2);
            fileimg = System.Drawing.Image.FromStream(img);
            path = String.Format("{0}\\{1}{2}", System.IO.Path.GetTempPath(), StartDate.ToShortDateString().Replace("/", "-"),
                "_planningADR_MILAN.jpg");
            if (System.IO.File.Exists(path))
            { System.IO.File.Delete(path); }
            fileimg.Save(path, ImageFormat.Jpeg);
            att = new Attachment(path);
            attachments.Add(att);
            // att.ContentDisposition.Inline = true;
            string body = "<html><body>In attachment the plannings for the day: <b>" + StartDate.ToShortDateString().Replace("/", "-") + "</b></body></html>";
            MailUtil mu = new MailUtil();
            //string[] to = { "alessandro.depaolis@iyuno.com", "daniele.turchetta@iyuno.com" };
            string[] to = { "daniele.turchetta@iyuno.com", "marco.zumpano@iyuno.com", "sabrina.lettini@iyuno.com" };
            string[] cc = { "alessandro.depaolis@iyuno.com" };
            mu.SendMail("Planning", body, to, cc, null, null, attachments);
            // System.IO.File.Delete(path);

            //return Json(new { base64imgage = Convert.ToBase64String(img.ToArray()) }
            //   , JsonRequestBehavior.AllowGet);
            return null;

        }

        private MemoryStream Img(string room, int office)
        {
            var englishCulture = new CultureInfo("en-US");
            DateTime today = DateTime.Today;
            //int mondayint = today.AddDays(((int) DayOfWeek.Monday - (int) today.DayOfWeek + 7)%7);
            DateTime datastart = today.AddDays(1); //today.AddDays(((int)DayOfWeek.Monday - (int)today.DayOfWeek + 7) % 7);
            ViewBag.Dataprint = string.Format("{0} {1} {2} {3}",
              datastart.DayOfWeek,
              datastart.Day,
              englishCulture.DateTimeFormat.GetMonthName(datastart.Month), datastart.Year);
            DayPilot.Web.Ui.DayPilotScheduler DayPilotScheduler1 = new DayPilot.Web.Ui.DayPilotScheduler();

            DateTime input = Convert.ToDateTime(datastart);
            int delta = DayOfWeek.Monday - input.DayOfWeek;
            int deltaadd = DayOfWeek.Saturday - input.DayOfWeek;
            DateTime monday = input.AddDays(delta);
            DateTime saturday = input.AddDays(deltaadd);

            monday = s_date != DateTime.MinValue ? s_date : monday;
            saturday = e_date != DateTime.MinValue ? e_date : saturday;
            DateTime StartDate = datastart;
            DateTime dataend = StartDate.AddDays(2);// StartDate.AddDays(6);
            if (StartDate.DayOfWeek == DayOfWeek.Saturday && !uow.TimeLines.Any(
               t =>
                   t.StartDate >= StartDate && t.StartDate < dataend && !t.Deleted))
            {
                StartDate = StartDate.AddDays(2);
                dataend = StartDate.AddDays(1);
            }

            DayPilotScheduler1.StartDate = DayPilotScheduler1.DynamicLoading ? DayPilotScheduler1.ViewPort.Start : StartDate;


            DayPilotScheduler1.ScrollX = 0;
            DayPilotScheduler1.ScrollY = 0;
            DayPilotScheduler1.Resources.Clear();
            List<Laboratorio> laboratori = new List<Laboratorio>();
            switch (room)
            {
                case "ADR":
                    laboratori = uow.Laboratori.Where(l => l.isActive && l.IsInternal && l.Descrizione.Contains("ADR") && l.IdOffice == office).OrderBy(l => l.Position).ToList();
                    break;
                case "MIX":
                    laboratori = uow.Laboratori.Where(l => l.isActive && l.IsInternal && l.Descrizione.Contains("MIX") && l.IdOffice == office).OrderBy(l => l.Position).ToList();
                    break;

            }

            DayPilot.Web.Ui.ResourceCollection listares = new DayPilot.Web.Ui.ResourceCollection();
            foreach (Laboratorio l in laboratori)
            {
                DayPilotScheduler1.Resources.Add(l.Descrizione, l.idLaboratorio.ToString());
            }
            DayPilotScheduler1.Width = Unit.Percentage(100);

            DayPilotScheduler1.DurationBarColor = ColorTranslator.FromHtml("#ccc");

            // match the theme

            //DayPilotScheduler1.CssOnly = true;
            //DayPilotScheduler1.Theme = "scheduler_white";
            //DayPilotScheduler1.HourNameBackColor = ColorTranslator.FromHtml("#F0F0F0");
            //DayPilotScheduler1.BackColor = Color.White;
            //DayPilotScheduler1.BorderColor = ColorTranslator.FromHtml("#ccc");
            //DayPilotScheduler1.HeaderFontColor = ColorTranslator.FromHtml("#666");
            //DayPilotScheduler1.CellBorderColor = ColorTranslator.FromHtml("#F0F0F0");
            //DayPilotScheduler1.EventFontColor = Color.White;
            //DayPilotScheduler1.EventFontSize = "11pt";

            //DayPilotScheduler1.EventBorderColor = ColorTranslator.FromHtml("#F0F0F0");
            //DayPilotScheduler1.EventBackColor = ColorTranslator.FromHtml("#fafafa");
            //DayPilotScheduler1.EventHeight = 120;
            //DayPilotScheduler1.CellWidth = 35;
            ////   DayPilotScheduler1.CellWidthSpec = DayPilot.Web.Ui.Enums.Scheduler.CellWidthSpec.;
            //DayPilotScheduler1.RowHeaderWidth = 100;
            //DayPilotScheduler1.DurationBarVisible = true;
            ////    DayPilotScheduler1.Layout = DayPilot.Web.Ui.Enums.LayoutEnum.Auto;
            ////DayPilotScheduler1.ShowNonBusiness = false;
            ////DayPilotScheduler1.CellDuration = 30;
            ////DayPilotScheduler1.Days = 6;
            ////DayPilotScheduler1.CellGroupBy = DayPilot.Web.Ui.Enums.GroupByEnum.Hour;
            ////DayPilotScheduler1.BusinessBeginsHour = 7;
            ////DayPilotScheduler1.BusinessEndsHour = 23;

            //DayPilotScheduler1.BusinessBeginsHour = 8;
            //DayPilotScheduler1.BusinessEndsHour = 23;
            ////DayPilotScheduler1.EventHeight = 60;
            //DayPilotScheduler1.CellWidth = 40;
            ////   DayPilotScheduler1.CellWidthSpec = DayPilot.Web.Ui.Enums.Scheduler.CellWidthSpec.;
            //DayPilotScheduler1.RowHeaderWidth = 100;
            ////DayPilotScheduler1.DurationBarVisible = true;
            //DayPilotScheduler1.Layout = DayPilot.Web.Ui.Enums.LayoutEnum.Auto;
            //DayPilotScheduler1.ShowNonBusiness = false;
            //DayPilotScheduler1.CellDuration = 30;
            //DayPilotScheduler1.Days = 1;
            //DayPilotScheduler1.CellGroupBy = DayPilot.Web.Ui.Enums.GroupByEnum.Day;
            ////   DayPilotScheduler1.BusinessBeginsHour = 7;
            ////   DayPilotScheduler1.BusinessEndsHour = 23;
            //DayPilotScheduler1.TimeHeaders.Add(new TimeHeader(GroupByEnum.Day));
            //DayPilotScheduler1.TimeHeaders.Add(new TimeHeader(GroupByEnum.Hour));
            //DayPilotScheduler1.TimeHeaders.Add(new TimeHeader(GroupByEnum.Hour));
            DayPilotScheduler1.Width = Unit.Percentage(100);

            DayPilotScheduler1.DurationBarColor = ColorTranslator.FromHtml("#ccc");

            // match the theme

            DayPilotScheduler1.CssOnly = true;
            DayPilotScheduler1.Theme = "scheduler_white";
            DayPilotScheduler1.HourNameBackColor = ColorTranslator.FromHtml("#F0F0F0");
            DayPilotScheduler1.BackColor = Color.White;
            DayPilotScheduler1.BorderColor = ColorTranslator.FromHtml("#ccc");
            DayPilotScheduler1.HeaderFontColor = ColorTranslator.FromHtml("#666");
            DayPilotScheduler1.CellBorderColor = ColorTranslator.FromHtml("#F0F0F0");
            DayPilotScheduler1.EventFontColor = Color.White;
            DayPilotScheduler1.EventFontSize = "11pt";

            DayPilotScheduler1.EventBorderColor = ColorTranslator.FromHtml("#F0F0F0");
            DayPilotScheduler1.EventBackColor = ColorTranslator.FromHtml("#fafafa");
            DayPilotScheduler1.EventHeight = 120;
            DayPilotScheduler1.CellWidth = 35;
            //   DayPilotScheduler1.CellWidthSpec = DayPilot.Web.Ui.Enums.Scheduler.CellWidthSpec.;
            DayPilotScheduler1.RowHeaderWidth = 100;
            DayPilotScheduler1.DurationBarVisible = true;
            //    DayPilotScheduler1.Layout = DayPilot.Web.Ui.Enums.LayoutEnum.Auto;
            //DayPilotScheduler1.ShowNonBusiness = false;
            //DayPilotScheduler1.CellDuration = 30;
            //DayPilotScheduler1.Days = 6;
            //DayPilotScheduler1.CellGroupBy = DayPilot.Web.Ui.Enums.GroupByEnum.Hour;
            //DayPilotScheduler1.BusinessBeginsHour = 7;
            //DayPilotScheduler1.BusinessEndsHour = 23;

            DayPilotScheduler1.BusinessBeginsHour = 8;
            DayPilotScheduler1.BusinessEndsHour = 23;
            //DayPilotScheduler1.EventHeight = 60;
            DayPilotScheduler1.CellWidth = 40;
            //   DayPilotScheduler1.CellWidthSpec = DayPilot.Web.Ui.Enums.Scheduler.CellWidthSpec.;
            DayPilotScheduler1.RowHeaderWidth = 100;
            //DayPilotScheduler1.DurationBarVisible = true;
            DayPilotScheduler1.Layout = DayPilot.Web.Ui.Enums.LayoutEnum.Auto;
            DayPilotScheduler1.ShowNonBusiness = false;
            DayPilotScheduler1.CellDuration = 30;
            DayPilotScheduler1.Days = 1;
            DayPilotScheduler1.CellGroupBy = DayPilot.Web.Ui.Enums.GroupByEnum.Day;
            //   DayPilotScheduler1.BusinessBeginsHour = 7;
            //   DayPilotScheduler1.BusinessEndsHour = 23;
            DayPilotScheduler1.TimeHeaders.Add(new TimeHeader(GroupByEnum.Day));
            DayPilotScheduler1.TimeHeaders.Add(new TimeHeader(GroupByEnum.Hour));
            DayPilotScheduler1.TimeHeaders.Add(new TimeHeader(GroupByEnum.Hour));
            var timelines =
                uow.TimeLines.Where(
                    t =>
                        t.StartDate >= StartDate && t.StartDate < dataend && !t.Deleted && t.Laboratorio.IdOffice == office).OrderBy(t => t.StartDate).ToList();
            // var timelines = uow.TimeLines.Where(t => t.StartDate >= StartDate && t.StartDate < dataend).OrderBy(t => t.StartDate).ToList();


            bool viewSecret = System.Web.HttpContext.Current.User.IsInRole("ViewSecret");

            var events = from e in timelines
                         select new EventViewModel
                         {
                             id = e.idTimeLine,
                             datastart = e.StartDate,
                             dataend = e.EndDate,
                             Testo =

                                        string.Format("{0}\nD: {1} {2} {3}",

                                      !viewSecret ? e.Progetto.Titolo : string.IsNullOrEmpty(e.Progetto.DisplayName) ? e.Progetto.Titolo : e.Progetto.DisplayName,
                                        e.Progetto.Director,
                                        //e.Risorsa != null ? "\nRisorsa:  " + e.Risorsa.Cognome + " " + e.Risorsa.Nome : "") :
                                        e.Risorsa != null ? "\n" + e.Risorsa.Cognome + " " + e.Risorsa.Nome + "" : "", string.Format("\n{0} - {1}", e.StartDate.ToShortTimeString(), e.EndDate.ToShortTimeString())),

                             DescrizioneCliente = e.Progetto.Cliente.DescrizioneCliente,
                             Direttore = string.IsNullOrEmpty(e.Director) ? e.Progetto.Director : e.Director,
                             Titolo = e.Progetto.Titolo,
                             Resource = e.idLaboratorio,
                             color = e.Stato.Colore,
                             coloreHtml = ColorTranslator.FromHtml(e.Stato.Colore),
                             Stato = e.idStato
                         };

            //DayPilotScheduler1.EventBackColor 

            DayPilotScheduler1.DataSource = events;
            DayPilotScheduler1.DataStartField = "datastart";
            DayPilotScheduler1.DataEndField = "dataend";
            DayPilotScheduler1.DataIdField = "id";
            DayPilotScheduler1.DataTextField = "Testo";
            DayPilotScheduler1.DataResourceField = "Resource";
            //   DayPilotScheduler1.BeforeCellRender += new BeforeCellRenderEventHandler(DayPilotCalendar1_BeforeCellRender);
            DayPilotScheduler1.BeforeEventRender += new BeforeEventRenderEventHandler(DayPilotScheduler1_BeforeEventRender);
            DayPilotScheduler1.BeforeTimeHeaderRender += new BeforeTimeHeaderRenderEventHandler(DayPilotScheduler2_OnBeforeTimeHeaderRender);
            DayPilotScheduler1.BeforeCellRender += new BeforeCellRenderEventHandler(DayPilotScheduler1_BeforeCellRender);
            //new BeforeTimeHeaderRenderEventHandler(DayPilotScheduler1_OnBeforeTimeHeaderRender);
            DayPilotScheduler1.DataBind();


            MemoryStream img = DayPilotScheduler1.Export(ImageFormat.Jpeg);
            return img;
        }

        private void DayPilotScheduler2_OnBeforeTimeHeaderRender(object sender, BeforeTimeHeaderRenderEventArgs e)
        {
            var englishCulture = new CultureInfo("en-US");


            if (e.Level == 0)
            {
                e.InnerHTML = String.Format("{0} {1} {2} {3}", e.Start.DayOfWeek, e.Start.Day,
                    englishCulture.DateTimeFormat.GetMonthName(e.Start.Month), e.Start.Year);
                //  e.InnerHtml = String.Format("<span \">{0} {1} {2}</span>", e.Start.DayOfWeek, e.Start.Day, CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(e.Start.Month));
            }
            int days = HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["Days"] != null ? Convert.ToInt32(HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["Days"]) : 1;
            int zoomHfrom = HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["zoomHfrom"] != null ? Convert.ToInt32(HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["zoomHfrom"]) : 8;
            int zoomHto = HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["zoomHto"] != null ? Convert.ToInt32(HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["zoomHto"]) : 24;


            if (e.Level == 0)
            {
                e.InnerHTML = String.Format("{0} {1} {2} {3}", e.Start.DayOfWeek, e.Start.Day,
                    englishCulture.DateTimeFormat.GetMonthName(e.Start.Month), e.Start.Year);

            }

            if (e.Level == 0 && days > 1)
            {

                e.InnerHTML = string.Format("{0} {1}", e.Start.DayOfWeek.ToString().Substring(0, 3),
                    e.Start.ToString("MMMM dd,yyyy"));// e.Start.ToString("D"); //e.Start.ToString("MMMM DD dd, yyyy");
            }
            if (days == 1)
            {

                if (e.Level == 2 && e.InnerHTML == e.Start.Hour.ToString())
                {
                    e.InnerHTML = e.Start.Minute.ToString();
                }

            }
            else
            {
                if (e.Level > 0 && e.Start.Hour >= zoomHfrom && e.End.Hour <= zoomHto)
                {
                    if (((DayPilotScheduler)sender).CellDuration > 60)
                    {
                        e.InnerHTML = String.Format("{0}-{1}", e.Start.Hour,
                        e.Start.AddMinutes(((DayPilotScheduler)sender).CellDuration).Hour, e.Start.ToString("HH:mm"), e.Start.AddMinutes(((DayPilotScheduler)sender).CellDuration).ToString("HH:mm"));

                    }
                    if (((DayPilotScheduler)sender).CellDuration == 60)
                    {
                        e.InnerHTML = String.Format("{0}", e.Start.Hour,
                       e.Start.AddMinutes(((DayPilotScheduler)sender).CellDuration).Hour, e.Start.ToString("HH:mm"), e.Start.AddMinutes(((DayPilotScheduler)sender).CellDuration).ToString("HH:mm"));
                    }


                }
            }
        }

        private void DayPilotScheduler1_BeforeEventRender(object sender, BeforeEventRenderEventArgs e)
        {
            //   e.Html = "<span>ciao</span>";// e.Text;

            e.BackgroundColor = e.DataItem["color"] == DBNull.Value ? "" : e.DataItem["color"].ToString();// (string)e.DataItem["color"];


        }


        private void DayPilotScheduler1_OnBeforeTimeHeaderRender(object sender, BeforeTimeHeaderRenderEventArgs e)
        {
            var englishCulture = new CultureInfo("en-US");
            if (e.Level == 0)
            {

                if (e.Level == 0)
                {
                    e.InnerHTML = String.Format("{0} {1} {2} {3}", e.Start.DayOfWeek, e.Start.Day,
                        englishCulture.DateTimeFormat.GetMonthName(e.Start.Month), e.Start.Year);
                }
            }
            int days = HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["Days"] != null ? Convert.ToInt32(HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["Days"]) : 1;
            int zoomHfrom = HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["zoomHfrom"] != null ? Convert.ToInt32(HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["zoomHfrom"]) : 8;
            int zoomHto = HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["zoomHto"] != null ? Convert.ToInt32(HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["zoomHto"]) : 24;

            if (e.Level == 0)
            {
                e.InnerHTML = String.Format("{0} {1} {2} {3}", e.Start.DayOfWeek, e.Start.Day,
                    englishCulture.DateTimeFormat.GetMonthName(e.Start.Month), e.Start.Year);

            }

            if (e.Level == 0 && days > 1)
            {

                //e.InnerHTML = string.Format("{0} {1} {2} {3}", e.Start.DayOfWeek.ToString().Substring(0, 3),
                //    //e.InnerHTML .ToString("MMMM dd,yyyy")
                //    ); 
            }
            if (days <= 5)
            {
                if (days <= 2)
                {
                    if (e.Level == 2 && e.InnerHTML == e.Start.Hour.ToString())
                    {
                        e.ToolTip = e.Start.Minute.ToString();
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
            else
            {
                if (e.Level > 0 && e.Start.Hour >= zoomHfrom && e.End.Hour <= zoomHto)
                {
                    if (((DayPilotScheduler)sender).CellDuration > 60)
                    {
                        e.InnerHTML = String.Format("{0}-{1}", e.Start.Hour,
                        e.Start.AddMinutes(((DayPilotScheduler)sender).CellDuration).Hour, e.Start.ToString("HH:mm"), e.Start.AddMinutes(((DayPilotScheduler)sender).CellDuration).ToString("HH:mm"));

                    }
                    if (((DayPilotScheduler)sender).CellDuration == 60)
                    {
                        e.InnerHTML = String.Format("{0}", e.Start.Hour,
                       e.Start.AddMinutes(((DayPilotScheduler)sender).CellDuration).Hour, e.Start.ToString("HH:mm"), e.Start.AddMinutes(((DayPilotScheduler)sender).CellDuration).ToString("HH:mm"));
                    }


                }
            }
        }
        //private void DayPilotScheduler1_OnBeforeTimeHeaderRender(object sender, BeforeTimeHeaderRenderEventArgs e)
        //{
        //    //style=\"font-weight: bold\


        //    //if (e.Level == 0)
        //    //{
        //    //    e.InnerHTML = String.Format("{0} {1} {2} {3}", e.Start.DayOfWeek, e.Start.Day,
        //    //        CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(e.Start.Month), e.Start.Year);
        //    //}

        //    int days = HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["Days"] != null ? Convert.ToInt32(HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["Days"]) : 1;
        //    int zoomHfrom = HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["zoomHfrom"] != null ? Convert.ToInt32(HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["zoomHfrom"]) : 8;
        //    int zoomHto = HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["zoomHto"] != null ? Convert.ToInt32(HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["zoomHto"]) : 24;


        //    if (e.Level == 0)
        //    {
        //        e.InnerHTML = String.Format("{0} {1} {2} {3}", e.Start.DayOfWeek, e.Start.Day,
        //            CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(e.Start.Month), e.Start.Year);

        //    }
        //    if (e.Level == 0 && days > 1)
        //    {

        //        e.InnerHTML = string.Format("{0} {1}", e.Start.DayOfWeek.ToString().Substring(0, 3),
        //            e.Start.ToString("MMMM dd,yyyy"));// e.Start.ToString("D"); //e.Start.ToString("MMMM DD dd, yyyy");
        //    }
        //    if (days == 1)
        //    {

        //        if (e.Level == 2 && e.InnerHTML == e.Start.Hour.ToString())
        //        {
        //            e.InnerHTML = e.Start.Minute.ToString();
        //        }

        //    }
        //    else
        //    {
        //        if (e.Level > 0 && e.Start.Hour >= zoomHfrom && e.End.Hour <= zoomHto)
        //        {
        //            if (((DayPilotScheduler)sender).CellDuration > 60)
        //            {
        //                e.InnerHTML = String.Format("{0}-{1}", e.Start.Hour,
        //                e.Start.AddMinutes(((DayPilotScheduler)sender).CellDuration).Hour, e.Start.ToString("HH:mm"), e.Start.AddMinutes(((DayPilotScheduler)sender).CellDuration).ToString("HH:mm"));

        //            }
        //            if (((DayPilotScheduler)sender).CellDuration == 60)
        //            {
        //                e.InnerHTML = String.Format("{0}", e.Start.Hour,
        //               e.Start.AddMinutes(((DayPilotScheduler)sender).CellDuration).Hour, e.Start.ToString("HH:mm"), e.Start.AddMinutes(((DayPilotScheduler)sender).CellDuration).ToString("HH:mm"));
        //            }


        //        }
        //    }

        //    //if (e.Level > 0 && e.Start.Hour >= 8)
        //    //    e.InnerHtml = String.Format("<span \">{0}</span>", e.Start.ToString("HH:mm"));
        //    //else if (e.Start.Hour < 8)
        //    //    e.Visible = false;
        //}

        protected void DayPilotScheduler1_BeforeCellRender(object sender, DayPilot.Web.Ui.Events.BeforeCellRenderEventArgs e)
        {

            //   e.IsBusiness = false;
            //e.Html = "<span>ciao</span>";


        }

        protected void DayPilotCalendar1_BeforeCellRender(object sender, DayPilot.Web.Ui.Events.BeforeCellRenderEventArgs e)
        {

            //   e.IsBusiness = false;
            //e.Html = "<span>ciao</span>";


        }





        class Dps : DayPilotScheduler
        {
            public ResourceCollection resultres = new ResourceCollection();
            public List<Holiday> _Resholidays = new List<Holiday>();
            // public List<NationalHolidays> _NationalHolidays = new List<NationalHolidays>();
            public List<Office> _office = new List<Office>();
            public List<Laboratorio> _labs = new List<Laboratorio>();
            public List<Holiday> _HolidayList = new List<Holiday>();
            public ResourceCollection StudioCollection = new ResourceCollection();
            public ResourceCollection TechCollection = new ResourceCollection();
            public ResourceCollection DirsCollection = new ResourceCollection();
            public List<Holiday> _ResHolidays = new List<Holiday>();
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
                var myfilter = ClientState["filter"] == null ? null : JsonConvert.DeserializeObject<MyInitArgs>((string)ClientState["filter"]);
                DateTime _datestart = myfilter != null ? Convert.ToDateTime(myfilter.datestart) : !string.IsNullOrEmpty(HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["datestart"]) ? Convert.ToDateTime(HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["datestart"]) : DateTime.Now.Date;
                int _services = myfilter != null ? myfilter.service : !string.IsNullOrEmpty(HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["IdService"]) ? Convert.ToInt32(HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["IdService"]) : 1;
                int cookiesdaysSE = this.Controller.HttpContext.Request.Cookies["PDaysSE"] != null ? Convert.ToInt32(this.Controller.HttpContext.Request.Cookies["PDaysSE"].Value.Replace("%2C", ",")) : 1;
                int days = HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["Days"] != null ?
    Convert.ToInt32(HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["Days"]) :
      cookiesdaysSE;

                string _viewType = myfilter != null && !string.IsNullOrEmpty(myfilter.viewtype.ToString()) ?
                    myfilter.viewtype.ToString()
                    : HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["ViewType"] != null ?
                        HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["ViewType"]
                        : "";



                string labsarray = myfilter != null && !string.IsNullOrEmpty(myfilter.labsarray.ToString()) ?
                    myfilter.labsarray.ToString() :
                    HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["IdLabs"] != null ?
                        HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["IdLabs"]
                    : this.Controller.HttpContext.Request.Cookies["PLabs"] != null ? this.Controller.HttpContext.Request.Cookies["PLabs"].Value.Replace("%2C", ",") : "";
                List<int> lbidsdetail = string.IsNullOrEmpty(labsarray) ? new List<int>() :
                            labsarray.Split(',').Select(x => Convert.ToInt32(x)).ToList();
                //this._NationalHolidays = uow.NationalHolidays.Where(x => (!x.Fixed && x.EndDate.Year == _datestart.Year) || x.Fixed).ToList();

                _viewType = !string.IsNullOrEmpty(_viewType) ? _viewType : "1";
                if (!string.IsNullOrEmpty(_viewType))
                {

                    switch (_viewType.ToString())
                    {
                        case "1":
                            List<StudioCollectionObj> objList = new List<StudioCollectionObj>();
                            //var parenttest = uow.Laboratori.Where(x => x.IdParent == null).ToList();
                            var objtest = uow.Laboratori.Where(x => x.isActive && x.IdParent != null && (lbidsdetail.Count() > 0 ? lbidsdetail.Contains(x.idLaboratorio) : 1 == 1)).ToList();
                            objList = uow.Laboratori.Where(x => x.isActive && x.IdParent != null && (lbidsdetail.Count() > 0 ? lbidsdetail.Contains(x.idLaboratorio) : 1 == 1)).Select(l =>
                                   new StudioCollectionObj()
                                   {
                                       Abbreviation = l.Descrizione,
                                       Office = l.Office.Description,
                                       Id = l.idLaboratorio.ToString(),
                                       Position = l.Position.ToString(),
                                       IdService = l.IdService.ToString(),
                                       OfficePosition = l.Office.Position,
                                       ServicePosition = l.Service.Position,

                                   }
                                ).OrderBy(l => l.Position).ToList();
                            //    .ForEach(l => {
                            //        l.SelectMany(d => d.ChildStudios).Where(x => x.isActive && (lbidsdetail.Count() > 0 ? lbidsdetail.Contains(x.idLaboratorio) :
                            //x.Service.Description.ToUpper().Contains("ADR"))).ToList().ForEach(k =>
                            //{
                            //    objList.Add(new StudioCollectionObj()
                            //    {
                            //        Abbreviation = k.Office.Description,
                            //        Office = k.Descrizione,
                            //        Id = k.idLaboratorio.ToString(),
                            //        Position = k.Position.ToString(),
                            //        IdService = k.IdService.ToString(),
                            //    });
                            //});
                            //    });


                            foreach (var l in objList.OrderBy(l => l.OfficePosition).ThenBy(l => l.ServicePosition).ThenBy(l => Int32.Parse(l.Position)))
                            {
                                this.resultres.Add(new Resource { Name = l.Abbreviation + " " + l.Office, Id = l.Id });
                            }


                            break;
                        case "2":
                            string labsarraySeng = myfilter != null && !string.IsNullOrEmpty(myfilter.labsarray.ToString()) ?
                             myfilter.labsarray.ToString() :
                             HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["IdLabsSeng"] != null ?
                             HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["IdLabsSeng"]
                             : this.Controller.HttpContext.Request.Cookies["PLabsSeng"] != null ? this.Controller.HttpContext.Request.Cookies["PLabsSeng"].Value.Replace("%2C", ",") : "";
                            lbidsdetail = string.IsNullOrEmpty(labsarraySeng) ? new List<int>() :
                                        labsarraySeng.Split(',').Select(x => Convert.ToInt32(x)).ToList();

                            DateTime dtstart1 = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);
                            DateTime dtend1 = dtstart1.AddDays(1);


                            break;
                        case "3":
                            DateTime dtstart = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);
                            DateTime dtend = dtstart.AddDays(1);
                            var test = uow.Progetti.Where(p => p.TimeLines.Any(t => t.StartDate >= dtstart && t.StartDate < dtend && !t.Deleted)).OrderBy(x => x.Titolo);//.ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();
                            List<Progetto> projects = uow.Progetti.Where(p => p.TimeLines.Any(t => t.StartDate >= dtstart && t.StartDate < dtend && !t.Deleted)).OrderBy(x => x.Titolo).ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();

                            foreach (Progetto l in projects.OrderBy(x => x.Titolo))
                            {
                                this.resultres.Add(new Resource { Name = l.Titolo, Id = l.idProgetto.ToString() });
                            }

                            break;
                        case "4":
                            //DateTime dtstarte = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);
                            //DateTime dtende = dtstarte.AddDays(1);
                            //List<Risorsa> editors = uow.Risorse.Where(x=>x.Active).OrderBy(x => x.Cognome).ThenBy(x=>x.Nome).ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();
                            //var idrese =
                            //    uow.TimeLines.Where(t => t.StartDate >= dtstarte && t.StartDate < dtende && !t.Deleted).Select(x=>x.idEditor)
                            //        //.Select(t => t.idRisorsa)
                            //        .ToList();
                            ////var idrese = tlinese.Select(x => x.idEditor).ToList();
                            //editors = editors.Where(x => idrese.Contains(x.idRisorsa)).ToList();
                            //foreach (Risorsa l in editors)
                            //{
                            //    this.resultres.Add(new Resource { Name = string.Format("{0} {1}", l.Cognome, l.Nome), Id = l.idRisorsa.ToString(), });
                            //}

                            break;
                        default:
                            objList = new List<StudioCollectionObj>();
                            uow.Laboratori.Where(x => x.isActive && x.IdParent == null).GroupBy(x => x.ParentStudio).OrderBy(x => x.Key.Position).ToList()
                                .ForEach(l =>
                                {
                                    l.SelectMany(d => d.ChildStudios).Where(x => x.isActive && (lbidsdetail.Count() > 0 ? lbidsdetail.Contains(x.idLaboratorio) :
                            x.Service.Description.ToUpper().Contains("ADR"))).ToList().ForEach(k =>
                            {
                                objList.Add(new StudioCollectionObj()
                                {
                                    Abbreviation = k.Office.Description,
                                    Office = k.Descrizione,
                                    Id = k.idLaboratorio.ToString(),
                                    Position = k.Position.ToString(),
                                    IdService = k.IdService.ToString(),

                                });
                            });
                                });

                            foreach (var l in objList.OrderBy(l => Int32.Parse(l.Position)))
                            {
                                this.resultres.Add(new Resource { Name = l.Abbreviation + " " + l.Office, Id = l.Id });
                            }

                            break;

                    }
                }
                else
                {

                    //   List<Laboratorio> laboratori = uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList();
                    // List<Laboratorio> laboratori = office == null ? uow.Laboratori.Where(l => l.isActive && l.IdService == _services && (lbidsdetail.Count() > 0 ? lbidsdetail.Contains(l.idLaboratorio) : l.Service.Description.ToUpper().Contains("ADR"))).OrderBy(l => l.Position).ToList() : uow.Laboratori.Where(l => l.isActive && l.IdOffice == user.IdOffice && l.IdService == _services).OrderBy(l => l.Position).ToList();
                    //var laboratori = uow.Laboratori.Where(x => x.isActive && x.IdParent != null
                    //                             && (lbidsdetail.Count() > 0 ? lbidsdetail.Contains(x.idLaboratorio) :
                    //                             x.Service.Description.ToUpper().Contains("ADR"))
                    //                             ).OrderBy(x => x.Position).ToList();


                    List<StudioCollectionObj> objList = new List<StudioCollectionObj>();
                    uow.Laboratori.Where(x => x.isActive && x.IdParent == null).GroupBy(x => x.ParentStudio).OrderBy(x => x.Key.Position).ToList()
                        .ForEach(l =>
                        {
                            l.SelectMany(d => d.ChildStudios).Where(x => x.isActive && (lbidsdetail.Count() > 0 ? lbidsdetail.Contains(x.idLaboratorio) :
                    x.Service.Description.ToUpper().Contains("ADR"))).OrderBy(x => x.Position).ToList().ForEach(k =>
                    {
                        objList.Add(new StudioCollectionObj()
                        {
                            Abbreviation = k.Office.Description,
                            Office = k.Descrizione,
                            Id = k.idLaboratorio.ToString(),
                            Position = k.Position.ToString(),
                            IdService = k.IdService.ToString(),
                        });
                    });
                        });


                    //var labpos = objList.OrderBy(x => x.Position).ToList();
                    //foreach (var l in labpos)
                    //{
                    //    this.resultres.Add(new Resource { Name = l.Abbreviation + " " + l.Office, Id = l.Id });
                    //}
                    foreach (var item in objList.OrderBy(x => x.IdService).ThenBy(x => Int32.Parse(x.Position)))
                    {
                        var newRes = new Resource()
                        {
                            Name = item.Abbreviation + " " + item.Office,
                            Id = item.Id
                        };
                        StudioCollection.Add(newRes);
                        if (this.Resources.FindById(item.Id) == null)
                        {
                            this.Resources.Add(newRes);
                        }
                    }

                    //foreach (var item in resultres)
                    //{
                    //    this.Resources.Add((Resource)item);
                    //}
                }

                //ScrollTo(DateTime.Today.ToUniversalTime());
                Update(CallBackUpdateType.Full);
                // UpdateWithMessage("Welcome!", CallBackUpdateType.Full);
            }
            protected virtual void OnInclueCell(BeforeResHeaderRenderArgs e)
            {
            }
            protected override void OnBeforeTimeHeaderRender(BeforeTimeHeaderRenderArgs e)
            {
                //style=\"font-weight: bold\
                //if (e.Level == 0)
                //{
                //    e.InnerHtml = String.Format("<span style=\"font-weigh:bold\" \">{0} {1} {2}</span>", e.Start.DayOfWeek, e.Start.Day, CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(e.Start.Month));
                //}
                //if (e.Level > 0 && e.Start.Hour >= 8)
                //    e.InnerHtml = String.Format("<span \">{0}</span>", e.Start.ToString("HH:mm"));
                //else if (e.Start.Hour < 8 && e.Level > 0)
                //{
                //    e.InnerHtml = String.Format("<span \">{0}</span>", e.Start.ToString("HH:mm"));
                //    e.Visible = false;
                //}
                var englishCulture = new CultureInfo("en-US");
                if (e.Level == 0)
                {

                     
                        e.InnerHtml = String.Format("{0} {1} {2} {3}", e.Start.DayOfWeek, e.Start.Day,
                            englishCulture.DateTimeFormat.GetMonthName(e.Start.Month), e.Start.Year);
                        //  e.InnerHtml = String.Format("<span \">{0} {1} {2}</span>", e.Start.DayOfWeek, e.Start.Day, CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(e.Start.Month));
                    
                    //  e.InnerHtml = String.Format("<span \">{0} {1} {2}</span>", e.Start.DayOfWeek, e.Start.Day, CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(e.Start.Month));
                }
                int days = this.Days;// HttpUtility.ParseQueryString( HttpContext.Request.UrlReferrer.Query)["Days"] != null ? Convert.ToInt32(HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["Days"]) : 1;
                int zoomHfrom = 9;// HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["zoomHfrom"] != null ? Convert.ToInt32(HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["zoomHfrom"]) : 8;
                int zoomHto = 23;// HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["zoomHto"] != null ? Convert.ToInt32(HttpUtility.ParseQueryString(this.HttpContext.Request.UrlReferrer.Query)["zoomHto"]) : 24;


                if (e.Level == 0)
                {
                    e.InnerHtml = String.Format("{0} {1} {2} {3}", e.Start.DayOfWeek, e.Start.Day,
                        englishCulture.DateTimeFormat.GetMonthName(e.Start.Month), e.Start.Year);

                }

                //if (e.Level == 0 && days > 1)
                //{

                //    e.InnerHtml = string.Format("{0} {1}", e.Start.DayOfWeek.ToString().Substring(0, 3),
                //        e.Start.ToString("MMMM dd,yyyy"));// e.Start.ToString("D"); //e.Start.ToString("MMMM DD dd, yyyy");
                //}
                if (days <= 5)
                {
                    if (days <= 2)
                    {
                        if (e.Level == 2 && e.InnerHtml == e.Start.Hour.ToString())
                        {
                            e.InnerHtml = e.Start.Minute.ToString();
                        }
                    }
                    else
                    {
                        if (e.Level == 2)
                        {
                            e.InnerHtml = "<span style=\"font-size=5px !important;\">" + e.Start.Minute.ToString() + "</span>";
                        }
                    }
                    if (e.Level == 2 && e.InnerHtml == e.Start.Hour.ToString())
                    {
                        e.InnerHtml = e.Start.Minute.ToString();
                    }

                }
                else
                {
                    if (e.Level > 0 && e.Start.Hour >= zoomHfrom && e.End.Hour <= zoomHto)
                    {
                        if (this.CellDuration > 60)
                        {
                            e.InnerHtml = String.Format("{0}-{1}", e.Start.Hour,
                            e.Start.AddMinutes(this.CellDuration).Hour, e.Start.ToString("HH:mm"), e.Start.AddMinutes(this.CellDuration).ToString("HH:mm"));

                        }
                        if (this.CellDuration == 60)
                        {
                            e.InnerHtml = String.Format("{0}", e.Start.Hour,
                           e.Start.AddMinutes(this.CellDuration).Hour, e.Start.ToString("HH:mm"), e.Start.AddMinutes(this.CellDuration).ToString("HH:mm"));
                        }


                    }
                }
            }


            protected override void OnIncludeCell(IncludeCellArgs e)
            {
                if (!ShowWends)
                {
                    if (e.Start.DayOfWeek == DayOfWeek.Saturday || e.Start.DayOfWeek == DayOfWeek.Sunday)
                    {
                        e.Visible = false;
                    }

                }
                // hiding lunch break
                if (e.Start.Hour < 8 || e.Start.Hour >= 23)
                {
                    e.Visible = false;
                }
            }


            protected override void OnBeforeCellRender(BeforeCellRenderArgs e)
            {

            }
            protected override void OnBeforeEventRender(BeforeEventRenderArgs e)
            {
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
                e.Html = HttpUtility.HtmlDecode(e.Html);// "<div style=\"font-weight:bold\">TEST</div>";

                // e.Html = e.Text;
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
                t.EndDate = e.NewEnd.Day != e.NewStart.Day ? new DateTime(e.NewStart.Year, e.NewStart.Month, e.NewStart.Day, 22, 30, 0) : e.NewEnd;
                t.idLaboratorio = Convert.ToInt32(e.NewResource);
                uow.Commit();
                UpdateWithMessage("Event moved.");
                //if (t.idRisorsa == null)
                //{

                //}

                //var busy = uow.TimeLines.Any(
                //    x =>
                //        x.Risorsa.idRisorsa == t.idRisorsa && (x.StartDate >= t.StartDate && x.EndDate <= t.EndDate));
                //if (busy)

                //{
                //    UpdateWithMessage("Sound Engineer already engaged in this period.");
                //}
                //else
                //{
                //    uow.Commit();
                //    UpdateWithMessage("Event moved.");    
                //}



            }


            protected override void OnEventResize(EventResizeArgs ea)
            {
                //new EventManager(Controller).EventMove(ea.Id, ea.NewStart, ea.NewEnd, ea.Resource);
                int id = Convert.ToInt32(ea.Id);
                TimeLine t = uow.TimeLines.Where(tm => tm.idTimeLine == id).FirstOrDefault();
                t.StartDate = (DateTime)ea.NewStart;
                t.EndDate = t.EndDate = ea.NewEnd.Day != ea.NewStart.Day ? new DateTime(ea.NewStart.Year, ea.NewStart.Month, ea.NewStart.Day, 22, 30, 0) : ea.NewEnd;// (DateTime)ea.NewEnd;

                uow.Commit();

                Update();
            }

            protected override void OnEventBubble(EventBubbleArgs e)
            {
                try
                {
                    bool viewSecret = System.Web.HttpContext.Current.User.IsInRole("ViewSecret");

                    int id = Convert.ToInt32(e.Id);
                    TimeLine timeline = uow.TimeLines.Where(t => t.idTimeLine == id).SingleOrDefault();
                    User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                    user.IdOffice = user.IdOffice == 0 ? user.IdOffice = 2 : user.IdOffice;
                    Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();
                    List<WOInfo> WOInfos = new List<WOInfo>();
                    StringBuilder sb = new StringBuilder();
                    sb.Append("<br/><b><u style=\"color:#FFFFFF\">Resources</u></b><br/>");
                    if (timeline.Laboratorio.Descrizione.ToUpper().Contains("MIX"))
                    {

                        e.BubbleHtml = string.Format("<span style=\"background-color:#e9e9e9;font-color:#000 !important;\">WO#: {9}<br/>{0}<br/>{1} - {2}<br/>Direttore: {3}<br/>{4}{10}<br/>Risorsa: {5}{6}<br/>{7}<br/>{8}</span>",
                                        timeline.Progetto.Cliente.DescrizioneCliente,
                                        timeline.StartDate.ToShortTimeString(),
                                        timeline.EndDate.ToShortTimeString(),
                                        string.IsNullOrEmpty(timeline.Director) ? timeline.Progetto.Director : timeline.Director,
                                        !viewSecret ? timeline.Progetto.Titolo : string.IsNullOrEmpty(timeline.Progetto.DisplayName) ? timeline.Progetto.Titolo : timeline.Progetto.DisplayName,
                                        // timeline.Progetto.Titolo,
                                        timeline.Risorsa != null ? timeline.Risorsa.Cognome + " " + timeline.Risorsa.Nome : "",
                                        timeline.idQualityChecker != null ? "Q.C.: " + timeline.QualityChecker.Cognome + " " + timeline.QualityChecker.Nome : "",
                                        timeline.DeliverDate != null ? "<u>Delivery Date:" + timeline.DeliverDate.Value.ToString("dd/MM/yyyy") + "</u>: " : "",
                                        timeline.Note != null ? "<b>-- Special Instruction --</b> <br/> " + timeline.Note : "",
                                        id.ToString(),
                                        !string.IsNullOrEmpty(timeline.Progetto.DisplayName) ? "<br/>" + timeline.Progetto.DisplayName : "");
                    }
                    else
                    {
                        e.BubbleHtml = string.Format("<span style=\"background-color:color:#e9e9e9;font-color:#FFF !important;\">WO#:{7} <br/> {0}{9}<br/>{1} - {2}<br/>Direttore: {3}<br/>{4}<br/>Risorsa: {5}{8}<br/>{6}</span>",
                                            timeline.Progetto.Cliente.DescrizioneCliente,
                                            timeline.StartDate.ToShortTimeString(),
                                            timeline.EndDate.ToShortTimeString(),
                                        string.IsNullOrEmpty(timeline.Director) ? timeline.Progetto.Director : timeline.Director,

                                        //timeline.Progetto.Director,
                                        !viewSecret ? timeline.Progetto.Titolo : string.IsNullOrEmpty(timeline.Progetto.DisplayName) ? timeline.Progetto.Titolo : timeline.Progetto.DisplayName,

                                            // timeline.Progetto.Titolo,
                                            timeline.Risorsa != null ? timeline.Risorsa.Cognome + " " + timeline.Risorsa.Nome : "",
                                             timeline.Note != null ? "<b>-- Special Instruction --</b> <br/> " + timeline.Note : "",
                                             id.ToString(),
                                             timeline.TransferDetails.Any(x => x.OnnlySource) ? "<br/>Source: " + timeline.TransferDetails.Where(x => x.OnnlySource).Last().source + " " + timeline.TransferDetails.Where(x => x.OnnlySource).Last().path : "",
                                             !string.IsNullOrEmpty(timeline.Progetto.DisplayName) ? "<br/>" + timeline.Progetto.DisplayName : ""
                                             );

                    }
                    //if (timeline.Laboratorio.IdOffice == 1)
                    //{
                    //}
                    //else
                    //{
                    //    if (timeline.Laboratorio.IdOffice == 2)
                    //    {
                    //        RetrieveWOInfoMilan.RetrieveWOInfo rwiInfo = new RetrieveWOInfoMilan.RetrieveWOInfo();
                    //        var resMI = rwiInfo.GetInfo(timeline.StartDate, timeline.EndDate, timeline.idProgetto).ToList();
                    //        if (resMI.Count > 0)
                    //        {
                    //            sb.Append("<br/><table style=\"width:100%\">");
                    //            sb.Append("<tr><th style=\"color:#FFFFFF\">Resource</th><th style=\"color:#FFFFFF\">Lines</th></tr>");
                    //        }
                    //        foreach (var item in resMI)
                    //        {
                    //            sb.Append(string.Format("<tr><td style=\"color:#FFFFFF\">{0}&nbsp;</td><td style=\"text-aling:right;color:#FFFFFF\">{1}</td></tr>", item.Resource, item.Lines));
                    //        }

                    //        if (resMI.Count > 0)
                    //        {
                    //            sb.Append("</table>");
                    //            e.BubbleHtml += sb.ToString();

                    //        }


                    //    }

                    //}
                }
                catch (Exception ex)
                {

                    Logger.Instance.Error($"{System.Web.HttpContext.Current.Request.Url} {ex.Message}");
                }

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
                User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                tl.IdUser = user.IdUtente;
                uow.TimeLines.Add(tl);
                uow.Commit();
                UpdateWithMessage("New event created", CallBackUpdateType.EventsOnly);
            }

            protected override void OnFinish()
            {
                // only load the data if an update was requested by an Update() call
                //if (UpdateType == CallBackUpdateType.None)
                //{
                //    return;
                //}
                User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();

                string cookiezoomHfrom = null;
                string cookiezoomHto = null;
                int cookiesdays = 7;
                string labsarray = "";
                string mystudio = string.Empty;
                string _viewType = HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["ViewType"] != null ?
                                          HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["ViewType"]
                                          : null;
                bool usecookies = HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["usecookies"] != null ?
                   Convert.ToBoolean(HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["usecookies"])
                   : true;
                var myfilter = ClientState["filter"] == null ? null : JsonConvert.DeserializeObject<MyInitArgs>((string)ClientState["filter"]);
                int zoomHfrom = HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["zoomHfrom"] != null
                    && HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["zoomHfrom"] != "undefined" ? Convert.ToInt32(HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["zoomHfrom"]) : (cookiezoomHfrom != null && cookiezoomHfrom != "") ? Convert.ToInt32(cookiezoomHfrom) : 8;
                int zoomHto = HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["zoomHto"] != null
                    && HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["zoomHto"] != "undefined" ? Convert.ToInt32(HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["zoomHto"]) : (cookiezoomHto != null && cookiezoomHto != "") ? Convert.ToInt32(cookiezoomHto) : 24;
                int days = HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["Days"] != null ?
                    Convert.ToInt32(HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["Days"]) :
                      cookiesdays;
                switch (_viewType)
                {
                    case "2":
                        string cookiezoomHfromSE = this.Controller.HttpContext.Request.Cookies["PzoomHfromSE"] != null ? (this.Controller.HttpContext.Request.Cookies["PzoomHfromSE"].Value != "" ? this.Controller.HttpContext.Request.Cookies["PzoomHfromSE"].Value : "") : null;
                        string cookiezoomHtoSE = this.Controller.HttpContext.Request.Cookies["PzoomHtoSE"] != null ? (this.Controller.HttpContext.Request.Cookies["PzoomHtoSE"].Value != "" ? this.Controller.HttpContext.Request.Cookies["PzoomHtoSE"].Value : "") : null;
                        int cookiesdaysSE = this.Controller.HttpContext.Request.Cookies["PDaysSE"] != null ? Convert.ToInt32(this.Controller.HttpContext.Request.Cookies["PDaysSE"].Value.Replace("%2C", ",")) : 1;

                        cookiezoomHfrom = cookiezoomHfromSE;
                        cookiezoomHto = cookiezoomHtoSE;
                        cookiesdays = cookiesdaysSE;

                        labsarray =
                                  usecookies && this.Controller.HttpContext.Request.Cookies["PLabsSeng"] != null ?
                                      this.Controller.HttpContext.Request.Cookies["PLabsSeng"].Value.Replace("%2C", ",")
                                      : HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["IdLabsSeng"] != null ?
                                      HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["IdLabsSeng"]
                                  : "";

                        break;

                    case "4":
                        string cookiezoomHfromEditor = this.Controller.HttpContext.Request.Cookies["PzoomHfromEditor"] != null ? (this.Controller.HttpContext.Request.Cookies["PzoomHfromEditor"].Value != "" ? this.Controller.HttpContext.Request.Cookies["PzoomHfromEditor"].Value : "") : null;
                        string cookiezoomHtoEditor = this.Controller.HttpContext.Request.Cookies["PzoomHtoEditor"] != null ? (this.Controller.HttpContext.Request.Cookies["PzoomHtoEditor"].Value != "" ? this.Controller.HttpContext.Request.Cookies["PzoomHtoEditor"].Value : "") : null;
                        int cookiesdaysEditor = this.Controller.HttpContext.Request.Cookies["PDaysEditor"] != null ? Convert.ToInt32(this.Controller.HttpContext.Request.Cookies["PDaysEditor"].Value.Replace("%2C", ",")) : 1;

                        cookiezoomHfrom = cookiezoomHfromEditor;
                        cookiezoomHto = cookiezoomHtoEditor;
                        cookiesdays = cookiesdaysEditor;

                        labsarray =
                                 usecookies && this.Controller.HttpContext.Request.Cookies["PLabsEditor"] != null ?
                                     this.Controller.HttpContext.Request.Cookies["PLabsEditor"].Value.Replace("%2C", ",")
                                     : HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["IdLabsEng"] != null ?
                                     HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["IdLabsSeng"]
                                 : "";

                        break;
                    default:
                        string cookiezoomHfromStudio = this.Controller.HttpContext.Request.Cookies["PzoomHfrom"] != null ? (this.Controller.HttpContext.Request.Cookies["PzoomHfrom"].Value != "" ? this.Controller.HttpContext.Request.Cookies["PzoomHfrom"].Value : "") : null;
                        string cookiezoomHtoStudio = this.Controller.HttpContext.Request.Cookies["PzoomHto"] != null ? (this.Controller.HttpContext.Request.Cookies["PzoomHto"].Value != "" ? this.Controller.HttpContext.Request.Cookies["PzoomHto"].Value : "") : null;
                        int cookiesdaysStudio = this.Controller.HttpContext.Request.Cookies["PDays"] != null ? Convert.ToInt32(this.Controller.HttpContext.Request.Cookies["PDays"].Value.Replace("%2C", ",")) : 1;

                        cookiezoomHfrom = cookiezoomHfromStudio;
                        cookiezoomHto = cookiezoomHtoStudio;
                        cookiesdays = cookiesdaysStudio;

                        labsarray =
                                  usecookies && this.Controller.HttpContext.Request.Cookies["PLabs"] != null ?
                                      this.Controller.HttpContext.Request.Cookies["PLabs"].Value.Replace("%2C", ",")
                                      : HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["IdLabs"] != null ?
                                      HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["IdLabs"]
                                  : "";


                        break;
                }
                days = HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["Days"] != null ?
                   Convert.ToInt32(HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["Days"]) :
                     cookiesdays;
                StartDate = !string.IsNullOrEmpty(HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["datestart"]) ?
                  Convert.ToDateTime(HttpUtility.ParseQueryString(this.Controller.HttpContext.Request.UrlReferrer.Query)["datestart"]).Date : DateTime.Now.Date;
                switch (UpdateType)
                {
                    case CallBackUpdateType.None:
                        var est = Events;
                        break;
                    case CallBackUpdateType.Auto:
                        break;
                    default:
                        if (HeaderColumns.Count == 0)
                        {
                            CornerHtml = String.Format("<div style='padding:5px; font-weight: bold; font-size:22px; text-align:center'>{0}</div>", Calendar.GetYear(StartDate));
                        }
                        // DateTime start = StartDate;// DynamicLoading ? ViewPort.Start : StartDate;

                        List<int> lablist = new List<int>();
                        lablist = string.IsNullOrEmpty(labsarray) ? new List<int>() : labsarray.Split(',').Select(int.Parse).ToList();
                        DateTime start = StartDate.Date;
                        DateTime end = start.AddDays(days);
                        List<TimeLine> timelines = new List<TimeLine>();
                        timelines =
                            uow.TimeLines.Include(x => x.Progetto).AsNoTracking().Where(x => x.StartDate >= start && x.EndDate <= end && (viewdeleted ? 1 == 1 : !x.Deleted)
                            && (lablist.Count() > 0 ? lablist.Contains(x.idLaboratorio) : 1 == 1)).ToList();

                        if (stdate != null)
                        {
                            start =
                                Convert.ToDateTime(stdate);
                        }
                        List<TimeLine> tls = timelines.ToList();
                        if (!string.IsNullOrEmpty(mystudio))
                        {
                            tls = tls.Where(x => x.Laboratorio.Descrizione.ToUpper() == mystudio).ToList();
                        }
                        List<EventViewModel> events = new List<EventViewModel>();
                        List<int> list = new List<int>();

                        foreach (Resource item in resultres)
                        {
                            if (!this.Resources.Contains(item))
                            {
                                if (!list.Contains(Convert.ToInt32(item.Id)))
                                {
                                    list.Add(Convert.ToInt32(item.Id));

                                }
                            }
                        }

                        foreach (var item in resultres)
                        {
                            this.Resources.Add((Resource)item);
                        }
                        _viewType = string.IsNullOrEmpty(_viewType) ? "1" : _viewType;
                        bool viewSecret = System.Web.HttpContext.Current.User.IsInRole("ViewSecret");
                        events = tls.Select(e => new EventViewModel()
                        {
                            deleted = e.Deleted,
                            id = e.idTimeLine,
                            datastart = e.StartDate,
                            dataend = e.EndDate,

                            Testo = string.Format("<br/><span style=\"color:#FFF;font-size:14px !Important\">{7}{0}<br/>{1} - {2}<br/>Direttore: {3}<br/>{4}{5}<br/>{6}</span>",
                                                     e.Progetto.Cliente.DescrizioneCliente,
                                                     e.StartDate.ToShortTimeString(),
                                                     e.EndDate.ToShortTimeString(),
                                                    string.IsNullOrEmpty(e.Director) ? e.Progetto.Director : e.Director,
                                                      System.Web.HttpContext.Current.Session["ViewType"] != null ?
                                                         System.Web.HttpContext.Current.Session["ViewType"].ToString() == "1" ?

                                                          !viewSecret ? e.Progetto.Titolo : string.IsNullOrEmpty(e.Progetto.DisplayName) ? e.Progetto.Titolo : e.Progetto.DisplayName :

                                                                 "<b><u style='font-size:14px;'>" + e.Laboratorio.Descrizione + "</u></b>" :
                                                                 !viewSecret ? e.Progetto.Titolo : string.IsNullOrEmpty(e.Progetto.DisplayName) ? e.Progetto.Titolo : e.Progetto.DisplayName,
                                                                   System.Web.HttpContext.Current.Session["ViewType"] != null ?
                                                         System.Web.HttpContext.Current.Session["ViewType"].ToString() == "1" ?
                                                     e.Risorsa != null ? "<br/>" + e.Risorsa.Cognome + " " + e.Risorsa.Nome : "" :
                                                     System.Web.HttpContext.Current.Session["ViewType"].ToString() == "2" ? "<br/>Project:  " + (!viewSecret ? e.Progetto.Titolo : string.IsNullOrEmpty(e.Progetto.DisplayName) ? e.Progetto.Titolo : e.Progetto.DisplayName) + " " :
                                                                     e.Risorsa != null ? "<br/> " + e.Risorsa.Cognome + " " + e.Risorsa.Nome : "" : e.Risorsa != null ? "<br/>" + e.Risorsa.Cognome + " " + e.Risorsa.Nome : "",
                                                     e.Laboratorio.Descrizione.ToUpper().Contains("MIX") ?
                                                             e.idQualityChecker != null ? "Q.C:  " + e.QualityChecker.Cognome + " " + e.QualityChecker.Nome + (e.Note != null ? " <u>-- Special Instruction --</u> " : "") : e.Note != null ? "-- Special Instruction -- " : ""
                                                      : e.Note != null ? "-- Special Instruction -- " : "",
                            e.TransferDetails.Any(x => x.OnnlySource) ? "Source: " + e.TransferDetails.Where(x => x.OnnlySource).Last().source + " " + e.TransferDetails.Where(x => x.OnnlySource).Last().path + "<br/>" : ""
                            ),
                            DescrizioneCliente = e.Progetto.Cliente.DescrizioneCliente,
                            Direttore = string.IsNullOrEmpty(e.Director) ? e.Progetto.Director : e.Director,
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
                        }).ToList();

                        CellDuration = days == 1 ? 30 : days > 1 ? 30 : days < 8 ? 90 : 180;
                        Events = events;
                        //Links = new LinkCollection();
                        //var lk = events.GroupBy(e => new { e.idProgetto}).ToList();
                        //foreach (var l in lk)
                        //{
                        //    if (l.ToList().Count() > 1)
                        //    {
                        //        //string addlink = string.Join(",", l.ToList());

                        //        Links.Add(l.Min(x => x.id).ToString(), l.Max(x => x.id).ToString());

                        //    }
                        //}
                        //if (days == 1 && TimeHeaders.Count == 2)
                        //{
                        //    var ths = TimeHeaders;

                        //    TimeHeaders = new TimeHeaderCollection
                        //    {
                        //        ths[0],
                        //        new DayPilot.Web.Mvc.TimeHeader(GroupBy.Hour),
                        //        ths[1]
                        //    };
                        //}
                        string TimezoneId =
                System.Configuration.ConfigurationManager.AppSettings
                [System.Threading.Thread.CurrentThread.CurrentCulture.Name];

                        for (int conta = 1; conta < days; conta++)
                        {
                            DateTime appo = start.AddDays(conta);
                            DateTime newdate = new DateTime(appo.Year, appo.Month, appo.Day, 0, 0, 0);
                            Separators.Add(new Separator()
                            {
                                Color = System.Drawing.Color.Black,
                                Width = 2,
                                Location = TimeZoneInfo.ConvertTime(newdate, TimeZoneInfo.FindSystemTimeZoneById("Central Europe Standard Time"))
                            });

                        }
                        if (days <= 7 && TimeHeaders.Count == 2)
                        {
                            var ths = TimeHeaders;

                            TimeHeaders = new TimeHeaderCollection
                            {
                                ths[0],
                                new DayPilot.Web.Mvc.TimeHeader(GroupBy.Hour),
                                ths[1]
                            };
                        }
                        DataStartField = "datastart";
                        DataEndField = "dataend";
                        DataTextField = "Testo";
                        DataIdField = "id";
                        DataResourceField = "Resource";
                        BusinessBeginsHour = 8;
                        BusinessEndsHour = 23;
                        DataTagFields = "id, Testo, Resource";
                        //Days = days;
                        break;
                }





            }

            protected override void OnCommand(CommandArgs e)
            {
                User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();
                switch (e.Command)
                {
                    case "viewdeleted":
                        viewdeleted = ((bool)e.Data);
                        UpdateWithMessage("Loading, wait.....", CallBackUpdateType.Full);
                        break;
                    case "ShowWends":
                        ShowWends = ((bool)e.Data);
                        UpdateWithMessage("Loading, wait.....", CallBackUpdateType.Full);
                        break;
                    case "reload":
                        OnFinish();
                        break;
                    case "filter":
                        Update();
                        break;
                    case "refreshsingle":
                        string string_id = (string)e.Data["id"];
                        //StartDate = new DateTime(((DateTime)e.Data).Year, ((DateTime)e.Data).Month, ((DateTime)e.Data).Day);
                        //UpdateWithMessage("Refreshed");
                        Update(CallBackUpdateType.EventsOnly);
                        break;
                    case "refresh":
                        //StartDate = new DateTime(((DateTime)e.Data).Year, ((DateTime)e.Data).Month, ((DateTime)e.Data).Day);
                        //UpdateWithMessage("Refreshed");
                        UpdateWithMessage("Loading, wait.....", CallBackUpdateType.EventsOnly);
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
                            EventInfo ei = SelectedEvents[0];
                            SelectedEvents.RemoveAt(0);
                            UpdateWithMessage("Event removed from selection: " + ei.Text, CallBackUpdateType.Full);
                        }

                        break;
                    case "move":
                        UpdateWithMessage("Event moved, wait.....", CallBackUpdateType.Full);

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
                        user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                        office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();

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
                                    DateTime dtstart1 = StartDate;
                                    DateTime dtend1 = dtstart1.AddDays(1);
                                    List<Risorsa> resources = uow.Risorse.OrderBy(x => x.Cognome).ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();
                                    var tlines =
                                        uow.TimeLines.Where(t => t.StartDate >= dtstart1 && t.StartDate < dtend1 && !t.Deleted)
                                            //.Select(t => t.idRisorsa)
                                            .ToList();
                                    var idres = tlines.Select(x => x.idRisorsa).ToList();
                                    resources = resources.Where(x => idres.Contains(x.idRisorsa)).ToList();
                                    resultres = new ResourceCollection();
                                    foreach (Risorsa l in resources)
                                    {
                                        resultres.Add(new Resource { Name = string.Format("{0} {1}", l.Cognome, l.Nome), Id = l.idRisorsa.ToString() });
                                    }

                                    int risorse = this.Resources.Count;
                                    for (int i = 0; i < risorse; i++)
                                    {
                                        this.Resources.Remove(this.Resources[0]);
                                    }
                                    foreach (Resource newResource in resultres)
                                    {
                                        this.Resources.Add(newResource);
                                    }
                                    break;
                                case "3":
                                    DateTime dtstart = StartDate;
                                    DateTime dtend = dtstart.AddDays(1);
                                    var test = uow.Progetti.Where(p => p.TimeLines.Any(t => t.StartDate >= dtstart && t.StartDate < dtend && !t.Deleted)).OrderBy(x => x.Titolo);//.ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();
                                    List<Progetto> projects = uow.Progetti.Where(p => p.TimeLines.Any(t => t.StartDate >= dtstart && t.StartDate < dtend && !t.Deleted)).OrderBy(x => x.Titolo).ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();
                                    resultres = new ResourceCollection();
                                    foreach (Progetto l in projects)
                                    {
                                        resultres.Add(new Resource { Name = l.Titolo, Id = l.idProgetto.ToString() });
                                    }

                                    int prjs = this.Resources.Count;
                                    for (int i = 0; i < prjs; i++)
                                    {
                                        this.Resources.Remove(this.Resources[0]);
                                    }
                                    foreach (Resource newResource in resultres)
                                    {
                                        this.Resources.Add(newResource);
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

                        UpdateWithMessage("Loading, wait.....", CallBackUpdateType.Full);
                        //Update(CallBackUpdateType.Full);
                        break;
                    case "navigate_next":
                        parsedate = Convert.ToDateTime(e.Data.ToString().Split('T')[0]).AddDays(1);
                        StartDate = StartDate.AddDays(1); // new DateTime(parsedate.Year, parsedate.Month, parsedate.Day);
                        resultres = new ResourceCollection();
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
                                    DateTime dtstart1 = StartDate;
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

                                    int risorse = this.Resources.Count;
                                    for (int i = 0; i < risorse; i++)
                                    {
                                        this.Resources.Remove(this.Resources[0]);
                                    }
                                    foreach (Resource newResource in resultres)
                                    {
                                        this.Resources.Add(newResource);
                                    }
                                    break;
                                case "3":
                                    DateTime dtstart = StartDate;
                                    DateTime dtend = dtstart.AddDays(1);
                                    var test = uow.Progetti.Where(p => p.TimeLines.Any(t => t.StartDate >= dtstart && t.StartDate < dtend && !t.Deleted)).OrderBy(x => x.Titolo);//.ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();
                                    List<Progetto> projects = uow.Progetti.Where(p => p.TimeLines.Any(t => t.StartDate >= dtstart && t.StartDate < dtend && !t.Deleted)).OrderBy(x => x.Titolo).ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();

                                    foreach (Progetto l in projects)
                                    {
                                        resultres.Add(new Resource { Name = l.Titolo, Id = l.idProgetto.ToString() });
                                    }

                                    int prjs = this.Resources.Count;
                                    for (int i = 0; i < prjs; i++)
                                    {
                                        this.Resources.Remove(this.Resources[0]);
                                    }
                                    foreach (Resource newResource in resultres)
                                    {
                                        this.Resources.Add(newResource);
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
                        UpdateWithMessage("Loading, wait.....", CallBackUpdateType.Full);
                        //Update(CallBackUpdateType.Full);
                        break;
                    case "navigate_prev":



                        parsedate = Convert.ToDateTime(e.Data.ToString().Split('T')[0]).AddDays(-1);

                        StartDate = StartDate.AddDays(-1);//new DateTime(parsedate.Year, parsedate.Month, parsedate.Day));

                        DateTime endd = StartDate.AddDays(1);
                        user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                        office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();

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
                                    DateTime dtstart1 = StartDate;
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

                                    int risorse = this.Resources.Count;
                                    for (int i = 0; i < risorse; i++)
                                    {
                                        this.Resources.Remove(this.Resources[0]);
                                    }
                                    foreach (Resource newResource in resultres)
                                    {
                                        this.Resources.Add(newResource);
                                    }
                                    break;
                                case "3":
                                    DateTime dtstart = StartDate;
                                    DateTime dtend = dtstart.AddDays(1);
                                    var test = uow.Progetti.Where(p => p.TimeLines.Any(t => t.StartDate >= dtstart && t.StartDate < dtend && !t.Deleted)).OrderBy(x => x.Titolo);//.ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();
                                    List<Progetto> projects = uow.Progetti.Where(p => p.TimeLines.Any(t => t.StartDate >= dtstart && t.StartDate < dtend && !t.Deleted)).OrderBy(x => x.Titolo).ToList(); //.Where(x => x.Timelines.Any(t => t.StartDate >= dt && t.StartDate< dt.AddDays(1))).OrderBy(x => x.Cognome).ToList();

                                    foreach (Progetto l in projects)
                                    {
                                        resultres.Add(new Resource { Name = l.Titolo, Id = l.idProgetto.ToString() });
                                    }

                                    int prjs = this.Resources.Count;
                                    for (int i = 0; i < prjs; i++)
                                    {
                                        this.Resources.Remove(this.Resources[0]);
                                    }
                                    foreach (Resource newResource in resultres)
                                    {
                                        this.Resources.Add(newResource);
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
                        //  System.Web.HttpContext.Current.Session["Litarisorse"] = resultres;
                        //var timelinesp = uow.TimeLines.Where(t => t.StartDate >= StartDate && t.StartDate <= endd).OrderBy(t => t.StartDate).ToList();
                        //var eventsp = from evs in timelinesp
                        //              select new EventViewModel
                        //              {
                        //                  id = evs.idTimeLine,
                        //                  datastart_str = evs.StartDate.ToShortDateString(),
                        //                  dataend_str = evs.EndDate.ToShortDateString(),
                        //                  Testo = string.Format("<span style=\"color:#FFF\">{0}<br/>{1} - {2}<br/>Direttore: {3}<br/>{4}<br/>{5}</span>", evs.Progetto.Cliente.DescrizioneCliente, evs.StartDate.ToShortTimeString(), evs.EndDate.ToShortTimeString(), evs.Progetto.Director, evs.Progetto.Titolo, evs.Note != null ? "-- Special Instruction -- " : ""),
                        //                  DescrizioneCliente = evs.Progetto.Cliente.DescrizioneCliente,
                        //                  Direttore = evs.Progetto.Director,
                        //                  Titolo = evs.Progetto.Titolo,
                        //                  Resource = evs.idLaboratorio,
                        //                  color = evs.Stato.Colore
                        //              };

                        //Events = eventsp;

                        ////DataStartField = "datastart";
                        ////DataEndField = "dataend";
                        //DataStartField = "datastart_str";
                        //DataEndField = "dataend_str";
                        //DataTextField = "Testo";
                        //DataIdField = "id";
                        //DataResourceField = "Resource";

                        //DataTagFields = "id, Testo, Resource";
                        UpdateWithMessage("Loading, wait.....", CallBackUpdateType.Full);
                        break;
                    case "navigate_to":


                        //Redirect("../../Scheduler/Index?Days="+e.Data.ToString());

                        parsedate = StartDate.AddDays(Convert.ToInt32(e.Data.ToString()));
                        DateTime start = StartDate;
                        DateTime end = StartDate.AddDays(Convert.ToInt32(e.Data.ToString()));

                        //Separators.Clear();
                        //Separators.Add(DateTime.Now, Color.Red);
                        //start, end, (string)ClientState["filter"]

                        var timelines = uow.TimeLines.Where(t => t.StartDate >= start && t.StartDate <= end && !t.Deleted).OrderBy(t => t.StartDate).ToList();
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
                                         Testo = string.Format("<span style=\"color:#FFF;font-size:14px !Important\">{0}<br/>{1} - {2}<br/>Direttore: {3}<br/>{4}<br/>{5}</span>", evs.Progetto.Cliente.DescrizioneCliente, evs.StartDate.ToShortTimeString(), evs.EndDate.ToShortTimeString(), evs.Progetto.Director, evs.Progetto.Titolo, evs.Note != null ? "-- Special Instruction -- " : ""),
                                         DescrizioneCliente = evs.Progetto.Cliente.DescrizioneCliente,
                                         Direttore = !string.IsNullOrEmpty(evs.Director) ? evs.Director : evs.Progetto.Director,
                                         Titolo = evs.Progetto.Titolo,
                                         Resource = evs.idLaboratorio,
                                         color = evs.Stato.Colore
                                     };

                        Events = events;

                        //DataStartField = "datastart";
                        //DataEndField = "dataend";
                        DataStartField = "datastart_str";
                        DataEndField = "dataend_str";
                        DataTextField = "Testo";
                        DataIdField = "id";
                        DataResourceField = "Resource";

                        DataTagFields = "id, Testo, Resource";

                        UpdateWithMessage("Loading, wait.....", CallBackUpdateType.Full);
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
                        if (t.idStato == (int)StatusEnum.CLOSED)
                        {
                            UpdateWithMessage("WO PAYED, can't delete");
                        }
                        uow.TimeLines.Remove(t);
                        uow.Commit();
                        Update(CallBackUpdateType.Full);
                        //UpdateWithMessage("Item deleted successfully");
                        break;

                }
            }



        }

        public void loadresources()
        {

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

                //Then return List of string(txtItems) as result

                //String dbValues;

                //foreach (DataRow row in dt.Rows)
                //{
                //    result.Add(new MyClass(Convert.ToInt32(row["id"]), row["Nominativo"].ToString().ToUpper()));

                //}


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

        public JsonResult GetInfo()
        {
            DateTime startdate = DateTime.Now.AddMonths(-3);
            string[] exclude = new string[] { "FERIE", "ASSENZA" };
            User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
            Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();
            //DateTime now = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);
            DateTime now = new DateTime(2017, 7, 1);
            //var tlines =
            //    uow.TimeLines.Where(t => t.StartDate >= now).GroupBy(t => t.idProgetto).Select(g => g.Key).ToList();
            var tlines = office != null ?
              uow.TimeLines.Where(t => t.StartDate >= now && t.Laboratorio.IdOffice == office.IdOffice).GroupBy(t => t.idProgetto).Select(g => g.Key).ToList() :
              uow.TimeLines.Where(t => t.StartDate >= now).GroupBy(t => t.idProgetto).Select(g => g.Key).ToList();
            var
                //result = uow.Progetti.Where(p => tlines.Contains(p.idProgetto) && p.IsActive && !p.Titolo.ToUpper().Contains("FERIE") && !p.Titolo.ToUpper().Contains("ASSENZA") && (!p.WO_Number.Contains("SDIRO") && !p.WO_Number.Contains("SDIIT")))
                result = uow.Progetti.Where(p => p.CreationDate >= startdate && p.IsActive && !p.Titolo.ToUpper().Contains("FERIE") && !p.Titolo.ToUpper().Contains("ASSENZA") && (!p.WO_Number.Contains("SDIRO") && !p.WO_Number.Contains("SDIIT")) && !p.Titolo.ToUpper().Contains("CREW"))
                        .Count();
            //uow.Progetti.Where(p => tlines.Contains(p.idProgetto) && p.IsActive && !p.Titolo.ToUpper().Contains("FERIE") && !p.Titolo.ToUpper().Contains("ASSENZA") && p.WO_Number.Length < 5).Count();

            return Json(result);

        }

        public JsonResult NavCodeMissed()
        {
            DateTime startdate = DateTime.Now.AddMonths(-3);
            User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
            Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();
            string[] exclude = new string[] { "FERIE", "ASSENZA", "FESTIVITA'", "CREW" };
            //DateTime now = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);
            DateTime now = new DateTime(2017, 7, 1);
            var tlines = office != null ?
                uow.TimeLines.Where(t => t.StartDate >= now && t.Laboratorio.IdOffice == office.IdOffice).GroupBy(t => t.idProgetto).Select(g => g.Key).ToList() :
                uow.TimeLines.Where(t => t.StartDate >= now).GroupBy(t => t.idProgetto).Select(g => g.Key).ToList();
            var

                result = uow.Progetti.Where(p => p.CreationDate >= startdate && p.IsActive && !p.Titolo.ToUpper().Contains("FERIE")
                    && !p.Titolo.ToUpper().Contains("ASSENZA") && !p.Titolo.ToUpper().Contains("FESTIVIT") && !p.Titolo.ToUpper().Contains("CREW")
                    && (!p.WO_Number.Contains("SDIRO") && !p.WO_Number.Contains("SDIIT"))).OrderBy(p => p.Titolo)
                    .Select(x => new { Id = x.idProgetto, Description = x.Titolo + " #Code:" + x.WO_Number, Office = x.Office != null ? x.Office.Description : "" });

            return Json(result);
        }

        public JsonResult GetEventsSoundEngineer2(int idrisorsa, int month, int year)
        {
            //CultureInfo ci = new System.Globalization.CultureInfo("it-IT");
            //ci.DateTimeFormat.LongTimePattern = "HH:mm";
            //Thread.CurrentThread.CurrentCulture = ci;
            // DateTime date = datetime != null ? DateTime.ParseExact(datetime.Value.ToShortDateString(), "dd/MM/yyyy", null) : DateTime.Now;//datetime.Value: DateTime.Now;// DateTime.ParseExact(data, "dd/MM/yyyy", null);
            //DateTime date = Convert.ToDateTime(data);//DateTime.Now);

            var firstDayOfMonth = new DateTime(year, month, 1);
            var lastDayOfMonth = firstDayOfMonth.AddMonths(1).AddDays(-1);
            Risorsa risorsa = uow.Risorse.Where(x => x.idRisorsa == idrisorsa).SingleOrDefault();
            var eventListq = from e in uow.TimeLines.Where(t => !t.Deleted).OrderBy(t => t.StartDate)
                             where e.idRisorsa == risorsa.idRisorsa && (e.StartDate >= firstDayOfMonth && e.EndDate <= lastDayOfMonth && !e.Deleted)

                             select new eventcalendar()
                             {
                                 id = e.idTimeLine,
                                 title = e.Progetto.Titolo,
                                 start = e.StartDate,// new DateTime(e.StartDate.Year,e.StartDate.Month,e.StartDate.Day,e.StartDate.Hour,e.StartDate.Minute,0),
                                 end = e.EndDate,// new DateTime(e.EndDate.Year, e.EndDate.Month, e.EndDate.Day, e.EndDate.Hour, e.EndDate.Minute, 0),
                                 allDay = false,
                                 description = e.StartDate.ToString() + "<br/>" + e.EndDate.ToString() + "<br/><b>" + e.Progetto.Titolo + "</b>"
                             };
            //List<DiaryEvent> eventList = new List<DiaryEvent>();
            var holidays = from h in uow.Holidays
                           where h.idSoundEngineer == risorsa.idRisorsa && (h.StartDate >= firstDayOfMonth && h.EndDate <= lastDayOfMonth)
                           select new eventcalendar()
                           {
                               id = h.idHoliday,
                               title = "Holiday",
                               start = h.StartDate, // new DateTime(h.StartDate.Year, h.StartDate.Month, h.StartDate.Day, h.StartDate.Hour, h.StartDate.Minute, 0),
                               end = h.EndDate,// new DateTime(h.EndDate.Year, h.EndDate.Month, h.EndDate.Day, h.EndDate.Hour, h.EndDate.Minute, 0),// h.EndDate,
                               allDay = false,
                               description = h.StartDate.ToString() + "<br>" + h.EndDate.ToString() + "<br/><b>Holiday</b>"
                           };
            //var result = eventListq.Union(holidays);


            foreach (var h in eventListq)
            {

                h.start = new DateTime(h.start.Year, h.start.Month, h.start.Day, h.start.Hour, h.start.Minute, 0);
                h.end = new DateTime(h.end.Year, h.end.Month, h.end.Day, h.end.Hour, h.end.Minute, 0);


            }
            foreach (var h in holidays)
            {

                h.start = new DateTime(h.start.Year, h.start.Month, h.start.Day, h.start.Hour, h.start.Minute, 0);

                h.end = new DateTime(h.end.Year, h.end.Month, h.end.Day, h.end.Hour, h.end.Minute, 0);
            }
            var rows = eventListq.Union(holidays).ToArray();

            return Json(rows, JsonRequestBehavior.AllowGet);
        }
        [HttpPost]
        public JsonResult getAbsences(string date)
        {
            CultureInfo ci = new CultureInfo("IT-it");
            DateTime _date = Convert.ToDateTime(date, ci);

            var abs1 = uow.TimeLines.Where(
                x =>
                    x.StartDate.Year == _date.Year && x.StartDate.Month == _date.Month && x.StartDate.Day == _date.Day && !x.Deleted &&
                    x.Risorsa != null
                    && (x.Progetto.Titolo.ToUpper().Contains("FERIE") || x.Progetto.Titolo.ToUpper().Contains("ASSENZ")))
                .Select(x => x.idRisorsa.Value).ToList();

            var abs2 =
                uow.Holidays.Where(
                    x => x.StartDate.Year == _date.Year && x.StartDate.Month == _date.Month && x.StartDate.Day == _date.Day).Select(x => x.idSoundEngineer)
                    .ToList();
            var ids =
            abs1.Union(abs2);
            TimeLine tres = new TimeLine();
            var p1 = uow.TimeLines.Where(
                x =>
                    x.StartDate.Year == _date.Year && x.StartDate.Month == _date.Month && x.StartDate.Day == _date.Day &&
                    !x.Deleted &&
                    x.Risorsa != null
                    && (x.Progetto.Titolo.ToUpper().Contains("INFASCELL") || x.Progetto.Titolo.ToUpper().Contains("FERIE") || x.Progetto.Titolo.ToUpper().Contains("ASSENZ"))).ToList().Select(x => new TLVM()
                    {
                        idRisorsa = x.idRisorsa,
                        StartDate = x.StartDate,
                        EndDate = x.EndDate
                    });
            var p2 =
                uow.Holidays.Where(
                    x =>
                        x.StartDate.Year == _date.Year && x.StartDate.Month == _date.Month &&
                        x.StartDate.Day == _date.Day)
                        .Select(x => new TLVM()
                        {
                            idRisorsa = x.idSoundEngineer,
                            StartDate = x.StartDate,
                            EndDate = x.EndDate
                        })
                    .ToList();
            List<TLVM> aaa = p1.Union(p2).ToList();
            List<resultAbsences> result = uow.Risorse.Where(r => ids.Contains(r.idRisorsa)).ToList().Select(x => new resultAbsences()
            {

                Cognome = x.Cognome,
                Nome = x.Nome,
                Period = aaa.Where(y => y.idRisorsa == x.idRisorsa).Min(y => y.StartDate.ToShortTimeString()) + " " + aaa.Where(y => y.idRisorsa == x.idRisorsa).Max(y => y.EndDate.ToShortTimeString())

                //     p1.Union(p2).Where(y => y.idRisorsa == x.idRisorsa).Min(y => y.StartDate.ToShortTimeString()) + " " + p1.Union(p2).Where(y => y.idRisorsa == x.idRisorsa).Max(y => y.EndDate.ToShortTimeString())
            }).ToList();



            return Json(JsonConvert.SerializeObject(result));
        }


        public JsonResult getAlerts()
        {
            List<Alerts> alertlist = new List<Alerts>();
            try
            {
                //cerco eventuali turni cancellati
                ResourcesForDay infos = new ResourcesForDay();
                //Web.Resourcefordaytest.ResourcesForDay infos = new Resourcefordaytest.ResourcesForDay();
                // DateTime datasearch = DateTime.Now.DayOfWeek == DayOfWeek.Friday ? DateTime.Now.AddDays(3) : DateTime.Now.AddDays(1);
                DateTime startrange = DateTime.Now.DayOfWeek == DayOfWeek.Friday ? DateTime.Now.AddDays(3) : DateTime.Now.AddDays(1);
                startrange = new DateTime(startrange.Year, startrange.Month, startrange.Day);
                DateTime endrange = startrange.AddDays(4);
                int aa = Convert.ToInt32((endrange - startrange).TotalDays);
                for (int i = 0; i < aa; i++)
                {
                    DateTime datasearch = startrange.AddDays(i);
                    var result = infos.GetData(datasearch);
                    var sections = result.GroupBy(x => x.datastart).ToList().ToDictionary(x => x.Key.ToString(), x => x.ToList());
                    List<TimeLine> timelines = uow.TimeLines.Where(t => !t.Deleted && t.StartDate.Day == datasearch.Day && t.StartDate.Month == datasearch.Month && t.StartDate.Year == datasearch.Year &&
                        t.Laboratorio.IdOffice == 1 && t.Laboratorio.IdService == (int)ServiceEnum.ADR).ToList();
                    List<TimeLine> exttimelines = uow.TimeLines.Where(t => !t.Deleted && t.StartDate.Day == datasearch.Day && t.StartDate.Month == datasearch.Month && t.StartDate.Year == datasearch.Year &&
                        t.Laboratorio.IdOffice == 1 && !t.Laboratorio.IsInternal).ToList();
                    var groupedTL = timelines.OrderBy(x => x.StartDate).GroupBy(x => x.StartDate)
                        .ToList()
                        .ToDictionary(y => y.Key.ToString(), y => y.ToList());
                    //check corrispondenza Scheduler EDMS Booking
                    foreach (var TL in groupedTL)
                    {
                        foreach (var section in sections.Where(k => k.Key == TL.Key))
                        {
                            //check corrispondenza Scheduler EDMS Booking

                            int[] schedprjs = TL.Value.Select(v => v.idProgetto).ToArray();
                            int[] edmsprjs = section.Value.GroupBy(e => e.IdPrjScheduler).Select(g => g.Key).ToArray();

                            foreach (int schedprj in schedprjs)
                            {
                                if (!edmsprjs.Contains(schedprj))
                                {
                                    if (exttimelines.Any(u => u.idProgetto == schedprj))
                                    {
                                        continue;
                                    }
                                    if (
                                        !alertlist.Any(
                                            a =>
                                                a.dateWO == Convert.ToDateTime(TL.Key) &&
                                                a.Idproject == TL.Value.Select(x => x.idProgetto).First()))
                                    {
                                        alertlist.Add(new Alerts()
                                        {
                                            Danger = true,
                                            Warning = false,
                                            Message = string.Format("{0} {1} - {2}",
                                                        TL.Value.Where(u => u.idProgetto == schedprj).Select(u => u.Laboratorio.Descrizione).First(),
                                                        TL.Value.Where(u => u.idProgetto == schedprj).Select(u => u.Progetto.Titolo).First(), Convert.ToDateTime(TL.Key).ToString("dd/MM/yyyy HH:mm")),
                                            Idproject = TL.Value.Select(x => x.idProgetto).First(),
                                            dateWO = Convert.ToDateTime(TL.Key),
                                            AlertCause = (int)AlertCauses.MissingWO
                                        });
                                    }

                                }
                            }

                            foreach (int edmsprj in edmsprjs)
                            {
                                if (!schedprjs.Contains(edmsprj))
                                {
                                    alertlist.Add(new Alerts()
                                    {
                                        Danger = true,
                                        Warning = false,
                                        Message = string.Format("{0} {1} ",
                                                    Convert.ToDateTime(TL.Key).ToString("dd/MM/yyyy HH:mm"), section.Value.Where(u => u.IdPrjScheduler == edmsprj).Select(u => u.prjtitle).First()),
                                        Idproject = section.Value.Select(x => x.IdPrjScheduler).First(),
                                        dateWO = Convert.ToDateTime(TL.Key),
                                        AlertCause = (int)AlertCauses.MissingBook
                                    });
                                    if (
                                        !alertlist.Any(
                                            a =>
                                                a.dateWO == Convert.ToDateTime(TL.Key) &&
                                                a.Idproject == TL.Value.Select(x => x.idProgetto).First()))
                                    {

                                    }

                                }
                            }


                        }
                    }

                    //cerco WOs senza fonici nei prossimi 3 gg lavorativi
                    DateTime rangestart = datasearch;
                    DateTime rangeend = rangestart.AddDays(1);
                    timelines = uow.TimeLines.Where(t => !t.Deleted && t.StartDate >= datasearch && t.EndDate <= rangeend && t.Laboratorio.IdOffice == 1 && t.Laboratorio.IdService == (int)ServiceEnum.ADR
                        && (t.idRisorsa == null || (t.idRisorsa != null && t.Risorsa.Cognome.Length < 3))).ToList();
                    foreach (var timeline in timelines)
                    {
                        if (alertlist.Any(a => a.dateWO == timeline.StartDate && a.Idproject == timeline.idProgetto))
                        {
                            continue;
                        }
                        Alerts alert = new Alerts()
                        {
                            Danger = true,
                            Warning = false,
                            Message = string.Format("{1} - {0} {2}", timeline.Laboratorio.Descrizione, timeline.StartDate.ToString("dd/MM/yyyy HH:mm"), timeline.Progetto.Titolo),
                            Idproject = timeline.idProgetto,
                            dateWO = timeline.StartDate,
                            AlertCause = (int)AlertCauses.MissingSE

                        };
                        alertlist.Add(alert);


                    }

                }
            }
            catch (Exception)
            {

                alertlist = new List<Alerts>();
            }



            return Json(JsonConvert.SerializeObject(alertlist));
        }
        [HttpPost]
        public JsonResult SaveCookies(bool landing, string Days, int zoomHfrom, int zoomHto, int? IdService, string RoomList, string days)
        {
            HttpCookie cookielanding = !this.ControllerContext.HttpContext.Request.Cookies.AllKeys.Contains("Landing") ? new HttpCookie("Landing") : Request.Cookies["Landing"];

            cookielanding.Value = landing.ToString();
            HttpCookie cookiedays = !this.ControllerContext.HttpContext.Request.Cookies.AllKeys.Contains("Days") ? new HttpCookie("Days") : Request.Cookies["Days"];
            HttpCookie Listofrooms = !this.ControllerContext.HttpContext.Request.Cookies.AllKeys.Contains("ListOfRooms") ? new HttpCookie("ListOfRooms") : Request.Cookies["ListOfRooms"];

            HttpCookie cookiezoomHfrom = !this.ControllerContext.HttpContext.Request.Cookies.AllKeys.Contains("cookiezoomHfrom") ? new HttpCookie("cookiezoomHfrom") : Request.Cookies["cookiezoomHfrom"];
            HttpCookie cookiezoomHto = !this.ControllerContext.HttpContext.Request.Cookies.AllKeys.Contains("cookiezoomHto") ? new HttpCookie("cookiezoomHto") : Request.Cookies["cookiezoomHto"];
            cookiedays.Value = days;
            Listofrooms.Value = RoomList;
            cookiezoomHfrom.Value = zoomHfrom.ToString();
            cookiezoomHto.Value = zoomHto.ToString();
            this.ControllerContext.HttpContext.Response.Cookies.Add(cookielanding);
            this.ControllerContext.HttpContext.Response.Cookies.Add(cookiedays);
            this.ControllerContext.HttpContext.Response.Cookies.Add(Listofrooms);
            this.ControllerContext.HttpContext.Response.Cookies.Add(cookiezoomHfrom);
            this.ControllerContext.HttpContext.Response.Cookies.Add(cookiezoomHto);

            return Json("");
        }

        public JsonResult RemoveCookies()
        {
            //luca continua
            var pippo = this.ControllerContext.HttpContext.Request.Cookies.AllKeys;
            string[] myCookies = Request.Cookies.AllKeys;
            foreach (string cookie in myCookies)
            {
                if (Response.Cookies[cookie].Name != "__RequestVerificationToken" && Response.Cookies[cookie].Name != ".ASPXAUTH")
                {
                    Response.Cookies[cookie].Value = null;
                    //   Response.Cookies[cookie].Expires = DateTime.Now.AddDays(-1);
                }
            }
            return Json("");
        }

        public JsonResult checkoverlapsnew(TimeLineDto postingdata)
        {
            try
            {
                var timeline = uow.TimeLines.Find(postingdata.IdTimeLine);
                if (timeline != null)
                {
                    postingdata.idresource = postingdata.idresource.HasValue ? postingdata.idresource : timeline.idRisorsa;
                    postingdata.ideditor = null;// postingdata.ideditor.HasValue ? postingdata.ideditor : timeline.idEditor;

                }
                //check for tech resources
                var techSE = uow.TimeLines.Where(x => !x.Deleted && x.idRisorsa.HasValue &&
                                    (postingdata.IdTimeLine.HasValue ? x.idTimeLine != postingdata.IdTimeLine.Value : 1 == 1)
                                    //&&
                                    //(postingdata.idstudio.HasValue ? postingdata.idstudio.Value == x.idLaboratorio : 1 == 1)
                                    &&
                                    (
                                        x.idRisorsa == postingdata.idresource || x.idRisorsa == postingdata.ideditor

                                    )
                                    &&

                              ((postingdata.start >= x.StartDate && postingdata.start < x.EndDate)
                                ||
                                (postingdata.end > x.StartDate && postingdata.end <= x.EndDate)
                                ||
                                (postingdata.start < x.StartDate && postingdata.end > x.EndDate))
                                    ).Select(x => new
                                    {
                                        resourceSE = x.Risorsa.Nome + " " + x.Risorsa.Cognome,
                                        resourceEditor = "",
                                        Project = x.Progetto.Titolo,
                                        Studio = x.Laboratorio.Office.Description + " - " + x.Laboratorio.Descrizione,
                                        from = x.StartDate,
                                        to = x.EndDate,
                                        reason = "S.E. already booked"
                                    }

                                    ).ToList();



                var techs = techSE.ToList();


                var holidays = uow.Holidays.Where(x => (
                                     postingdata.idresource.HasValue ?
                                     x.idSoundEngineer == postingdata.idresource :

                                     1 != 1
                                )
                                &&
                                ((postingdata.start >= x.StartDate && postingdata.start < x.EndDate)
                                ||
                                (postingdata.end > x.StartDate && postingdata.end <= x.EndDate)
                                ||
                                (postingdata.start < x.StartDate && postingdata.end > x.EndDate))
                ).Select(x => new
                {
                    resourceSE = x.Risorsa.Cognome + " " + x.Risorsa.Nome,
                    resourceEditor = "",
                    Project = "",//x.IdReason.HasValue && x.IdReason == 1 ? "\nResource Not Available\n" : "\nPending\n",
                    Studio = "",
                    from = x.StartDate,
                    to = x.EndDate,
                    reason = ""
                    // reason = x.IdReason.HasValue && x.IdReason == 1 ? "\nResource Not Available\n" : "\nPending\n",
                }).ToList();
                int totRes = techs.Count + holidays.Count;// result.Count + result1.Count + res1.Count;
                //if (result.Count > 0)
                if (totRes > 0)
                //if ((gtStartltEnd.Count + ltStartAndgtSltEnd.Count + ltStartgtEnd.Count + gtEndAndgtSltEnd.Count + res1.Count) > 0)
                {
                    //return Json(result.Union(result1).Union(res1).Distinct());
                    return Json(techs.Concat(holidays));
                    //return Json(gtStartltEnd.Union(ltStartgtEnd).Union(ltStartgtEnd).Union(gtEndAndgtSltEnd).Union(res1));
                }
                else
                {
                    return Json("Ok");
                }
                //return Json("Ok");
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"{System.Web.HttpContext.Current.Request.Url} {ex.Message}");
                return Json("Error:" + ex.Message);
                throw;
            }
        }
        #region transfer
        [HttpPost]
        public JsonResult GetTransferTitles(string query)
        {
            var querybase = uow.Progetti.Where(x => x.IsActive && (x.Titolo.ToUpper().Contains(query.ToUpper()) || x.DisplayName.ToUpper().Contains(query.ToUpper()))).Select(x => new
            {
                Text = x.Titolo,
                displayname = !string.IsNullOrEmpty(x.DisplayName) ? x.DisplayName : "",
                ID = x.idProgetto,
                Director = x.Director

            }).ToList(); ;

            //var quaryBase = from p in uow.Progetti
            //                where ((p.Titolo.ToUpper().Contains(query.ToUpper()) || p.DisplayName.ToUpper().Contains(query.ToUpper())) && p.IsActive)
            //                select new { Id = p.idProgetto, Description = p.Titolo, Director = p.Director };

            var response = querybase.Select(r => new
            {
                Text = r.Text + (!string.IsNullOrEmpty(r.displayname) ? " (" + r.displayname + ")" : ""),
                ID = r.ID,
                Director = r.Director
            });

            return Json(response, JsonRequestBehavior.AllowGet);
        }
        public ActionResult TransferView(DateTime DateStart)
        {
            ViewBag.Date = DateStart.ToString("yyyy-mm-dd");
            return View();
        }
        public JsonResult GetTransferlistOld(DateTime? date)
        {
            try
            {
                var confirmed = (int)StatusEnum.CONFIRMED;
                var query = uow.TimeLines.Where(x => !x.Deleted && x.Laboratorio.Service.Description == "TRANSFER" && x.idStato == confirmed && x.TransferDetails.Count() > 0);
                if (date.HasValue)
                {
                    query.Where(x => DbFunctions.TruncateTime(x.StartDate) == DbFunctions.TruncateTime(date));
                }

                var result = query.Select(x => new
                {
                    Id = x.idTimeLine,
                    Title = x.Progetto.Titolo,
                    Data = DbFunctions.TruncateTime(x.StartDate),
                    Start = x.StartDate,
                    End = x.EndDate,
                    Note = x.Note,

                })
                    .ToList();

                // Se non ci sono risultati, restituisci un array vuoto
                if (result.Count == 0)
                {
                    return Json(new object[] { });
                }

                return Json(result);
            }
            catch (Exception ex)
            {
                // Log dell'errore
                System.Diagnostics.Debug.WriteLine(ex.Message);

                // Restituisci un oggetto di errore che DataTables può gestire
                return Json(new { error = ex.Message });
            }
        }
        [HttpPost]
        public JsonResult GetTransferSpecialist()
        {
            var t_specialsts = uow.Utenti.Where(x => x.Attivo && x.Roleses.Any(r => r.Descrizione.ToUpper().Contains("TRANSFER"))).Select(x => new { id = x.IdUtente, username = x.UserName }).ToList();
            return Json(t_specialsts);
        }
        [HttpPost]
        public JsonResult ServerSideSearchAction(Infrastructure.DataTableDTO.DataTableAjaxPostModel model)
        {

            // action inside a standard controller
            int filteredResultsCount = 0;
            int totalResultsCount = 0;
            DateTime? dateFrom = String.IsNullOrEmpty(Request.Form["dateFrom"]) ? (DateTime?)null : Convert.ToDateTime(Request.Form["dateFrom"]);

            DateTime? dateTo = String.IsNullOrEmpty(Request.Form["dateTo"]) ? (DateTime?)null : Convert.ToDateTime(Request.Form["dateTo"]);
            int? projectId = String.IsNullOrEmpty(Request.Form["projectId"]) ? (int?)null : Convert.ToInt32(Request.Form["projectId"]);
            int? transferspecialistid = String.IsNullOrEmpty(Request.Form["transferspecialistid"]) ? (int?)null : Convert.ToInt32(Request.Form["transferspecialistid"]);
            Logger.Instance.Info("ServerSideSearchAction start");
            var res = SearchFunc(model, out filteredResultsCount, out totalResultsCount, dateFrom, dateTo, projectId, transferspecialistid);
            Logger.Instance.Info("ServerSideSearchAction end");

            return Json(new
            {
                // this is what datatables wants sending back
                draw = model.draw,
                recordsTotal = totalResultsCount,
                recordsFiltered = filteredResultsCount,
                data = res
            });
            //return Json(res);
        }

        private object SearchFunc(Infrastructure.DataTableDTO.DataTableAjaxPostModel model, out int filteredResultsCount, out int totalResultsCount, DateTime? dateFrom, DateTime? dateTo, int? projectId, int? transferspecialistid)
        {
            try
            {
                var searchList = model.columns.Where(x => x.search != null).Select(x => new SearchColumn
                {
                    column = x.data,
                    value = x.search.value,
                    regex = x.search.value

                }).ToList();
                var take = model.length;
                var skip = model.start;

                string sortBy = "";
                bool sortDir = true;

                if (model.order != null)
                {
                    // in this example we just default sort on the 1st column
                    sortBy = model.columns[model.order[0].column].data;
                    sortDir = model.order[0].dir.ToLower() == "asc";
                }
                Logger.Instance.Info("SearchFunc start");
                // search the dbase taking into consideration table sorting and paging
                var result = GetDataFromDbase(searchList, take, skip, sortBy, sortDir, out filteredResultsCount, out totalResultsCount, dateFrom, dateTo, projectId, transferspecialistid);
                Logger.Instance.Info("SearchFunc end");
                if (result == null)
                {
                    // empty collection...
                    return new List<object>();
                }
                return result;
            }
            catch (Exception ex)
            {

                throw;
            }

        }

        private object GetDataFromDbase(List<SearchColumn> searchBy, int take, int skip, string sortBy, bool sortDir, out int filteredResultsCount, out int totalResultsCount, DateTime? dateFrom, DateTime? dateTo, int? projectId, int? transferspecialistid)
        {
            filteredResultsCount = 0;
            totalResultsCount = 0;
            try
            {
                User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                var confirmed = (int)StatusEnum.CONFIRMED;
                bool segregateoffice = true;
                if (user.Roleses.Any(x => x.Descrizione.ToUpper().Contains("SUPER")) || user.Roleses.Any(x => x.Descrizione.ToUpper().Contains("SYS")))
                {
                    segregateoffice = false;
                }

                // Imposta date predefinite se non specificate
                //DateTime startDate = dateFrom;// ?? DateTime.Today;
                //DateTime endDate = dateTo;// ?? startDate.AddDays(1).AddSeconds(-1); // Fino alla fine della giornata

                // Crea i criteri di ricerca
                var searchCriteria = DynamicWhere(uow, searchBy);
                var andcriteria = new List<Expression<Func<TimeLine, bool>>>();
                if (dateFrom == null && dateTo == null && projectId == null && transferspecialistid == null)
                {
                    andcriteria.Add(q => q.idStato == confirmed);
                    // Imposta date predefinite se non specificate
                    //dateFrom = dateFrom ?? DateTime.Today;
                    //dateTo = dateTo ?? dateFrom.Value.AddDays(1).AddSeconds(-1); // Fino alla fine della giornata
                }

                // Aggiungi il criterio dell'ufficio solo se necessario
                if (segregateoffice)
                {
                    andcriteria.Add(q => q.Laboratorio.IdOffice == user.IdOffice);
                }

                // Aggiungi condizioni per date
                if (dateFrom != null)
                {
                    andcriteria.Add(q => DbFunctions.TruncateTime(q.StartDate) >= DbFunctions.TruncateTime(dateFrom.Value) && DbFunctions.TruncateTime(q.StartDate) <= DbFunctions.TruncateTime(dateTo.Value));

                }

                // Aggiungi condizione per projectId se presente
                if (projectId.HasValue)
                {
                    andcriteria.Add(q => q.idProgetto == projectId.Value);
                }

                // Aggiungi condizione per transferspecialistid se presente
                if (transferspecialistid.HasValue)
                {
                    andcriteria.Add(q => q.TransferDetails.Any(td => td.IdUser == transferspecialistid.Value));
                }

                // Unisci i criteri
                string properties = getproperties(string.IsNullOrEmpty(sortBy) ? "StartDate" : sortBy);
                var joinedandcriteria = andcriteria.Count > 0 ? ExpressionReplacer.Join(System.Linq.Expressions.Expression.And, andcriteria) : null;

                // Query di base
                var query = uow.TimeLines.Where(x => !x.Deleted && x.Laboratorio.Service.Description == "TRANSFER" && x.TransferDetails.Count() > 0);

                // Calcola il totale prima di applicare filtri aggiuntivi
                totalResultsCount = query.Count();

                // Applica i criteri in modo condizionale
                if (searchCriteria.Count() > 0)
                {
                    var joinedSearchCriteria = ExpressionReplacer.Join(System.Linq.Expressions.Expression.And, searchCriteria);
                    query = query.Where(joinedSearchCriteria);
                }

                // Applica sempre i criteri AND (date, projectId, ecc.)
                if (joinedandcriteria != null)
                {
                    query = query.Where(joinedandcriteria);
                }

                // Calcola il numero di risultati filtrati
                filteredResultsCount = query.Count();
                Logger.Instance.Info("ServerSideSearchAction start query");

                // Ordina e applica paginazione
                var timelines = query.OrderByProperty<TimeLine>(properties, string.IsNullOrEmpty(sortBy) ? false : sortDir).Select(x => new
                {
                    Timeline = x,
                    Id = x.idTimeLine,
                    Title = x.Progetto.Titolo,
                    SecurityTitle = x.Progetto.DisplayName,
                    Data = DbFunctions.TruncateTime(x.StartDate),
                    Start = x.StartDate,
                    End = x.EndDate,
                    Note = x.Note,

                })
                    .Skip(skip)
                    .Take(take)
                    .ToList();
                Logger.Instance.Info("ServerSideSearchAction end query");
                var result = timelines.Select(x =>
                {
                    // Carica esplicitamente i dettagli con lo stato
                    List<Model.TransferDetails> details = uow.TransferDetails.Where(td => td.IdTimeLine == x.Id)
                        .Include(td => td.Status).Include(td => td.user).ToList();

                    // Calcola lo stato usando il metodo dedicato
                    string status = GetTimelineStatus(details);

                    // Calcola i conteggi
                    int todoCount = details.Count(d => d.Status.Descrizione == "ToDo");
                    int inProgressCount = details.Count(d => d.Status.Descrizione == "InProgress");
                    int onHoldCount = details.Count(d => d.Status.Descrizione == "OnHold");
                    int doneCount = details.Count(d => d.Status.Descrizione == "Done");
                    var specialists = details.Select(detail =>
                    {
                        // Ottieni l'ultimo username dalla cronologia, ordinata per data (discendente)
                        var latestUser = detail.TranfserDetailHistory
                            .OrderByDescending(h => h.Date)
                            .Select(h => h.User != null ? h.User.UserName : "")
                            .FirstOrDefault();

                        return new
                        {
                            Detail = detail,
                            Status = detail.Status.Descrizione,
                            TransferSpecialist = detail.user?.UserName,
                            LatestHistoryUser = latestUser ?? "N/A"
                        };
                    }).ToList(); // details.SelectMany(d => d.TranfserDetailHistory).GroupBy(h => h.User).Select(u => u.Key.UserName);
                    //x.details.Any(Dx=>Dx.IdUser.HasValue) ?string.Join(", ", x.details.Where(Dx => Dx.user!=null).Select(d=>d.user.UserName).ToList()):"";
                    return new
                    {
                        x.Id,
                        x.Title,
                        x.SecurityTitle,
                        x.Data,
                        x.Start,
                        x.End,
                        x.Note,
                        Status = status,
                        TotalDetails = details.Count,
                        ToDoCount = todoCount,
                        InProgressCount = inProgressCount,
                        OnHoldCount = onHoldCount,
                        DoneCount = doneCount,
                        Progress = details.Count > 0 ? (int)((double)doneCount / details.Count * 100) : 0,
                        Specialists = string.Join(", ", specialists.Where(xs => xs.TransferSpecialist != null).Select(xs => xs.TransferSpecialist).Distinct().ToList()),
                        WObtns = status,
                        //WObtns = details.Where(d=>d.Status.Descrizione.ToUpper()!="DONE").All(d=>d.Status.Descrizione.ToUpper()=="TODO") ? "TODO" 
                        //        : details.All(d => d.Status.Descrizione.ToUpper() == "DONE") ? "DONE"
                        //        : details.All(d => d.Status.Descrizione.ToUpper() == "ONHOLD") ? "ONHOLD" :
                        //        details.Any(d => d.Status.Descrizione.ToUpper() == "INPROGRESS") ? "INPROGRESS" :""
                    };
                }).ToList();
                return result;
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error in getdatafrom db {ex.Message}");
                Logger.Instance.Error($"Error in getdatafrom db {ex.StackTrace}");
                throw;
            }
        }

        public List<Expression<Func<TimeLine, bool>>> DynamicWhere(IEDMSUnitOfWork entities, List<SearchColumn> searchValue)
        {
            var searchCriteria = new List<Expression<Func<TimeLine, bool>>>();
            DateTime retval = new DateTime();
            if (searchValue.Count() > 0)
            {
                foreach (var item in searchValue.Where(x => x.value != null))
                {
                    switch (item.column.ToLower())
                    {

                        default:
                            break;
                    }







                }
            }

            return searchCriteria;
        }

        public string getproperties(string field)
        {
            string item = field.ToLower();
            string retvalue = "StartDate";
            switch (item.ToLower())
            {
                case "facility":
                    retvalue = "Office.Legacy.Description";

                    break;
                case "Id":
                    retvalue = "idProgetto";
                    break;
                case "titolo":
                    retvalue = "Titolo";
                    break;
                case "descrizionecliente":
                    retvalue = "Cliente.DescrizioneCliente";
                    break;
                case "director":
                    retvalue = "Director";
                    break;
                case "wo_number":
                    retvalue = "WO_Number";
                    break;
                case "active":
                    retvalue = "IsActive";
                    break;
                case "startdate":
                    retvalue = "StartDate";
                    break;
                case "creationdate":
                    retvalue = "CreationDate";
                    break;
                case "projectmanager":
                    retvalue = "ProjectManager.FullName";
                    break;
                case "bookers":
                    retvalue = "BookersString";
                    break;
                case "finalddate":
                    retvalue = "FinalDeliveryDate";
                    break;
                case "office":
                    retvalue = "Office.Description";
                    break;


                default:
                    break;
            }
            return retvalue;
        }
        [HttpPost]
        public JsonResult GetTransferlist_wrong(DateTime? dateFrom, DateTime? dateTo, int? projectId, int? transferspecialistid,
    int draw = 1, int start = 0, int length = 10, string search = "", string order = null)
        {
            try
            {
                // Get current user and check permissions
                User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                var confirmed = (int)StatusEnum.CONFIRMED;
                bool segregateoffice = true;

                if (user.Roleses.Any(x => x.Descrizione.ToUpper().Contains("SUPER")) && user.Roleses.Any(x => x.Descrizione.ToUpper().Contains("SYS")))
                {
                    segregateoffice = false;
                }

                // Base query
                var query = uow.TimeLines.Where(x => !x.Deleted && x.Laboratorio.Service.Description == "TRANSFER" && x.TransferDetails.Count() > 0);

                // Filter by date range if provided
                if (dateFrom.HasValue && dateTo.HasValue)
                {
                    // Include both dates in the range by setting dateTo to end of day
                    DateTime dateToEnd = dateTo.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
                    query = query.Where(x => DbFunctions.TruncateTime(x.StartDate) >= DbFunctions.TruncateTime(dateFrom.Value) &&
                                            DbFunctions.TruncateTime(x.StartDate) <= DbFunctions.TruncateTime(dateToEnd));
                }
                else if (dateFrom.HasValue)
                {
                    // Only "from date" specified
                    query = query.Where(x => DbFunctions.TruncateTime(x.StartDate) >= DbFunctions.TruncateTime(dateFrom.Value));
                }
                else if (dateTo.HasValue)
                {
                    // Only "to date" specified
                    DateTime dateToEnd = dateTo.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
                    query = query.Where(x => DbFunctions.TruncateTime(x.StartDate) <= DbFunctions.TruncateTime(dateToEnd));
                }

                // Filter by project ID if provided
                if (projectId.HasValue)
                {
                    query = query.Where(x => x.idProgetto == projectId.Value);
                }
                // Filter by transfer specialist if provided
                else if (transferspecialistid.HasValue)
                {
                    query = query.Where(x => x.TransferDetails.Any(t => t.IdUser == transferspecialistid.Value));
                }

                // Apply office segregation if needed
                if (segregateoffice && user.IdOffice > 0)
                {
                    query = query.Where(x => x.Laboratorio.IdOffice == user.IdOffice);
                }

                // Apply search if provided
                if (!string.IsNullOrEmpty(search))
                {
                    string searchLower = search.ToLower();
                    query = query.Where(x => x.Progetto.Titolo.ToLower().Contains(searchLower) ||
                                             x.Note.ToLower().Contains(searchLower));
                }

                // Get total count before pagination
                int totalRecords = query.Count();
                int totalRecordsFiltered = totalRecords;

                // Apply ordering if provided
                // DataTables sends columns index and direction in the request
                int orderColumn = 0;
                string orderDir = "asc";
                bool hasOrderingInfo = false;

                // Get ordering parameters directly from Request
                if (Request["order[0][column]"] != null)
                {
                    hasOrderingInfo = true;
                    orderColumn = int.Parse(Request["order[0][column]"]);
                    orderDir = Request["order[0][dir]"];
                }

                if (hasOrderingInfo)
                {
                    // Get the name of the column to sort by
                    string orderColumnName = Request["columns[" + orderColumn + "][data]"] ?? "Start";

                    // Apply sorting based on column name
                    switch (orderColumnName.ToLower())
                    {
                        case "title":
                            query = orderDir.ToLower() == "asc"
                                ? query.OrderBy(x => x.Progetto.Titolo)
                                : query.OrderByDescending(x => x.Progetto.Titolo);
                            break;
                        case "start":
                            query = orderDir.ToLower() == "asc"
                                ? query.OrderBy(x => x.StartDate)
                                : query.OrderByDescending(x => x.StartDate);
                            break;
                        default:
                            // Default to sorting by start date
                            query = query.OrderBy(x => x.StartDate);
                            break;
                    }
                }
                else
                {
                    // Default sorting if no ordering info provided
                    query = query.OrderBy(x => x.StartDate);
                }


                // Apply pagination
                var paginatedQuery = query.Skip(start).Take(length);

                // Get base data from database
                var timelines = paginatedQuery.Include(x => x.TransferDetails.Select(d => d.user))
                    .Select(x => new
                    {
                        Timeline = x,
                        Id = x.idTimeLine,
                        Title = x.Progetto.Titolo,
                        Data = DbFunctions.TruncateTime(x.StartDate),
                        Start = x.StartDate,
                        End = x.EndDate,
                        Note = x.Note,
                    }).ToList();

                // Then calculate status for each timeline
                var result = timelines.Select(x =>
                {
                    // Explicitly load details with status
                    List<Model.TransferDetails> details = uow.TransferDetails.Where(td => td.IdTimeLine == x.Id)
                        .Include(td => td.Status).Include(td => td.user).ToList();

                    // Calculate status using dedicated method
                    string status = GetTimelineStatus(details);

                    // Calculate counts
                    int todoCount = details.Count(d => d.Status.Descrizione == "ToDo");
                    int inProgressCount = details.Count(d => d.Status.Descrizione == "InProgress");
                    int onHoldCount = details.Count(d => d.Status.Descrizione == "OnHold");
                    int doneCount = details.Count(d => d.Status.Descrizione == "Done");

                    var specialists = details.Select(detail =>
                    {
                        // Get latest username from history, ordered by date (descending)
                        var latestUser = detail.TranfserDetailHistory
                            .OrderByDescending(h => h.Date)
                            .Select(h => h.User != null ? h.User.UserName : "")
                            .FirstOrDefault();

                        return new
                        {
                            Detail = detail,
                            Status = detail.Status.Descrizione,
                            TransferSpecialist = detail.user?.UserName,
                            LatestHistoryUser = latestUser ?? "N/A"
                        };
                    }).ToList();

                    return new
                    {
                        x.Id,
                        x.Title,
                        x.Data,
                        x.Start,
                        x.End,
                        x.Note,
                        Status = status,
                        TotalDetails = details.Count,
                        ToDoCount = todoCount,
                        InProgressCount = inProgressCount,
                        OnHoldCount = onHoldCount,
                        DoneCount = doneCount,
                        Progress = details.Count > 0 ? (int)((double)doneCount / details.Count * 100) : 0,
                        Specialists = string.Join(", ", specialists.Where(xs => xs.TransferSpecialist != null).Select(xs => xs.TransferSpecialist).Distinct().ToList()),
                        WObtns = status,
                    };
                }).ToList();

                // Format response for DataTables
                var response = new
                {
                    draw = draw,
                    recordsTotal = totalRecords,
                    recordsFiltered = totalRecordsFiltered,
                    data = result
                };

                return Json(response);
            }
            catch (Exception ex)
            {
                // Log error
                System.Diagnostics.Debug.WriteLine(ex.Message);
                // Return error object that DataTables can handle
                return Json(new
                {
                    draw = draw,
                    recordsTotal = 0,
                    recordsFiltered = 0,
                    data = new object[] { },
                    error = "Server communication error: " + ex.Message
                });
            }
        }
        public JsonResult GetTransferlist_3(DateTime? dateFrom, DateTime? dateTo, int? projectId, int? transferspecialistid)
        {
            try
            {
                User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                var confirmed = (int)StatusEnum.CONFIRMED;
                bool segregateoffice = true;

                if (user.Roleses.Any(x => x.Descrizione.ToUpper().Contains("SUPER")) && user.Roleses.Any(x => x.Descrizione.ToUpper().Contains("SYS")))
                {
                    segregateoffice = false;
                }

                var query = uow.TimeLines.Where(x => !x.Deleted && x.Laboratorio.Service.Description == "TRANSFER" && x.TransferDetails.Count() > 0);

                // Apply date range filter if provided
                if (dateFrom.HasValue && dateTo.HasValue)
                {
                    // Include both dates in the range by setting dateTo to end of day
                    DateTime dateToEnd = dateTo.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
                    query = query.Where(x => DbFunctions.TruncateTime(x.StartDate) >= DbFunctions.TruncateTime(dateFrom.Value) &&
                                             DbFunctions.TruncateTime(x.StartDate) <= DbFunctions.TruncateTime(dateToEnd));
                }
                else if (dateFrom.HasValue)
                {
                    // Only "from date" specified
                    query = query.Where(x => DbFunctions.TruncateTime(x.StartDate) >= DbFunctions.TruncateTime(dateFrom.Value));
                }
                else if (dateTo.HasValue)
                {
                    // Only "to date" specified
                    DateTime dateToEnd = dateTo.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
                    query = query.Where(x => DbFunctions.TruncateTime(x.StartDate) <= DbFunctions.TruncateTime(dateToEnd));
                }

                if (projectId.HasValue)
                {
                    query = query.Where(x => x.idProgetto == projectId.Value);
                }
                else if (transferspecialistid.HasValue)
                {
                    query = query.Where(x => x.TransferDetails.Any(t => t.IdUser == transferspecialistid.Value));
                    //query = query.Where(x => x.idStato == confirmed);
                }

                if (segregateoffice && user.IdOffice > 0)
                {
                    query = query.Where(x => x.Laboratorio.IdOffice == user.IdOffice);
                }

                // Prima otteniamo i dati di base dal database
                var timelines = query.Include(X => X.TransferDetails.Select(D => D.user)).Select(x => new
                {
                    Timeline = x,
                    Id = x.idTimeLine,
                    Title = x.Progetto.Titolo,
                    Data = DbFunctions.TruncateTime(x.StartDate),
                    Start = x.StartDate,
                    End = x.EndDate,
                    Note = x.Note,

                }).ToList();

                // Poi calcoliamo lo stato per ogni timeline
                var result = timelines.Select(x =>
                {
                    // Carica esplicitamente i dettagli con lo stato
                    List<Model.TransferDetails> details = uow.TransferDetails.Where(td => td.IdTimeLine == x.Id)
                        .Include(td => td.Status).Include(td => td.user).ToList();

                    // Calcola lo stato usando il metodo dedicato
                    string status = GetTimelineStatus(details);

                    // Calcola i conteggi
                    int todoCount = details.Count(d => d.Status.Descrizione == "ToDo");
                    int inProgressCount = details.Count(d => d.Status.Descrizione == "InProgress");
                    int onHoldCount = details.Count(d => d.Status.Descrizione == "OnHold");
                    int doneCount = details.Count(d => d.Status.Descrizione == "Done");
                    var specialists = details.Select(detail =>
                    {
                        // Ottieni l'ultimo username dalla cronologia, ordinata per data (discendente)
                        var latestUser = detail.TranfserDetailHistory
                            .OrderByDescending(h => h.Date)
                            .Select(h => h.User != null ? h.User.UserName : "")
                            .FirstOrDefault();

                        return new
                        {
                            Detail = detail,
                            Status = detail.Status.Descrizione,
                            TransferSpecialist = detail.user?.UserName,
                            LatestHistoryUser = latestUser ?? "N/A"
                        };
                    }).ToList();

                    return new
                    {
                        x.Id,
                        x.Title,
                        x.Data,
                        x.Start,
                        x.End,
                        x.Note,
                        Status = status,
                        TotalDetails = details.Count,
                        ToDoCount = todoCount,
                        InProgressCount = inProgressCount,
                        OnHoldCount = onHoldCount,
                        DoneCount = doneCount,
                        Progress = details.Count > 0 ? (int)((double)doneCount / details.Count * 100) : 0,
                        Specialists = string.Join(", ", specialists.Where(xs => xs.TransferSpecialist != null).Select(xs => xs.TransferSpecialist).Distinct().ToList()),
                        WObtns = status,
                    };
                }).ToList();

                // Se non ci sono risultati, restituisci un array vuoto
                if (result.Count == 0)
                {
                    return Json(new object[] { });
                }
                return Json(result);
            }
            catch (Exception ex)
            {
                // Log dell'errore
                System.Diagnostics.Debug.WriteLine(ex.Message);
                // Restituisci un oggetto di errore che DataTables può gestire
                return Json(new { error = "Server comunication error" });
            }
        }
        public JsonResult GetTransferlistold_2(DateTime? date, int? projectId, int? transferspecialistid)
        {
            try
            {
                User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                var confirmed = (int)StatusEnum.CONFIRMED;
                bool segregateoffice = true;
                if (user.Roleses.Any(x => x.Descrizione.ToUpper().Contains("SUPER")) && user.Roleses.Any(x => x.Descrizione.ToUpper().Contains("SYS")))
                {
                    segregateoffice = false;
                }
                var query = uow.TimeLines.Where(x => !x.Deleted && x.Laboratorio.Service.Description == "TRANSFER" && x.TransferDetails.Count() > 0);
                if (date.HasValue)
                {
                    query = query.Where(x => DbFunctions.TruncateTime(x.StartDate) == DbFunctions.TruncateTime(date.Value));
                }
                if (projectId.HasValue)
                {
                    query = query.Where(x => x.idProgetto == projectId.Value);
                }
                else if (transferspecialistid.HasValue)
                {
                    query = query.Where(x => x.TransferDetails.Any(t => t.IdUser == transferspecialistid.Value));
                    //query = query.Where(x => x.idStato == confirmed);
                }
                if (segregateoffice && user.IdOffice > 0)
                {
                    query = query.Where(x => x.Laboratorio.IdOffice == user.IdOffice);
                }
                // Prima otteniamo i dati di base dal database
                var timelines = query.Include(X => X.TransferDetails.Select(D => D.user)).Select(x => new
                {
                    Timeline = x,
                    Id = x.idTimeLine,
                    Title = x.Progetto.Titolo,
                    Data = DbFunctions.TruncateTime(x.StartDate),
                    Start = x.StartDate,
                    End = x.EndDate,
                    Note = x.Note,

                }).ToList();

                // Poi calcoliamo lo stato per ogni timeline
                var result = timelines.Select(x =>
                {
                    // Carica esplicitamente i dettagli con lo stato
                    List<Model.TransferDetails> details = uow.TransferDetails.Where(td => td.IdTimeLine == x.Id)
                        .Include(td => td.Status).Include(td => td.user).ToList();

                    // Calcola lo stato usando il metodo dedicato
                    string status = GetTimelineStatus(details);

                    // Calcola i conteggi
                    int todoCount = details.Count(d => d.Status.Descrizione == "ToDo");
                    int inProgressCount = details.Count(d => d.Status.Descrizione == "InProgress");
                    int onHoldCount = details.Count(d => d.Status.Descrizione == "OnHold");
                    int doneCount = details.Count(d => d.Status.Descrizione == "Done");
                    var specialists = details.Select(detail =>
                    {
                        // Ottieni l'ultimo username dalla cronologia, ordinata per data (discendente)
                        var latestUser = detail.TranfserDetailHistory
                            .OrderByDescending(h => h.Date)
                            .Select(h => h.User != null ? h.User.UserName : "")
                            .FirstOrDefault();

                        return new
                        {
                            Detail = detail,
                            Status = detail.Status.Descrizione,
                            TransferSpecialist = detail.user?.UserName,
                            LatestHistoryUser = latestUser ?? "N/A"
                        };
                    }).ToList(); // details.SelectMany(d => d.TranfserDetailHistory).GroupBy(h => h.User).Select(u => u.Key.UserName);
                    //x.details.Any(Dx=>Dx.IdUser.HasValue) ?string.Join(", ", x.details.Where(Dx => Dx.user!=null).Select(d=>d.user.UserName).ToList()):"";
                    return new
                    {
                        x.Id,
                        x.Title,
                        x.Data,
                        x.Start,
                        x.End,
                        x.Note,
                        Status = status,
                        TotalDetails = details.Count,
                        ToDoCount = todoCount,
                        InProgressCount = inProgressCount,
                        OnHoldCount = onHoldCount,
                        DoneCount = doneCount,
                        Progress = details.Count > 0 ? (int)((double)doneCount / details.Count * 100) : 0,
                        Specialists = string.Join(", ", specialists.Where(xs => xs.TransferSpecialist != null).Select(xs => xs.TransferSpecialist).Distinct().ToList()),
                        WObtns = status,
                        //WObtns = details.Where(d=>d.Status.Descrizione.ToUpper()!="DONE").All(d=>d.Status.Descrizione.ToUpper()=="TODO") ? "TODO" 
                        //        : details.All(d => d.Status.Descrizione.ToUpper() == "DONE") ? "DONE"
                        //        : details.All(d => d.Status.Descrizione.ToUpper() == "ONHOLD") ? "ONHOLD" :
                        //        details.Any(d => d.Status.Descrizione.ToUpper() == "INPROGRESS") ? "INPROGRESS" :""
                    };
                }).ToList();

                // Se non ci sono risultati, restituisci un array vuoto
                if (result.Count == 0)
                {
                    return Json(new object[] { });
                }
                return Json(result);
            }
            catch (Exception ex)
            {
                // Log dell'errore
                System.Diagnostics.Debug.WriteLine(ex.Message);
                // Restituisci un oggetto di errore che DataTables può gestire
                return Json(new { error = "Server comunication error" });
            }
        }

        public JsonResult GetUpdatedTransferRow(int parentId)
        {
            try
            {
                // Ottieni la timeline
                var timeline = uow.TimeLines.Find(parentId);
                if (timeline == null)
                {
                    return Json(new { error = "Timeline non trovata" });
                }

                // Carica i dettagli con lo stato
                var details = uow.TransferDetails.Where(td => td.IdTimeLine == parentId)
                    .Include(td => td.Status).ToList();

                // Calcola lo stato usando il metodo dedicato
                string status = GetTimelineStatus(details);

                // Calcola i conteggi
                int todoCount = details.Count(d => d.Status.Descrizione == "ToDo");
                int inProgressCount = details.Count(d => d.Status.Descrizione == "InProgress");
                int onHoldCount = details.Count(d => d.Status.Descrizione == "OnHold");
                int doneCount = details.Count(d => d.Status.Descrizione == "Done");

                var result = new
                {
                    Id = parentId,
                    Title = timeline.Progetto.Titolo,
                    Data = timeline.StartDate.Date,
                    Start = timeline.StartDate,
                    End = timeline.EndDate,
                    Note = timeline.Note,
                    Status = status,
                    TotalDetails = details.Count,
                    ToDoCount = todoCount,
                    InProgressCount = inProgressCount,
                    OnHoldCount = onHoldCount,
                    DoneCount = doneCount,
                    Progress = details.Count > 0 ? (int)((double)doneCount / details.Count * 100) : 0
                };

                return Json(result);
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message });
            }
        }

        // Metodo per determinare lo stato complessivo di una timeline
        private string GetTimelineStatus(IEnumerable<Model.TransferDetails> details)
        {
            if (details == null || !details.Any())
                return "ToDo";

            // Se tutti i dettagli sono Done, l'intera timeline è Done
            if (details.All(d => d.Status.Descrizione == "Done"))
                return "Done";

            // Se almeno un dettaglio è InProgress, la timeline è InProgress
            if (details.Any(d => d.Status.Descrizione == "InProgress"))
                return "InProgress";

            // Se almeno un dettaglio è OnHold e nessuno è InProgress, la timeline è OnHold
            if (details.Any(d => d.Status.Descrizione == "OnHold"))
                return "OnHold";

            // Se nessuna delle condizioni sopra è vera, la timeline è ToDo
            return "ToDo";
        }
        public JsonResult GetTransferDetails(int Id)
        {
            var zerodate = DateTime.MinValue;
            var result = uow.TransferDetails.Where(x => x.IdTimeLine == Id).Select(x => new
            {
                Id = x.IdTransferDetails,
                Episode = x.episodes,
                Status = x.Status.Descrizione,
                Start = x.start.HasValue ? x.start.Value : zerodate,
                End = x.end.HasValue ? x.end.Value : zerodate,
                Notes = x.Notes,
                User = x.TranfserDetailHistory.OrderByDescending(h => h.Date)
                                     .Select(h => h.User.UserName)
                                     .FirstOrDefault() ?? ""
            }).ToList();
            return Json(result);
        }

        [HttpPost]
        public JsonResult ChangeStatusTDetail(int id, string currentStatus, string newStatus)
        {
            try
            {
                // Ottieni l'utente corrente
                User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                if (user == null || !user.Roleses.Any(x => x.Descrizione.ToUpper().Contains("TRANSFER") || x.Descrizione.ToUpper().Contains("SUPER")))

                {
                    return Json(new { success = false, message = "Utente non trovato o non autorizzato" });
                }

                // Recupera gli stati e trova il nuovo stato
                var statuses = uow.TransferStatus.ToList();
                var newstatus = statuses.Where(x => x.Descrizione.ToUpper() == newStatus.ToUpper()).FirstOrDefault();
                if (newstatus == null)
                {
                    return Json(new { success = false, message = "Nuovo stato non valido" });
                }

                // Recupera il dettaglio del trasferimento
                var detail = uow.TransferDetails.Find(id);
                if (detail == null)
                {
                    return Json(new { success = false, message = "Dettaglio trasferimento non trovato" });
                }

                // Crea la descrizione dell'azione
                string description = $"Stato modificato da '{currentStatus}' a '{newStatus}'";

                // Aggiungi informazioni aggiuntive in base al cambio di stato
                if (currentStatus.ToUpper() != "INPROGRESS" && newStatus.ToUpper() == "INPROGRESS")
                {
                    description += ". Inizio lavoro.";
                }
                else if (newStatus.ToUpper() == "ONHOLD")
                {
                    description += ". Lavoro messo in pausa.";
                }
                else if (newStatus.ToUpper() == "DONE")
                {
                    description += ". Lavoro completato.";
                }

                // Crea la nuova istanza di history
                TranfserDetailHistory history = new TranfserDetailHistory()
                {
                    Date = DateTime.Now,
                    IdTransferDetail = detail.IdTransferDetails,
                    Description = description,
                    IdUser = user.IdUtente  // Associa l'utente corrente alla history
                };

                // Aggiorna lo stato del dettaglio
                detail.idStatus = newstatus.idStato;

                // Gestisci tempi di inizio e fine e assegnazione utente
                if (newStatus.ToUpper() == "INPROGRESS" && detail.start == null)
                {
                    detail.start = DateTime.Now;
                    detail.IdUser = user.IdUtente;
                    description += " Timestamp di inizio registrato.";
                }
                else if (newStatus.ToUpper() == "DONE" && detail.end == null)
                {
                    detail.end = DateTime.Now;
                    description += " Timestamp di fine registrato.";
                }

                // Aggiungi la history
                detail.TranfserDetailHistory.Add(history);


                // Salva le modifiche
                uow.Commit();
                //check for Timelinestatus
                var WO = uow.TimeLines.Find(detail.IdTimeLine);
                if (WO.TransferDetails.All(x => x.Status.Descrizione.ToUpper() == "DONE"))
                {
                    WO.idStato = (int)StatusEnum.COMPLETED;
                    uow.TimeLines.AddOrUpdate(WO);
                    uow.Commit();
                }
                // Restituisci il risultato con i dati aggiornati
                return Json(new
                {
                    success = true,
                    message = "Stato aggiornato con successo",
                    detail = new
                    {
                        Id = detail.IdTransferDetails,
                        Status = newStatus,
                        Start = detail.start,
                        End = detail.end,
                        User = user?.UserName
                    }
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        [HttpPost]
        public JsonResult ChangeStatusWO(int idWO, string newStatus)
        {
            try
            {
                // Recupera il WO
                var WO = uow.TimeLines.Find(idWO);
                if (WO == null)
                {
                    return Json(new { success = false, message = "Work Order non trovato" });
                }

                // Ottieni l'utente corrente
                User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                if (user == null || !user.Roleses.Any(x => x.Descrizione.ToUpper().Contains("TRANSFER") || x.Descrizione.ToUpper().Contains("SUPER")))
                {
                    return Json(new { success = false, message = "Utente non trovato o non autorizzato" });
                }

                // Recupera gli stati e trova il nuovo stato
                var statuses = uow.TransferStatus.ToList();
                var newStatusObj = statuses.Where(x => x.Descrizione.ToUpper() == newStatus.ToUpper()).FirstOrDefault();
                if (newStatusObj == null)
                {
                    return Json(new { success = false, message = "Nuovo stato non valido" });
                }

                // Ottieni lo stato corrente del WO
                var currentStatusObj = statuses.FirstOrDefault(s => s.idStato == WO.idStato);
                string currentStatus = currentStatusObj?.Descrizione ?? "Sconosciuto";

                // Dizionario per l'ordinamento degli stati
                Dictionary<string, int> statusOrder = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "TODO", 1 },
            { "INPROGRESS", 2 },
            { "ONHOLD", 3 },
            { "DONE", 4 }
        };

                // Verifica se il nuovo stato è valido nell'ordinamento
                if (!statusOrder.ContainsKey(newStatus.ToUpper()))
                {
                    return Json(new { success = false, message = "Stato non riconosciuto nell'ordinamento" });
                }

                int newStatusValue = statusOrder[newStatus.ToUpper()];

                // Lo stato del WO verrà aggiornato dopo aver gestito i dettagli

                // Seleziona i dettagli da aggiornare in base a regole più appropriate
                var detailsToUpdate = new List<Model.TransferDetails>();

                // Applica regole diverse in base al nuovo stato
                switch (newStatus.ToUpper())
                {
                    case "TODO":
                        // Quando un WO torna a TODO, solo i dettagli in INPROGRESS o ONHOLD tornano a TODO
                        detailsToUpdate = WO.TransferDetails
                            .Where(td => td.Status.Descrizione.ToUpper() == "INPROGRESS" ||
                                         td.Status.Descrizione.ToUpper() == "ONHOLD")
                            .ToList();
                        break;

                    case "INPROGRESS":
                        // Quando un WO va in INPROGRESS, solo i dettagli in TODO o ONHOLD vanno in INPROGRESS
                        detailsToUpdate = WO.TransferDetails
                            .Where(td => td.Status.Descrizione.ToUpper() == "TODO" ||
                                         td.Status.Descrizione.ToUpper() == "ONHOLD")
                            .ToList();
                        break;

                    case "ONHOLD":
                        // Quando un WO va in ONHOLD, solo i dettagli in INPROGRESS vanno in ONHOLD
                        detailsToUpdate = WO.TransferDetails
                            .Where(td => td.Status.Descrizione.ToUpper() == "INPROGRESS")
                            .ToList();
                        break;

                    case "DONE":
                        // Quando un WO va in DONE, forziamo a DONE tutti i dettagli non ancora completati
                        detailsToUpdate = WO.TransferDetails
                            .Where(td => td.Status.Descrizione.ToUpper() != "DONE")
                            .ToList();
                        break;
                }

                List<object> updatedDetails = new List<object>();

                foreach (var detail in detailsToUpdate)
                {
                    string detailCurrentStatus = detail.Status.Descrizione;

                    // Crea la descrizione dell'azione
                    string description = $"Stato modificato da '{detailCurrentStatus}' a '{newStatus}' (cambio stato globale del WO)";

                    // Aggiungi informazioni aggiuntive in base al cambio di stato
                    if (detailCurrentStatus.ToUpper() != "INPROGRESS" && newStatus.ToUpper() == "INPROGRESS")
                    {
                        description += ". Inizio lavoro.";
                    }
                    else if (newStatus.ToUpper() == "ONHOLD")
                    {
                        description += ". Lavoro messo in pausa.";
                    }
                    else if (newStatus.ToUpper() == "DONE")
                    {
                        description += ". Lavoro completato.";
                    }

                    // Crea la nuova istanza di history
                    TranfserDetailHistory history = new TranfserDetailHistory()
                    {
                        Date = DateTime.Now,
                        IdTransferDetail = detail.IdTransferDetails,
                        Description = description,
                        IdUser = user.IdUtente
                    };

                    // Aggiorna lo stato del dettaglio
                    detail.idStatus = newStatusObj.idStato;
                    detail.Status = newStatusObj;

                    // Gestisci tempi di inizio e fine e assegnazione utente
                    if (newStatus.ToUpper() == "INPROGRESS" && detail.start == null)
                    {
                        detail.start = DateTime.Now;
                        detail.IdUser = user.IdUtente;
                        description += " Timestamp di inizio registrato.";
                    }
                    else if (newStatus.ToUpper() == "DONE" && detail.end == null)
                    {
                        detail.idStatus = statuses.Where(x => x.Descrizione.ToUpper() == "DONE").First().idStato;
                        detail.end = DateTime.Now;
                        description += " Timestamp di fine registrato.";
                    }

                    // Aggiungi la history
                    detail.TranfserDetailHistory.Add(history);

                    // Aggiungi i dettagli aggiornati alla lista di risposta
                    updatedDetails.Add(new
                    {
                        Id = detail.IdTransferDetails,
                        Status = newStatus,
                        Start = detail.start,
                        End = detail.end,
                        User = user?.UserName
                    });
                }

                // Se stiamo impostando lo stato a DONE, verifichiamo se tutti i dettagli sono DONE
                // Questo è solo per garantire coerenza nel caso in cui ci siano dettagli che erano già DONE
                if (newStatus.ToUpper() == "DONE")
                {
                    // Se tutti i dettagli sono nello stato DONE, impostiamo lo stato del WO su COMPLETED
                    if (WO.TransferDetails.All(x => x.Status.Descrizione.ToUpper() == "DONE"))
                    {
                        WO.idStato = (int)StatusEnum.COMPLETED;
                    }
                    // Altrimenti, se ci sono ancora alcuni dettagli non completati, non possiamo impostare lo stato a DONE
                    else
                    {
                        return Json(new
                        {
                            success = false,
                            message = "Non è possibile impostare lo stato del WO a DONE poiché non tutti i dettagli sono completati. Completare prima tutti i dettagli."
                        });
                    }
                }

                // Salva le modifiche
                uow.Commit();

                var doneCount = WO.TransferDetails.Count(x => x.Status.Descrizione.ToUpper() == "DONE");
                var inProgressCount = WO.TransferDetails.Count(x => x.Status.Descrizione.ToUpper() == "INPROGRESS");
                var onHoldCount = WO.TransferDetails.Count(x => x.Status.Descrizione.ToUpper() == "ONHOLD");
                var todoCount = WO.TransferDetails.Count - (doneCount + inProgressCount + onHoldCount);
                var totalCount = WO.TransferDetails.Count;
                // Restituisci il risultato con i dati aggiornati
                return Json(new
                {
                    success = true,
                    message = $"Stato del WO aggiornato da '{currentStatus}' a '{newStatus}' con successo. {detailsToUpdate.Count} dettagli aggiornati.",
                    woId = WO.idTimeLine,
                    woStatus = newStatus,
                    doneCount = doneCount,
                    inProgressCount = inProgressCount,
                    onHoldCount = onHoldCount,
                    todoCount = todoCount,
                    totalCount = totalCount,
                    updatedDetails = updatedDetails,
                    progress = totalCount > 0 ? (int)((double)doneCount / totalCount * 100) : 0,
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }


        [HttpPost]
        public JsonResult CreateDetail(Model.TransferDetails dt)
        {
            try
            {
                var actualWO = uow.TimeLines.Include(x => x.TransferDetails).Where(x => x.idTimeLine == dt.IdTimeLine).FirstOrDefault();

                if (string.IsNullOrEmpty(actualWO.Progetto.MediaLocation))
                {
                    actualWO.Progetto.MediaLocation = dt.source;
                    var othertc = uow.TimeLines.Where(x => x.idProgetto == actualWO.Progetto.idProgetto && x.TransferDetails.Count() == 0 && x.Laboratorio.Service.Description.Contains("ADR") && DbFunctions.TruncateTime(x.StartDate) >= DbFunctions.TruncateTime(actualWO.StartDate) && x.idTimeLine != actualWO.idTimeLine).ToList();
                    foreach (var item in othertc)
                    {
                        item.TransferDetails.Add(new Model.TransferDetails()
                        {
                            source = dt.source,
                            idStatus = dt.idStatus,
                            OnnlySource = dt.OnnlySource
                        });
                        // uow.TimeLines.AddOrUpdate(item);
                    }

                    uow.Progetti.AddOrUpdate(actualWO.Progetto);
                }
                uow.TransferDetails.AddOrUpdate(dt);
                uow.Commit();

            }
            catch (Exception ex)
            {

                throw;
            }

            return Json("");
        }
        //public class EventPostModel
        //{
        //    public EventViewModel Evento { get; set; }
        //    public List<TransferDetails> Details { get; set; }
        //}
        #endregion
        //    #region transfer
        //    [HttpPost]
        //    public JsonResult GetTransferTitles(string query)
        //    {
        //        var querybase = uow.Progetti.Where(x => x.IsActive && (x.Titolo.ToUpper().Contains(query.ToUpper()) || x.DisplayName.ToUpper().Contains(query.ToUpper()))).Select(x => new
        //        {
        //            Text = x.Titolo,
        //            displayname = !string.IsNullOrEmpty(x.DisplayName) ? x.DisplayName : "",
        //            ID = x.idProgetto,
        //            Director = x.Director

        //        }).ToList(); ;

        //        //var quaryBase = from p in uow.Progetti
        //        //                where ((p.Titolo.ToUpper().Contains(query.ToUpper()) || p.DisplayName.ToUpper().Contains(query.ToUpper())) && p.IsActive)
        //        //                select new { Id = p.idProgetto, Description = p.Titolo, Director = p.Director };

        //        var response = querybase.Select(r => new
        //        {
        //            Text = r.Text + (!string.IsNullOrEmpty(r.displayname) ? " (" + r.displayname + ")" : ""),
        //            ID = r.ID,
        //            Director = r.Director
        //        });

        //        return Json(response, JsonRequestBehavior.AllowGet);
        //    }
        //    public ActionResult TransferView(DateTime DateStart)
        //    {
        //        ViewBag.Date = DateStart.ToString("yyyy-mm-dd");
        //        return View();
        //    }
        //    public JsonResult GetTransferlistOld(DateTime? date)
        //    {
        //        try
        //        {
        //            var confirmed = (int)StatusEnum.CONFIRMED;
        //            var query = uow.TimeLines.Where(x => !x.Deleted && x.Laboratorio.Service.Description == "TRANSFER" && x.idStato == confirmed && x.TransferDetails.Count() > 0);
        //            if (date.HasValue)
        //            {
        //                query.Where(x => DbFunctions.TruncateTime(x.StartDate) == DbFunctions.TruncateTime(date));
        //            }

        //            var result = query.Select(x => new
        //            {
        //                Id = x.idTimeLine,
        //                Title = x.Progetto.Titolo,
        //                Data = DbFunctions.TruncateTime(x.StartDate),
        //                Start = x.StartDate,
        //                End = x.EndDate,
        //                Note = x.Note,

        //            })
        //                .ToList();

        //            // Se non ci sono risultati, restituisci un array vuoto
        //            if (result.Count == 0)
        //            {
        //                return Json(new object[] { });
        //            }

        //            return Json(result);
        //        }
        //        catch (Exception ex)
        //        {
        //            // Log dell'errore
        //            System.Diagnostics.Debug.WriteLine(ex.Message);

        //            // Restituisci un oggetto di errore che DataTables può gestire
        //            return Json(new { error = ex.Message });
        //        }
        //    }
        //    [HttpPost]
        //    public JsonResult GetTransferSpecialist()
        //    {
        //        var t_specialsts = uow.Utenti.Where(x => x.Attivo && x.Roleses.Any(r => r.Descrizione.ToUpper().Contains("TRANSFER"))).Select(x => new { id = x.IdUtente, username = x.UserName }).ToList();
        //        return Json(t_specialsts);
        //    }
        //    [HttpPost]
        //    public JsonResult ServerSideSearchAction(Infrastructure.DataTableDTO.DataTableAjaxPostModel model)
        //    {

        //        // action inside a standard controller
        //        int filteredResultsCount = 0;
        //        int totalResultsCount = 0;
        //        DateTime? dateFrom = String.IsNullOrEmpty(Request.Form["dateFrom"]) ? (DateTime?)null : Convert.ToDateTime(Request.Form["dateFrom"]);

        //        DateTime? dateTo = String.IsNullOrEmpty(Request.Form["dateTo"]) ? (DateTime?)null : Convert.ToDateTime(Request.Form["dateTo"]);
        //        int? projectId = String.IsNullOrEmpty(Request.Form["projectId"]) ? (int?)null : Convert.ToInt32(Request.Form["projectId"]);
        //        int? transferspecialistid = String.IsNullOrEmpty(Request.Form["transferspecialistid"]) ? (int?)null : Convert.ToInt32(Request.Form["transferspecialistid"]);
        //        Logger.Instance.Info("ServerSideSearchAction start");
        //        var res = SearchFunc(model, out filteredResultsCount, out totalResultsCount, dateFrom, dateTo, projectId, transferspecialistid);
        //        Logger.Instance.Info("ServerSideSearchAction end");

        //        return Json(new
        //        {
        //            // this is what datatables wants sending back
        //            draw = model.draw,
        //            recordsTotal = totalResultsCount,
        //            recordsFiltered = filteredResultsCount,
        //            data = res
        //        });
        //        //return Json(res);
        //    }

        //    private object SearchFunc(Infrastructure.DataTableDTO.DataTableAjaxPostModel model, out int filteredResultsCount, out int totalResultsCount, DateTime? dateFrom, DateTime? dateTo, int? projectId, int? transferspecialistid)
        //    {
        //        try
        //        {
        //            var searchList = model.columns.Where(x => x.search != null).Select(x => new SearchColumn
        //            {
        //                column = x.data,
        //                value = x.search.value,
        //                regex = x.search.value

        //            }).ToList();
        //            var take = model.length;
        //            var skip = model.start;

        //            string sortBy = "";
        //            bool sortDir = true;

        //            if (model.order != null)
        //            {
        //                // in this example we just default sort on the 1st column
        //                sortBy = model.columns[model.order[0].column].data;
        //                sortDir = model.order[0].dir.ToLower() == "asc";
        //            }
        //            Logger.Instance.Info("SearchFunc start");
        //            // search the dbase taking into consideration table sorting and paging
        //            var result = GetDataFromDbase(searchList, take, skip, sortBy, sortDir, out filteredResultsCount, out totalResultsCount, dateFrom, dateTo, projectId, transferspecialistid);
        //            Logger.Instance.Info("SearchFunc end");
        //            if (result == null)
        //            {
        //                // empty collection...
        //                return new List<object>();
        //            }
        //            return result;
        //        }
        //        catch (Exception ex)
        //        {

        //            throw;
        //        }

        //    }

        //    private object GetDataFromDbase(List<SearchColumn> searchBy, int take, int skip, string sortBy, bool sortDir, out int filteredResultsCount, out int totalResultsCount, DateTime? dateFrom, DateTime? dateTo, int? projectId, int? transferspecialistid)
        //    {
        //        filteredResultsCount = 0;
        //        totalResultsCount = 0;
        //        try
        //        {
        //            User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
        //            var confirmed = (int)StatusEnum.CONFIRMED;
        //            bool segregateoffice = true;
        //            if (user.Roleses.Any(x => x.Descrizione.ToUpper().Contains("SUPER")) || user.Roleses.Any(x => x.Descrizione.ToUpper().Contains("SYS")))
        //            {
        //                segregateoffice = false;
        //            }

        //            // Imposta date predefinite se non specificate
        //            //DateTime startDate = dateFrom;// ?? DateTime.Today;
        //            //DateTime endDate = dateTo;// ?? startDate.AddDays(1).AddSeconds(-1); // Fino alla fine della giornata

        //            // Crea i criteri di ricerca
        //            var searchCriteria = DynamicWhere(uow, searchBy);
        //            var andcriteria = new List<Expression<Func<TimeLine, bool>>>();
        //            if (dateFrom == null && dateTo == null && projectId == null && transferspecialistid == null)
        //            {
        //                andcriteria.Add(q => q.idStato == confirmed);
        //                // Imposta date predefinite se non specificate
        //                //dateFrom = dateFrom ?? DateTime.Today;
        //                //dateTo = dateTo ?? dateFrom.Value.AddDays(1).AddSeconds(-1); // Fino alla fine della giornata
        //            }

        //            // Aggiungi il criterio dell'ufficio solo se necessario
        //            if (segregateoffice)
        //            {
        //                andcriteria.Add(q => q.Laboratorio.IdOffice == user.IdOffice);
        //            }

        //            // Aggiungi condizioni per date
        //            if (dateFrom != null)
        //            {
        //                andcriteria.Add(q => DbFunctions.TruncateTime(q.StartDate) >= DbFunctions.TruncateTime(dateFrom.Value) && DbFunctions.TruncateTime(q.StartDate) <= DbFunctions.TruncateTime(dateTo.Value));

        //            }

        //            // Aggiungi condizione per projectId se presente
        //            if (projectId.HasValue)
        //            {
        //                andcriteria.Add(q => q.idProgetto == projectId.Value);
        //            }

        //            // Aggiungi condizione per transferspecialistid se presente
        //            if (transferspecialistid.HasValue)
        //            {
        //                andcriteria.Add(q => q.TransferDetails.Any(td => td.IdUser == transferspecialistid.Value));
        //            }

        //            // Unisci i criteri
        //            string properties = getproperties(string.IsNullOrEmpty(sortBy) ? "StartDate" : sortBy);
        //            var joinedandcriteria = andcriteria.Count > 0 ? ExpressionReplacer.Join(System.Linq.Expressions.Expression.And, andcriteria) : null;

        //            // Query di base
        //            var query = uow.TimeLines.Where(x => !x.Deleted && x.Laboratorio.Service.Description == "TRANSFER" && x.TransferDetails.Count() > 0);

        //            // Calcola il totale prima di applicare filtri aggiuntivi
        //            totalResultsCount = query.Count();

        //            // Applica i criteri in modo condizionale
        //            if (searchCriteria.Count() > 0)
        //            {
        //                var joinedSearchCriteria = ExpressionReplacer.Join(System.Linq.Expressions.Expression.And, searchCriteria);
        //                query = query.Where(joinedSearchCriteria);
        //            }

        //            // Applica sempre i criteri AND (date, projectId, ecc.)
        //            if (joinedandcriteria != null)
        //            {
        //                query = query.Where(joinedandcriteria);
        //            }

        //            // Calcola il numero di risultati filtrati
        //            filteredResultsCount = query.Count();
        //            Logger.Instance.Info("ServerSideSearchAction start query");

        //            // Ordina e applica paginazione
        //            var timelines = query.OrderByProperty<TimeLine>(properties, string.IsNullOrEmpty(sortBy) ? false : sortDir).Select(x => new
        //            {
        //                Timeline = x,
        //                Id = x.idTimeLine,
        //                Title = x.Progetto.Titolo,
        //                SecurityTitle = x.Progetto.DisplayName,
        //                Data = DbFunctions.TruncateTime(x.StartDate),
        //                Start = x.StartDate,
        //                End = x.EndDate,
        //                Note = x.Note,

        //            })
        //                .Skip(skip)
        //                .Take(take)
        //                .ToList();
        //            Logger.Instance.Info("ServerSideSearchAction end query");
        //            var result = timelines.Select(x =>
        //            {
        //                // Carica esplicitamente i dettagli con lo stato
        //                List<Model.TransferDetails> details = uow.TransferDetails.Where(td => td.IdTimeLine == x.Id)
        //                    .Include(td => td.Status).Include(td => td.user).ToList();

        //                // Calcola lo stato usando il metodo dedicato
        //                string status = GetTimelineStatus(details);

        //                // Calcola i conteggi
        //                int todoCount = details.Count(d => d.Status.Descrizione == "ToDo");
        //                int inProgressCount = details.Count(d => d.Status.Descrizione == "InProgress");
        //                int onHoldCount = details.Count(d => d.Status.Descrizione == "OnHold");
        //                int doneCount = details.Count(d => d.Status.Descrizione == "Done");
        //                var specialists = details.Select(detail =>
        //                {
        //                    // Ottieni l'ultimo username dalla cronologia, ordinata per data (discendente)
        //                    var latestUser = detail.TranfserDetailHistory
        //                        .OrderByDescending(h => h.Date)
        //                        .Select(h => h.User != null ? h.User.UserName : "")
        //                        .FirstOrDefault();

        //                    return new
        //                    {
        //                        Detail = detail,
        //                        Status = detail.Status.Descrizione,
        //                        TransferSpecialist = detail.user?.UserName,
        //                        LatestHistoryUser = latestUser ?? "N/A"
        //                    };
        //                }).ToList(); // details.SelectMany(d => d.TranfserDetailHistory).GroupBy(h => h.User).Select(u => u.Key.UserName);
        //                //x.details.Any(Dx=>Dx.IdUser.HasValue) ?string.Join(", ", x.details.Where(Dx => Dx.user!=null).Select(d=>d.user.UserName).ToList()):"";
        //                return new
        //                {
        //                    x.Id,
        //                    x.Title,
        //                    x.SecurityTitle,
        //                    x.Data,
        //                    x.Start,
        //                    x.End,
        //                    x.Note,
        //                    Status = status,
        //                    TotalDetails = details.Count,
        //                    ToDoCount = todoCount,
        //                    InProgressCount = inProgressCount,
        //                    OnHoldCount = onHoldCount,
        //                    DoneCount = doneCount,
        //                    Progress = details.Count > 0 ? (int)((double)doneCount / details.Count * 100) : 0,
        //                    Specialists = string.Join(", ", specialists.Where(xs => xs.TransferSpecialist != null).Select(xs => xs.TransferSpecialist).Distinct().ToList()),
        //                    WObtns = status,
        //                    //WObtns = details.Where(d=>d.Status.Descrizione.ToUpper()!="DONE").All(d=>d.Status.Descrizione.ToUpper()=="TODO") ? "TODO" 
        //                    //        : details.All(d => d.Status.Descrizione.ToUpper() == "DONE") ? "DONE"
        //                    //        : details.All(d => d.Status.Descrizione.ToUpper() == "ONHOLD") ? "ONHOLD" :
        //                    //        details.Any(d => d.Status.Descrizione.ToUpper() == "INPROGRESS") ? "INPROGRESS" :""
        //                };
        //            }).ToList();
        //            return result;
        //        }
        //        catch (Exception ex)
        //        {
        //            Logger.Instance.Error($"Error in getdatafrom db {ex.Message}");
        //            Logger.Instance.Error($"Error in getdatafrom db {ex.StackTrace}");
        //            throw;
        //        }
        //    }

        //    public List<Expression<Func<TimeLine, bool>>> DynamicWhere(IEDMSUnitOfWork entities, List<SearchColumn> searchValue)
        //    {
        //        var searchCriteria = new List<Expression<Func<TimeLine, bool>>>();
        //        DateTime retval = new DateTime();
        //        if (searchValue.Count() > 0)
        //        {
        //            foreach (var item in searchValue.Where(x => x.value != null))
        //            {
        //                switch (item.column.ToLower())
        //                {

        //                    default:
        //                        break;
        //                }







        //            }
        //        }

        //        return searchCriteria;
        //    }

        //    public string getproperties(string field)
        //    {
        //        string item = field.ToLower();
        //        string retvalue = "StartDate";
        //        switch (item.ToLower())
        //        {
        //            case "facility":
        //                retvalue = "Office.Legacy.Description";

        //                break;
        //            case "Id":
        //                retvalue = "idProgetto";
        //                break;
        //            case "titolo":
        //                retvalue = "Titolo";
        //                break;
        //            case "descrizionecliente":
        //                retvalue = "Cliente.DescrizioneCliente";
        //                break;
        //            case "director":
        //                retvalue = "Director";
        //                break;
        //            case "wo_number":
        //                retvalue = "WO_Number";
        //                break;
        //            case "active":
        //                retvalue = "IsActive";
        //                break;
        //            case "startdate":
        //                retvalue = "StartDate";
        //                break;
        //            case "creationdate":
        //                retvalue = "CreationDate";
        //                break;
        //            case "projectmanager":
        //                retvalue = "ProjectManager.FullName";
        //                break;
        //            case "bookers":
        //                retvalue = "BookersString";
        //                break;
        //            case "finalddate":
        //                retvalue = "FinalDeliveryDate";
        //                break;
        //            case "office":
        //                retvalue = "Office.Description";
        //                break;


        //            default:
        //                break;
        //        }
        //        return retvalue;
        //    }
        //    [HttpPost]
        //    public JsonResult GetTransferlist_wrong(DateTime? dateFrom, DateTime? dateTo, int? projectId, int? transferspecialistid,
        //int draw = 1, int start = 0, int length = 10, string search = "", string order = null)
        //    {
        //        try
        //        {
        //            // Get current user and check permissions
        //            User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
        //            var confirmed = (int)StatusEnum.CONFIRMED;
        //            bool segregateoffice = true;

        //            if (user.Roleses.Any(x => x.Descrizione.ToUpper().Contains("SUPER")) && user.Roleses.Any(x => x.Descrizione.ToUpper().Contains("SYS")))
        //            {
        //                segregateoffice = false;
        //            }

        //            // Base query
        //            var query = uow.TimeLines.Where(x => !x.Deleted && x.Laboratorio.Service.Description == "TRANSFER" && x.TransferDetails.Count() > 0);

        //            // Filter by date range if provided
        //            if (dateFrom.HasValue && dateTo.HasValue)
        //            {
        //                // Include both dates in the range by setting dateTo to end of day
        //                DateTime dateToEnd = dateTo.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
        //                query = query.Where(x => DbFunctions.TruncateTime(x.StartDate) >= DbFunctions.TruncateTime(dateFrom.Value) &&
        //                                        DbFunctions.TruncateTime(x.StartDate) <= DbFunctions.TruncateTime(dateToEnd));
        //            }
        //            else if (dateFrom.HasValue)
        //            {
        //                // Only "from date" specified
        //                query = query.Where(x => DbFunctions.TruncateTime(x.StartDate) >= DbFunctions.TruncateTime(dateFrom.Value));
        //            }
        //            else if (dateTo.HasValue)
        //            {
        //                // Only "to date" specified
        //                DateTime dateToEnd = dateTo.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
        //                query = query.Where(x => DbFunctions.TruncateTime(x.StartDate) <= DbFunctions.TruncateTime(dateToEnd));
        //            }

        //            // Filter by project ID if provided
        //            if (projectId.HasValue)
        //            {
        //                query = query.Where(x => x.idProgetto == projectId.Value);
        //            }
        //            // Filter by transfer specialist if provided
        //            else if (transferspecialistid.HasValue)
        //            {
        //                query = query.Where(x => x.TransferDetails.Any(t => t.IdUser == transferspecialistid.Value));
        //            }

        //            // Apply office segregation if needed
        //            if (segregateoffice && user.IdOffice > 0)
        //            {
        //                query = query.Where(x => x.Laboratorio.IdOffice == user.IdOffice);
        //            }

        //            // Apply search if provided
        //            if (!string.IsNullOrEmpty(search))
        //            {
        //                string searchLower = search.ToLower();
        //                query = query.Where(x => x.Progetto.Titolo.ToLower().Contains(searchLower) ||
        //                                         x.Note.ToLower().Contains(searchLower));
        //            }

        //            // Get total count before pagination
        //            int totalRecords = query.Count();
        //            int totalRecordsFiltered = totalRecords;

        //            // Apply ordering if provided
        //            // DataTables sends columns index and direction in the request
        //            int orderColumn = 0;
        //            string orderDir = "asc";
        //            bool hasOrderingInfo = false;

        //            // Get ordering parameters directly from Request
        //            if (Request["order[0][column]"] != null)
        //            {
        //                hasOrderingInfo = true;
        //                orderColumn = int.Parse(Request["order[0][column]"]);
        //                orderDir = Request["order[0][dir]"];
        //            }

        //            if (hasOrderingInfo)
        //            {
        //                // Get the name of the column to sort by
        //                string orderColumnName = Request["columns[" + orderColumn + "][data]"] ?? "Start";

        //                // Apply sorting based on column name
        //                switch (orderColumnName.ToLower())
        //                {
        //                    case "title":
        //                        query = orderDir.ToLower() == "asc"
        //                            ? query.OrderBy(x => x.Progetto.Titolo)
        //                            : query.OrderByDescending(x => x.Progetto.Titolo);
        //                        break;
        //                    case "start":
        //                        query = orderDir.ToLower() == "asc"
        //                            ? query.OrderBy(x => x.StartDate)
        //                            : query.OrderByDescending(x => x.StartDate);
        //                        break;
        //                    default:
        //                        // Default to sorting by start date
        //                        query = query.OrderBy(x => x.StartDate);
        //                        break;
        //                }
        //            }
        //            else
        //            {
        //                // Default sorting if no ordering info provided
        //                query = query.OrderBy(x => x.StartDate);
        //            }


        //            // Apply pagination
        //            var paginatedQuery = query.Skip(start).Take(length);

        //            // Get base data from database
        //            var timelines = paginatedQuery.Include(x => x.TransferDetails.Select(d => d.user))
        //                .Select(x => new
        //                {
        //                    Timeline = x,
        //                    Id = x.idTimeLine,
        //                    Title = x.Progetto.Titolo,
        //                    Data = DbFunctions.TruncateTime(x.StartDate),
        //                    Start = x.StartDate,
        //                    End = x.EndDate,
        //                    Note = x.Note,
        //                }).ToList();

        //            // Then calculate status for each timeline
        //            var result = timelines.Select(x =>
        //            {
        //                // Explicitly load details with status
        //                List<Model.TransferDetails> details = uow.TransferDetails.Where(td => td.IdTimeLine == x.Id)
        //                    .Include(td => td.Status).Include(td => td.user).ToList();

        //                // Calculate status using dedicated method
        //                string status = GetTimelineStatus(details);

        //                // Calculate counts
        //                int todoCount = details.Count(d => d.Status.Descrizione == "ToDo");
        //                int inProgressCount = details.Count(d => d.Status.Descrizione == "InProgress");
        //                int onHoldCount = details.Count(d => d.Status.Descrizione == "OnHold");
        //                int doneCount = details.Count(d => d.Status.Descrizione == "Done");

        //                var specialists = details.Select(detail =>
        //                {
        //                    // Get latest username from history, ordered by date (descending)
        //                    var latestUser = detail.TranfserDetailHistory
        //                        .OrderByDescending(h => h.Date)
        //                        .Select(h => h.User != null ? h.User.UserName : "")
        //                        .FirstOrDefault();

        //                    return new
        //                    {
        //                        Detail = detail,
        //                        Status = detail.Status.Descrizione,
        //                        TransferSpecialist = detail.user?.UserName,
        //                        LatestHistoryUser = latestUser ?? "N/A"
        //                    };
        //                }).ToList();

        //                return new
        //                {
        //                    x.Id,
        //                    x.Title,
        //                    x.Data,
        //                    x.Start,
        //                    x.End,
        //                    x.Note,
        //                    Status = status,
        //                    TotalDetails = details.Count,
        //                    ToDoCount = todoCount,
        //                    InProgressCount = inProgressCount,
        //                    OnHoldCount = onHoldCount,
        //                    DoneCount = doneCount,
        //                    Progress = details.Count > 0 ? (int)((double)doneCount / details.Count * 100) : 0,
        //                    Specialists = string.Join(", ", specialists.Where(xs => xs.TransferSpecialist != null).Select(xs => xs.TransferSpecialist).Distinct().ToList()),
        //                    WObtns = status,
        //                };
        //            }).ToList();

        //            // Format response for DataTables
        //            var response = new
        //            {
        //                draw = draw,
        //                recordsTotal = totalRecords,
        //                recordsFiltered = totalRecordsFiltered,
        //                data = result
        //            };

        //            return Json(response);
        //        }
        //        catch (Exception ex)
        //        {
        //            // Log error
        //            System.Diagnostics.Debug.WriteLine(ex.Message);
        //            // Return error object that DataTables can handle
        //            return Json(new
        //            {
        //                draw = draw,
        //                recordsTotal = 0,
        //                recordsFiltered = 0,
        //                data = new object[] { },
        //                error = "Server communication error: " + ex.Message
        //            });
        //        }
        //    }
        //    public JsonResult GetTransferlist_3(DateTime? dateFrom, DateTime? dateTo, int? projectId, int? transferspecialistid)
        //    {
        //        try
        //        {
        //            User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
        //            var confirmed = (int)StatusEnum.CONFIRMED;
        //            bool segregateoffice = true;

        //            if (user.Roleses.Any(x => x.Descrizione.ToUpper().Contains("SUPER")) && user.Roleses.Any(x => x.Descrizione.ToUpper().Contains("SYS")))
        //            {
        //                segregateoffice = false;
        //            }

        //            var query = uow.TimeLines.Where(x => !x.Deleted && x.Laboratorio.Service.Description == "TRANSFER" && x.TransferDetails.Count() > 0);

        //            // Apply date range filter if provided
        //            if (dateFrom.HasValue && dateTo.HasValue)
        //            {
        //                // Include both dates in the range by setting dateTo to end of day
        //                DateTime dateToEnd = dateTo.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
        //                query = query.Where(x => DbFunctions.TruncateTime(x.StartDate) >= DbFunctions.TruncateTime(dateFrom.Value) &&
        //                                         DbFunctions.TruncateTime(x.StartDate) <= DbFunctions.TruncateTime(dateToEnd));
        //            }
        //            else if (dateFrom.HasValue)
        //            {
        //                // Only "from date" specified
        //                query = query.Where(x => DbFunctions.TruncateTime(x.StartDate) >= DbFunctions.TruncateTime(dateFrom.Value));
        //            }
        //            else if (dateTo.HasValue)
        //            {
        //                // Only "to date" specified
        //                DateTime dateToEnd = dateTo.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
        //                query = query.Where(x => DbFunctions.TruncateTime(x.StartDate) <= DbFunctions.TruncateTime(dateToEnd));
        //            }

        //            if (projectId.HasValue)
        //            {
        //                query = query.Where(x => x.idProgetto == projectId.Value);
        //            }
        //            else if (transferspecialistid.HasValue)
        //            {
        //                query = query.Where(x => x.TransferDetails.Any(t => t.IdUser == transferspecialistid.Value));
        //                //query = query.Where(x => x.idStato == confirmed);
        //            }

        //            if (segregateoffice && user.IdOffice > 0)
        //            {
        //                query = query.Where(x => x.Laboratorio.IdOffice == user.IdOffice);
        //            }

        //            // Prima otteniamo i dati di base dal database
        //            var timelines = query.Include(X => X.TransferDetails.Select(D => D.user)).Select(x => new
        //            {
        //                Timeline = x,
        //                Id = x.idTimeLine,
        //                Title = x.Progetto.Titolo,
        //                Data = DbFunctions.TruncateTime(x.StartDate),
        //                Start = x.StartDate,
        //                End = x.EndDate,
        //                Note = x.Note,

        //            }).ToList();

        //            // Poi calcoliamo lo stato per ogni timeline
        //            var result = timelines.Select(x =>
        //            {
        //                // Carica esplicitamente i dettagli con lo stato
        //                List<Model.TransferDetails> details = uow.TransferDetails.Where(td => td.IdTimeLine == x.Id)
        //                    .Include(td => td.Status).Include(td => td.user).ToList();

        //                // Calcola lo stato usando il metodo dedicato
        //                string status = GetTimelineStatus(details);

        //                // Calcola i conteggi
        //                int todoCount = details.Count(d => d.Status.Descrizione == "ToDo");
        //                int inProgressCount = details.Count(d => d.Status.Descrizione == "InProgress");
        //                int onHoldCount = details.Count(d => d.Status.Descrizione == "OnHold");
        //                int doneCount = details.Count(d => d.Status.Descrizione == "Done");
        //                var specialists = details.Select(detail =>
        //                {
        //                    // Ottieni l'ultimo username dalla cronologia, ordinata per data (discendente)
        //                    var latestUser = detail.TranfserDetailHistory
        //                        .OrderByDescending(h => h.Date)
        //                        .Select(h => h.User != null ? h.User.UserName : "")
        //                        .FirstOrDefault();

        //                    return new
        //                    {
        //                        Detail = detail,
        //                        Status = detail.Status.Descrizione,
        //                        TransferSpecialist = detail.user?.UserName,
        //                        LatestHistoryUser = latestUser ?? "N/A"
        //                    };
        //                }).ToList();

        //                return new
        //                {
        //                    x.Id,
        //                    x.Title,
        //                    x.Data,
        //                    x.Start,
        //                    x.End,
        //                    x.Note,
        //                    Status = status,
        //                    TotalDetails = details.Count,
        //                    ToDoCount = todoCount,
        //                    InProgressCount = inProgressCount,
        //                    OnHoldCount = onHoldCount,
        //                    DoneCount = doneCount,
        //                    Progress = details.Count > 0 ? (int)((double)doneCount / details.Count * 100) : 0,
        //                    Specialists = string.Join(", ", specialists.Where(xs => xs.TransferSpecialist != null).Select(xs => xs.TransferSpecialist).Distinct().ToList()),
        //                    WObtns = status,
        //                };
        //            }).ToList();

        //            // Se non ci sono risultati, restituisci un array vuoto
        //            if (result.Count == 0)
        //            {
        //                return Json(new object[] { });
        //            }
        //            return Json(result);
        //        }
        //        catch (Exception ex)
        //        {
        //            // Log dell'errore
        //            System.Diagnostics.Debug.WriteLine(ex.Message);
        //            // Restituisci un oggetto di errore che DataTables può gestire
        //            return Json(new { error = "Server comunication error" });
        //        }
        //    }
        //    public JsonResult GetTransferlistold_2(DateTime? date, int? projectId, int? transferspecialistid)
        //    {
        //        try
        //        {
        //            User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
        //            var confirmed = (int)StatusEnum.CONFIRMED;
        //            bool segregateoffice = true;
        //            if (user.Roleses.Any(x => x.Descrizione.ToUpper().Contains("SUPER")) && user.Roleses.Any(x => x.Descrizione.ToUpper().Contains("SYS")))
        //            {
        //                segregateoffice = false;
        //            }
        //            var query = uow.TimeLines.Where(x => !x.Deleted && x.Laboratorio.Service.Description == "TRANSFER" && x.TransferDetails.Count() > 0);
        //            if (date.HasValue)
        //            {
        //                query = query.Where(x => DbFunctions.TruncateTime(x.StartDate) == DbFunctions.TruncateTime(date.Value));
        //            }
        //            if (projectId.HasValue)
        //            {
        //                query = query.Where(x => x.idProgetto == projectId.Value);
        //            }
        //            else if (transferspecialistid.HasValue)
        //            {
        //                query = query.Where(x => x.TransferDetails.Any(t => t.IdUser == transferspecialistid.Value));
        //                //query = query.Where(x => x.idStato == confirmed);
        //            }
        //            if (segregateoffice && user.IdOffice > 0)
        //            {
        //                query = query.Where(x => x.Laboratorio.IdOffice == user.IdOffice);
        //            }
        //            // Prima otteniamo i dati di base dal database
        //            var timelines = query.Include(X => X.TransferDetails.Select(D => D.user)).Select(x => new
        //            {
        //                Timeline = x,
        //                Id = x.idTimeLine,
        //                Title = x.Progetto.Titolo,
        //                Data = DbFunctions.TruncateTime(x.StartDate),
        //                Start = x.StartDate,
        //                End = x.EndDate,
        //                Note = x.Note,

        //            }).ToList();

        //            // Poi calcoliamo lo stato per ogni timeline
        //            var result = timelines.Select(x =>
        //            {
        //                // Carica esplicitamente i dettagli con lo stato
        //                List<Model.TransferDetails> details = uow.TransferDetails.Where(td => td.IdTimeLine == x.Id)
        //                    .Include(td => td.Status).Include(td => td.user).ToList();

        //                // Calcola lo stato usando il metodo dedicato
        //                string status = GetTimelineStatus(details);

        //                // Calcola i conteggi
        //                int todoCount = details.Count(d => d.Status.Descrizione == "ToDo");
        //                int inProgressCount = details.Count(d => d.Status.Descrizione == "InProgress");
        //                int onHoldCount = details.Count(d => d.Status.Descrizione == "OnHold");
        //                int doneCount = details.Count(d => d.Status.Descrizione == "Done");
        //                var specialists = details.Select(detail =>
        //                {
        //                    // Ottieni l'ultimo username dalla cronologia, ordinata per data (discendente)
        //                    var latestUser = detail.TranfserDetailHistory
        //                        .OrderByDescending(h => h.Date)
        //                        .Select(h => h.User != null ? h.User.UserName : "")
        //                        .FirstOrDefault();

        //                    return new
        //                    {
        //                        Detail = detail,
        //                        Status = detail.Status.Descrizione,
        //                        TransferSpecialist = detail.user?.UserName,
        //                        LatestHistoryUser = latestUser ?? "N/A"
        //                    };
        //                }).ToList(); // details.SelectMany(d => d.TranfserDetailHistory).GroupBy(h => h.User).Select(u => u.Key.UserName);
        //                //x.details.Any(Dx=>Dx.IdUser.HasValue) ?string.Join(", ", x.details.Where(Dx => Dx.user!=null).Select(d=>d.user.UserName).ToList()):"";
        //                return new
        //                {
        //                    x.Id,
        //                    x.Title,
        //                    x.Data,
        //                    x.Start,
        //                    x.End,
        //                    x.Note,
        //                    Status = status,
        //                    TotalDetails = details.Count,
        //                    ToDoCount = todoCount,
        //                    InProgressCount = inProgressCount,
        //                    OnHoldCount = onHoldCount,
        //                    DoneCount = doneCount,
        //                    Progress = details.Count > 0 ? (int)((double)doneCount / details.Count * 100) : 0,
        //                    Specialists = string.Join(", ", specialists.Where(xs => xs.TransferSpecialist != null).Select(xs => xs.TransferSpecialist).Distinct().ToList()),
        //                    WObtns = status,
        //                    //WObtns = details.Where(d=>d.Status.Descrizione.ToUpper()!="DONE").All(d=>d.Status.Descrizione.ToUpper()=="TODO") ? "TODO" 
        //                    //        : details.All(d => d.Status.Descrizione.ToUpper() == "DONE") ? "DONE"
        //                    //        : details.All(d => d.Status.Descrizione.ToUpper() == "ONHOLD") ? "ONHOLD" :
        //                    //        details.Any(d => d.Status.Descrizione.ToUpper() == "INPROGRESS") ? "INPROGRESS" :""
        //                };
        //            }).ToList();

        //            // Se non ci sono risultati, restituisci un array vuoto
        //            if (result.Count == 0)
        //            {
        //                return Json(new object[] { });
        //            }
        //            return Json(result);
        //        }
        //        catch (Exception ex)
        //        {
        //            // Log dell'errore
        //            System.Diagnostics.Debug.WriteLine(ex.Message);
        //            // Restituisci un oggetto di errore che DataTables può gestire
        //            return Json(new { error = "Server comunication error" });
        //        }
        //    }

        //    public JsonResult GetUpdatedTransferRow(int parentId)
        //    {
        //        try
        //        {
        //            // Ottieni la timeline
        //            var timeline = uow.TimeLines.Find(parentId);
        //            if (timeline == null)
        //            {
        //                return Json(new { error = "Timeline non trovata" });
        //            }

        //            // Carica i dettagli con lo stato
        //            var details = uow.TransferDetails.Where(td => td.IdTimeLine == parentId)
        //                .Include(td => td.Status).ToList();

        //            // Calcola lo stato usando il metodo dedicato
        //            string status = GetTimelineStatus(details);

        //            // Calcola i conteggi
        //            int todoCount = details.Count(d => d.Status.Descrizione == "ToDo");
        //            int inProgressCount = details.Count(d => d.Status.Descrizione == "InProgress");
        //            int onHoldCount = details.Count(d => d.Status.Descrizione == "OnHold");
        //            int doneCount = details.Count(d => d.Status.Descrizione == "Done");

        //            var result = new
        //            {
        //                Id = parentId,
        //                Title = timeline.Progetto.Titolo,
        //                Data = timeline.StartDate.Date,
        //                Start = timeline.StartDate,
        //                End = timeline.EndDate,
        //                Note = timeline.Note,
        //                Status = status,
        //                TotalDetails = details.Count,
        //                ToDoCount = todoCount,
        //                InProgressCount = inProgressCount,
        //                OnHoldCount = onHoldCount,
        //                DoneCount = doneCount,
        //                Progress = details.Count > 0 ? (int)((double)doneCount / details.Count * 100) : 0
        //            };

        //            return Json(result);
        //        }
        //        catch (Exception ex)
        //        {
        //            return Json(new { error = ex.Message });
        //        }
        //    }

        //    // Metodo per determinare lo stato complessivo di una timeline
        //    private string GetTimelineStatus(IEnumerable<Model.TransferDetails> details)
        //    {
        //        if (details == null || !details.Any())
        //            return "ToDo";

        //        // Se tutti i dettagli sono Done, l'intera timeline è Done
        //        if (details.All(d => d.Status.Descrizione == "Done"))
        //            return "Done";

        //        // Se almeno un dettaglio è InProgress, la timeline è InProgress
        //        if (details.Any(d => d.Status.Descrizione == "InProgress"))
        //            return "InProgress";

        //        // Se almeno un dettaglio è OnHold e nessuno è InProgress, la timeline è OnHold
        //        if (details.Any(d => d.Status.Descrizione == "OnHold"))
        //            return "OnHold";

        //        // Se nessuna delle condizioni sopra è vera, la timeline è ToDo
        //        return "ToDo";
        //    }
        //    public JsonResult GetTransferDetails(int Id)
        //    {
        //        var zerodate = DateTime.MinValue;
        //        var result = uow.TransferDetails.Where(x => x.IdTimeLine == Id).Select(x => new
        //        {
        //            Id = x.IdTransferDetails,
        //            Episode = x.episodes,
        //            Status = x.Status.Descrizione,
        //            Start = x.start.HasValue ? x.start.Value : zerodate,
        //            End = x.end.HasValue ? x.end.Value : zerodate,
        //            Notes = x.Notes,
        //            User = x.TranfserDetailHistory.OrderByDescending(h => h.Date)
        //                                 .Select(h => h.User.UserName)
        //                                 .FirstOrDefault() ?? ""
        //        }).ToList();
        //        return Json(result);
        //    }

        //    [HttpPost]
        //    public JsonResult ChangeStatusTDetail(int id, string currentStatus, string newStatus)
        //    {
        //        try
        //        {
        //            // Ottieni l'utente corrente
        //            User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
        //            if (user == null || !user.Roleses.Any(x => x.Descrizione.ToUpper().Contains("TRANSFER") || x.Descrizione.ToUpper().Contains("SUPER")))

        //            {
        //                return Json(new { success = false, message = "Utente non trovato o non autorizzato" });
        //            }

        //            // Recupera gli stati e trova il nuovo stato
        //            var statuses = uow.TransferStatus.ToList();
        //            var newstatus = statuses.Where(x => x.Descrizione.ToUpper() == newStatus.ToUpper()).FirstOrDefault();
        //            if (newstatus == null)
        //            {
        //                return Json(new { success = false, message = "Nuovo stato non valido" });
        //            }

        //            // Recupera il dettaglio del trasferimento
        //            var detail = uow.TransferDetails.Find(id);
        //            if (detail == null)
        //            {
        //                return Json(new { success = false, message = "Dettaglio trasferimento non trovato" });
        //            }

        //            // Crea la descrizione dell'azione
        //            string description = $"Stato modificato da '{currentStatus}' a '{newStatus}'";

        //            // Aggiungi informazioni aggiuntive in base al cambio di stato
        //            if (currentStatus.ToUpper() != "INPROGRESS" && newStatus.ToUpper() == "INPROGRESS")
        //            {
        //                description += ". Inizio lavoro.";
        //            }
        //            else if (newStatus.ToUpper() == "ONHOLD")
        //            {
        //                description += ". Lavoro messo in pausa.";
        //            }
        //            else if (newStatus.ToUpper() == "DONE")
        //            {
        //                description += ". Lavoro completato.";
        //            }

        //            // Crea la nuova istanza di history
        //            TranfserDetailHistory history = new TranfserDetailHistory()
        //            {
        //                Date = DateTime.Now,
        //                IdTransferDetail = detail.IdTransferDetails,
        //                Description = description,
        //                IdUser = user.IdUtente  // Associa l'utente corrente alla history
        //            };

        //            // Aggiorna lo stato del dettaglio
        //            detail.idStatus = newstatus.idStato;

        //            // Gestisci tempi di inizio e fine e assegnazione utente
        //            if (newStatus.ToUpper() == "INPROGRESS" && detail.start == null)
        //            {
        //                detail.start = DateTime.Now;
        //                detail.IdUser = user.IdUtente;
        //                description += " Timestamp di inizio registrato.";
        //            }
        //            else if (newStatus.ToUpper() == "DONE" && detail.end == null)
        //            {
        //                detail.end = DateTime.Now;
        //                description += " Timestamp di fine registrato.";
        //            }

        //            // Aggiungi la history
        //            detail.TranfserDetailHistory.Add(history);


        //            // Salva le modifiche
        //            uow.Commit();
        //            //check for Timelinestatus
        //            var WO = uow.TimeLines.Find(detail.IdTimeLine);
        //            if (WO.TransferDetails.All(x => x.Status.Descrizione.ToUpper() == "DONE"))
        //            {
        //                WO.idStato = (int)StatusEnum.COMPLETED;
        //                uow.TimeLines.AddOrUpdate(WO);
        //                uow.Commit();
        //            }
        //            // Restituisci il risultato con i dati aggiornati
        //            return Json(new
        //            {
        //                success = true,
        //                message = "Stato aggiornato con successo",
        //                detail = new
        //                {
        //                    Id = detail.IdTransferDetails,
        //                    Status = newStatus,
        //                    Start = detail.start,
        //                    End = detail.end,
        //                    User = user?.UserName
        //                }
        //            });
        //        }
        //        catch (Exception ex)
        //        {
        //            return Json(new { success = false, message = ex.Message });
        //        }
        //    }
        //    [HttpPost]
        //    public JsonResult ChangeStatusWO(int idWO, string newStatus)
        //    {
        //        try
        //        {
        //            // Recupera il WO
        //            var WO = uow.TimeLines.Find(idWO);
        //            if (WO == null)
        //            {
        //                return Json(new { success = false, message = "Work Order non trovato" });
        //            }

        //            // Ottieni l'utente corrente
        //            User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
        //            if (user == null || !user.Roleses.Any(x => x.Descrizione.ToUpper().Contains("TRANSFER") || x.Descrizione.ToUpper().Contains("SUPER")))
        //            {
        //                return Json(new { success = false, message = "Utente non trovato o non autorizzato" });
        //            }

        //            // Recupera gli stati e trova il nuovo stato
        //            var statuses = uow.TransferStatus.ToList();
        //            var newStatusObj = statuses.Where(x => x.Descrizione.ToUpper() == newStatus.ToUpper()).FirstOrDefault();
        //            if (newStatusObj == null)
        //            {
        //                return Json(new { success = false, message = "Nuovo stato non valido" });
        //            }

        //            // Ottieni lo stato corrente del WO
        //            var currentStatusObj = statuses.FirstOrDefault(s => s.idStato == WO.idStato);
        //            string currentStatus = currentStatusObj?.Descrizione ?? "Sconosciuto";

        //            // Dizionario per l'ordinamento degli stati
        //            Dictionary<string, int> statusOrder = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        //    {
        //        { "TODO", 1 },
        //        { "INPROGRESS", 2 },
        //        { "ONHOLD", 3 },
        //        { "DONE", 4 }
        //    };

        //            // Verifica se il nuovo stato è valido nell'ordinamento
        //            if (!statusOrder.ContainsKey(newStatus.ToUpper()))
        //            {
        //                return Json(new { success = false, message = "Stato non riconosciuto nell'ordinamento" });
        //            }

        //            int newStatusValue = statusOrder[newStatus.ToUpper()];

        //            // Lo stato del WO verrà aggiornato dopo aver gestito i dettagli

        //            // Seleziona i dettagli da aggiornare in base a regole più appropriate
        //            var detailsToUpdate = new List<Model.TransferDetails>();

        //            // Applica regole diverse in base al nuovo stato
        //            switch (newStatus.ToUpper())
        //            {
        //                case "TODO":
        //                    // Quando un WO torna a TODO, solo i dettagli in INPROGRESS o ONHOLD tornano a TODO
        //                    detailsToUpdate = WO.TransferDetails
        //                        .Where(td => td.Status.Descrizione.ToUpper() == "INPROGRESS" ||
        //                                     td.Status.Descrizione.ToUpper() == "ONHOLD")
        //                        .ToList();
        //                    break;

        //                case "INPROGRESS":
        //                    // Quando un WO va in INPROGRESS, solo i dettagli in TODO o ONHOLD vanno in INPROGRESS
        //                    detailsToUpdate = WO.TransferDetails
        //                        .Where(td => td.Status.Descrizione.ToUpper() == "TODO" ||
        //                                     td.Status.Descrizione.ToUpper() == "ONHOLD")
        //                        .ToList();
        //                    break;

        //                case "ONHOLD":
        //                    // Quando un WO va in ONHOLD, solo i dettagli in INPROGRESS vanno in ONHOLD
        //                    detailsToUpdate = WO.TransferDetails
        //                        .Where(td => td.Status.Descrizione.ToUpper() == "INPROGRESS")
        //                        .ToList();
        //                    break;

        //                case "DONE":
        //                    // Quando un WO va in DONE, forziamo a DONE tutti i dettagli non ancora completati
        //                    detailsToUpdate = WO.TransferDetails
        //                        .Where(td => td.Status.Descrizione.ToUpper() != "DONE")
        //                        .ToList();
        //                    break;
        //            }

        //            List<object> updatedDetails = new List<object>();

        //            foreach (var detail in detailsToUpdate)
        //            {
        //                string detailCurrentStatus = detail.Status.Descrizione;

        //                // Crea la descrizione dell'azione
        //                string description = $"Stato modificato da '{detailCurrentStatus}' a '{newStatus}' (cambio stato globale del WO)";

        //                // Aggiungi informazioni aggiuntive in base al cambio di stato
        //                if (detailCurrentStatus.ToUpper() != "INPROGRESS" && newStatus.ToUpper() == "INPROGRESS")
        //                {
        //                    description += ". Inizio lavoro.";
        //                }
        //                else if (newStatus.ToUpper() == "ONHOLD")
        //                {
        //                    description += ". Lavoro messo in pausa.";
        //                }
        //                else if (newStatus.ToUpper() == "DONE")
        //                {
        //                    description += ". Lavoro completato.";
        //                }

        //                // Crea la nuova istanza di history
        //                TranfserDetailHistory history = new TranfserDetailHistory()
        //                {
        //                    Date = DateTime.Now,
        //                    IdTransferDetail = detail.IdTransferDetails,
        //                    Description = description,
        //                    IdUser = user.IdUtente
        //                };

        //                // Aggiorna lo stato del dettaglio
        //                detail.idStatus = newStatusObj.idStato;
        //                detail.Status = newStatusObj;

        //                // Gestisci tempi di inizio e fine e assegnazione utente
        //                if (newStatus.ToUpper() == "INPROGRESS" && detail.start == null)
        //                {
        //                    detail.start = DateTime.Now;
        //                    detail.IdUser = user.IdUtente;
        //                    description += " Timestamp di inizio registrato.";
        //                }
        //                else if (newStatus.ToUpper() == "DONE" && detail.end == null)
        //                {
        //                    detail.idStatus = statuses.Where(x => x.Descrizione.ToUpper() == "DONE").First().idStato;
        //                    detail.end = DateTime.Now;
        //                    description += " Timestamp di fine registrato.";
        //                }

        //                // Aggiungi la history
        //                detail.TranfserDetailHistory.Add(history);

        //                // Aggiungi i dettagli aggiornati alla lista di risposta
        //                updatedDetails.Add(new
        //                {
        //                    Id = detail.IdTransferDetails,
        //                    Status = newStatus,
        //                    Start = detail.start,
        //                    End = detail.end,
        //                    User = user?.UserName
        //                });
        //            }

        //            // Se stiamo impostando lo stato a DONE, verifichiamo se tutti i dettagli sono DONE
        //            // Questo è solo per garantire coerenza nel caso in cui ci siano dettagli che erano già DONE
        //            if (newStatus.ToUpper() == "DONE")
        //            {
        //                // Se tutti i dettagli sono nello stato DONE, impostiamo lo stato del WO su COMPLETED
        //                if (WO.TransferDetails.All(x => x.Status.Descrizione.ToUpper() == "DONE"))
        //                {
        //                    WO.idStato = (int)StatusEnum.COMPLETED;
        //                }
        //                // Altrimenti, se ci sono ancora alcuni dettagli non completati, non possiamo impostare lo stato a DONE
        //                else
        //                {
        //                    return Json(new
        //                    {
        //                        success = false,
        //                        message = "Non è possibile impostare lo stato del WO a DONE poiché non tutti i dettagli sono completati. Completare prima tutti i dettagli."
        //                    });
        //                }
        //            }

        //            // Salva le modifiche
        //            uow.Commit();

        //            var doneCount = WO.TransferDetails.Count(x => x.Status.Descrizione.ToUpper() == "DONE");
        //            var inProgressCount = WO.TransferDetails.Count(x => x.Status.Descrizione.ToUpper() == "INPROGRESS");
        //            var onHoldCount = WO.TransferDetails.Count(x => x.Status.Descrizione.ToUpper() == "ONHOLD");
        //            var todoCount = WO.TransferDetails.Count - (doneCount + inProgressCount + onHoldCount);
        //            var totalCount = WO.TransferDetails.Count;
        //            // Restituisci il risultato con i dati aggiornati
        //            return Json(new
        //            {
        //                success = true,
        //                message = $"Stato del WO aggiornato da '{currentStatus}' a '{newStatus}' con successo. {detailsToUpdate.Count} dettagli aggiornati.",
        //                woId = WO.idTimeLine,
        //                woStatus = newStatus,
        //                doneCount = doneCount,
        //                inProgressCount = inProgressCount,
        //                onHoldCount = onHoldCount,
        //                todoCount = todoCount,
        //                totalCount = totalCount,
        //                updatedDetails = updatedDetails,
        //                progress = totalCount > 0 ? (int)((double)doneCount / totalCount * 100) : 0,
        //            });
        //        }
        //        catch (Exception ex)
        //        {
        //            return Json(new { success = false, message = ex.Message });
        //        }
        //    }


        //    [HttpPost]
        //    public JsonResult CreateDetail(Model.TransferDetails dt)
        //    {
        //        try
        //        {
        //            var actualWO = uow.TimeLines.Include(x => x.TransferDetails).Where(x => x.idTimeLine == dt.IdTimeLine).FirstOrDefault();

        //            if (string.IsNullOrEmpty(actualWO.Progetto.MediaLocation))
        //            {
        //                actualWO.Progetto.MediaLocation = dt.source;
        //                var othertc = uow.TimeLines.Where(x => x.idProgetto == actualWO.Progetto.idProgetto && x.TransferDetails.Count() == 0 && x.Laboratorio.Service.Description.Contains("ADR") && DbFunctions.TruncateTime(x.StartDate) >= DbFunctions.TruncateTime(actualWO.StartDate) && x.idTimeLine != actualWO.idTimeLine).ToList();
        //                foreach (var item in othertc)
        //                {
        //                    item.TransferDetails.Add(new Model.TransferDetails()
        //                    {
        //                        source = dt.source,
        //                        idStatus = dt.idStatus,
        //                        OnnlySource = dt.OnnlySource
        //                    });
        //                    // uow.TimeLines.AddOrUpdate(item);
        //                }

        //                uow.Progetti.AddOrUpdate(actualWO.Progetto);
        //            }
        //            uow.TransferDetails.AddOrUpdate(dt);
        //            uow.Commit();

        //        }
        //        catch (Exception ex)
        //        {

        //            throw;
        //        }

        //        return Json("");
        //    }
        //    //public class EventPostModel
        //    //{
        //    //    public EventViewModel Evento { get; set; }
        //    //    public List<TransferDetails> Details { get; set; }
        //    //}
        //    #endregion



    }

    public class TimeLineDto
    {

        public int? IdTimeLine { get; set; }
        public int? idstudio { get; set; }
        public int? idresource { get; set; }
        public int? ideditor { get; set; }

        public DateTime start { get; set; }
        public DateTime end { get; set; }
        // public List<DubbingSession> details { get; set; }

        //  public List<TimeLineDetail> details { get; set; }
        //public List<Tdetail> details { get; set; }
    }
    public class MyInitArgs
    {
        public bool landing { get; set; }
        public string datestart { get; set; }
        public string dateend { get; set; }
        public int service { get; set; }
        public int days { get; set; }
        public int zoomHfrom { get; set; }
        public int zoomHto { get; set; }
        public string viewtype { get; set; }
        public string labsarray { get; set; }
        public string techsarray { get; set; }

        public string dirsarray { get; set; }


    }

    public enum AlertCauses
    {
        [Description("Missing SE")]
        MissingSE = 1,
        [Description("Missing WO")]
        MissingWO = 2,
        [Description("Missing BOOK")]
        MissingBook = 3,
        Other = 4

    }

    public class Alerts
    {
        public int AlertCause { get; set; }
        public int Idproject { get; set; }
        public DateTime dateWO { get; set; }
        public bool Danger { get; set; }
        public bool Warning { get; set; }

        public string Message { get; set; }

    }
    public class TLVM
    {
        public int? idRisorsa { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

    }
    public class resultAbsences
    {
        public string Cognome { get; set; }
        public string Nome { get; set; }
        public string Period { get; set; }
    }
    public class WOInfo
    {
        public string Resource { get; set; }
        public string Character { get; set; }

        public int Lines { get; set; }

    }
    public class eventcalendar
    {

        public string title { get; set; }
        public DateTime start { get; set; }
        public DateTime end { get; set; }
        public bool allDay { get; set; }
        public int id { get; set; }

        public string description { get; set; }
    }

    public class MyClass
    {
    }

    public class DiaryEvent
    {
        public int Id { get; set; }
        public int SomeImportantKeyID { get; set; }

        public string StartDateString { get; set; }
        public string EndDateString { get; set; }
        public string Title { get; set; }

    }



    public class Autocomplete
    {
        public int Id { get; set; }



        public string Name { get; set; }
    }

    public class Autocomplete2
    {
        public int Id { get; set; }


        public int? IdTemp { get; set; }
        public string Name { get; set; }
    }

}
