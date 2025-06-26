using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Migrations;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Mvc;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;
using DayPilot.Web.Ui;
using DayPilot.Web.Ui.Enums;
using DayPilot.Web.Ui.Events;
using DayPilot.Web.Ui.Events.Scheduler;

using Web.Infrastructure;

using Elmah;
using Microsoft.Ajax.Utilities;

using WebGrease.Css.Extensions;
using CallBackUpdateType = DayPilot.Web.Mvc.Enums.CallBackUpdateType;
using DayPilotScheduler = DayPilot.Web.Mvc.DayPilotScheduler;
using Resource = DayPilot.Web.Mvc.Resource;
using ResourceCollection = DayPilot.Web.Mvc.ResourceCollection;
using Year = DayPilot.Web.Mvc.Utils.Year;
using DayPilot.Web.Mvc.Events.Scheduler;
using EDMS_Scheduler.Web.Models;


namespace EDMS_Scheduler.Web.Controllers
{

    public class QCController : Controller
    {
        private IEDMSUnitOfWork uow;
        public static DateTime s_date;
        public static DateTime e_date;
        public static string stdate = null;
        private static ResourceCollection resultres;
        //
        // GET: /QC/
        public QCController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }
        public ActionResult Index()
        {
            Dictionary<int, string> ViewsDic = new Dictionary<int, string>();

            resultres = new ResourceCollection();
            User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
            Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();
            List<Laboratorio> laboratori = office == null
                ? uow.Laboratori.Where(l => l.isActive && l.IdOffice == user.IdOffice).OrderBy(l => l.Position).ToList()
                : uow.Laboratori.Where(l => l.isActive && l.Descrizione.ToUpper().Contains("MIX"))
                    .OrderBy(l => l.Position)
                    .ToList();
            foreach (Laboratorio l in laboratori)
            {
                resultres.Add(new Resource { Name = l.Descrizione, Id = l.idLaboratorio.ToString() });
            }
            ViewBag.ListaLabs = laboratori;
            Session["ViewType"] = null;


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

            SelectList Zooms = new SelectList(zooms, "IdZoom", "Descrizione");
            ViewBag.ZoomTo = Zooms;


            SelectList Views = new SelectList(ViewsDic.ToList().Select(x => new { IdView = x.Key, Descrizione = x.Value }), "IdView", "Descrizione");
            ViewBag.Views = Views;


            return View();
        }
        public ActionResult Backend()
        {
            return new Dps(uow).CallBack(this);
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
                resultres = new ResourceCollection();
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
                //style=\"font-weight: bold\
                if (e.Level == 0)
                {
                    e.InnerHtml = String.Format("<span style=\"font-weigh:bold\" \">{0} {1} {2}</span>", e.Start.DayOfWeek, e.Start.Day, CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(e.Start.Month));
                }
                if (e.Level > 0 && e.Start.Hour >= 8)
                    e.InnerHtml = String.Format("<span \">{0}</span>", e.Start.ToString("HH:mm"));
                else if (e.Start.Hour < 8 && e.Level > 0)
                {
                    e.InnerHtml = String.Format("<span \">{0}</span>", e.Start.ToString("HH:mm"));
                    e.Visible = false;
                }
            }


            protected override void OnIncludeCell(IncludeCellArgs e)
            {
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
                int id = Convert.ToInt32(e.Id);
                TimeLine timeline = uow.TimeLines.Where(t => t.idTimeLine == id).SingleOrDefault();
                User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                user.IdOffice = user.IdOffice == 0 ? user.IdOffice = 2 : user.IdOffice;
                Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();
                List<WOInfo> WOInfos = new List<WOInfo>();
                StringBuilder sb = new StringBuilder();
                sb.Append("<br/><b><u>Resources</u></b><br/>");
                if (timeline.Laboratorio.Descrizione.ToUpper().Contains("MIX"))
                {
                    e.BubbleHtml = string.Format("<span style=\"color:#FFF\">{0}<br/>{1} - {2}<br/>Direttore: {3}<br/>{4}<br/>Risorsa: {5}<br/><b>Q.C.: {6}</b><br/>{7}</span>",
                                    timeline.Progetto.Cliente.DescrizioneCliente,
                                    timeline.StartDate.ToShortTimeString(),
                                    timeline.EndDate.ToShortTimeString(),
                                    timeline.Progetto.Director,
                                    timeline.Progetto.Titolo,
                                    timeline.Risorsa != null ? timeline.Risorsa.Cognome + " " + timeline.Risorsa.Nome : "",
                                    timeline.idQualityChecker != null ? timeline.QualityChecker.Cognome + " " + timeline.QualityChecker.Nome : "",
                                    timeline.Note != null ? "<b>-- Special Instruction --</b> <br/> " + timeline.Note : "");
                }
                else
                {
                    e.BubbleHtml = string.Format("<span style=\"color:#FFF\">{0}<br/>{1} - {2}<br/>Direttore: {3}<br/>{4}<br/>Risorsa: {5}<br/>{6}</span>",
                                        timeline.Progetto.Cliente.DescrizioneCliente,
                                        timeline.StartDate.ToShortTimeString(),
                                        timeline.EndDate.ToShortTimeString(),
                                        timeline.Progetto.Director,
                                        timeline.Progetto.Titolo,
                                        timeline.Risorsa != null ? timeline.Risorsa.Cognome + " " + timeline.Risorsa.Nome : "",
                                         timeline.Note != null ? "<b>-- Special Instruction --</b> <br/> " + timeline.Note : "");
                }
                if (office.IdOffice == 1)
                {



                }
                else
                {
                    RetrieveWOInfoMilan.RetrieveWOInfo rwiInfo = new RetrieveWOInfoMilan.RetrieveWOInfo();
                    // DebugWOInfo.RetrieveWOInfo rwiInfo = new DebugWOInfo.RetrieveWOInfo();

                    //RetrieveWOInfoMilan.WOInfo clientMI = new RetrieveWOInfoMilan.WOInfo();
                    var resMI = rwiInfo.GetInfo(timeline.StartDate, timeline.EndDate, timeline.idProgetto).ToList();
                    foreach (var item in resMI)
                    {
                        //sb.Append()
                    }
                    // WOInfos = resMI.ToList();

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
                User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                // only load the data if an update was requested by an Update() call
                //if (UpdateType == CallBackUpdateType.None)
                //{
                //    return;
                //}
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
                        DateTime start = StartDate;// DynamicLoading ? ViewPort.Start : StartDate;
                        if (stdate != null)
                        {
                            start =
                                Convert.ToDateTime(stdate);
                        }

                        DateTime end = start.AddHours(23).AddMinutes(59);//DynamicLoading ? ViewPort.End.AddDays(1) : EndDate);

                        //Separators.Clear();
                        //Separators.Add(DateTime.Now, Color.Red);
                        //start, end, (string)ClientState["filter"]
                        var timelines =
                            user.IdOffice > 0 ?
                            uow.TimeLines.Include(x => x.Risorsa).Include(x => x.Progetto).Where(x => x.StartDate >= start && x.EndDate <= end && !x.Deleted && x.idQualityChecker==user.IdUtente):
                            uow.TimeLines.Include(x => x.Risorsa).Include(x => x.Progetto).Where(x => x.StartDate >= start && x.EndDate <= end && !x.Deleted );//.ToList();
                        List<TimeLine> tls = timelines.ToList();
                        if ((string)ClientState["filter"] != null)
                        {
                            tls = tls.Where(t => t.Progetto.Titolo.Contains((string)ClientState["filter"])).ToList();
                        }


                        var events = from e in tls
                                     select new EventViewModel
                                     {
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
                                                                "<b><u style='font-size:14px;'>" + e.Laboratorio.Descrizione + "</u></b>" : e.Progetto.Titolo,
                                                                  System.Web.HttpContext.Current.Session["ViewType"] != null ?
                                                        System.Web.HttpContext.Current.Session["ViewType"].ToString() == "1" ?
                                                    e.Risorsa != null ? "<br/>Resource:  " + e.Risorsa.Cognome + " " + e.Risorsa.Nome : "" :
                                                    System.Web.HttpContext.Current.Session["ViewType"].ToString() == "2" ? "<br/>Project:  " + e.Progetto.Titolo + " " :
                                                                    e.Risorsa != null ? "<br/>Resource:  " + e.Risorsa.Cognome + " " + e.Risorsa.Nome : "" : e.Risorsa != null ? "<br/>Resource:  " + e.Risorsa.Cognome + " " + e.Risorsa.Nome : "",
                                                    e.Laboratorio.Descrizione.ToUpper().Contains("MIX") ?
                                                            e.idQualityChecker != null ? "<b>Q.C:  " + e.QualityChecker.Cognome + " " + e.QualityChecker.Nome + "</b>" + (e.Note != null ? " <br/><u>-- Special Instruction --</u> " : "") : e.Note != null ? "-- Special Instruction -- " : ""
                                                     : e.Note != null ? "-- Special Instruction -- " : ""
                                                   ),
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
                        BusinessBeginsHour = 8;
                        BusinessEndsHour = 23;
                        DataTagFields = "id, Testo, Resource";
                        break;
                }





            }

            protected override void OnCommand(CommandArgs e)
            {
                User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();
                switch (e.Command)
                {
                    case "reload":
                        OnFinish();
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
                        //if (SelectedEvents.Count > 0)
                        //{
                        //    EventInfo ei = SelectedEvents[0];
                        //    SelectedEvents.RemoveAt(0);
                        //    UpdateWithMessage("Event removed from selection: " + ei.Text, CallBackUpdateType.Full);
                        //}

                        break;
                    case "move":
                        UpdateWithMessage("Event moved, wait.....", CallBackUpdateType.Full);

                        break;
                    case "delete":
                        //string id = (string)e.Data["id"];
                        //int delid = Convert.ToInt32((string)e.Data["id"]);
                        //TimeLine tln = uow.TimeLines.Where(tl => tl.idTimeLine == delid).SingleOrDefault();
                        //tln.Deleted = true;
                        ////uow.TimeLines.Remove(tln);
                        //uow.TimeLines.AddOrUpdate(tln);
                        //uow.Commit();
                        //UpdateWithMessage("Loading, wait.....", CallBackUpdateType.Full);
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
                                         Testo = string.Format("<span style=\"color:#FFF\">{0}<br/>{1} - {2}<br/>Direttore: {3}<br/>{4}<br/>{5}</span>", evs.Progetto.Cliente.DescrizioneCliente, evs.StartDate.ToShortTimeString(), evs.EndDate.ToShortTimeString(), evs.Progetto.Director, evs.Progetto.Titolo, evs.Note != null ? "-- Special Instruction -- " : ""),
                                         DescrizioneCliente = evs.Progetto.Cliente.DescrizioneCliente,
                                         Direttore = evs.Progetto.Director,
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
                        //id = (string)e.Data["id"];
                        ////new EventManager(Controller).EventDelete(id);
                        //Update(CallBackUpdateType.EventsOnly);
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
        //
        // GET: /QC/Details/5

        public ActionResult Details(int id)
        {
            return View();
        }

        //
        // GET: /QC/Create

        public ActionResult Create()
        {
            return View();
        }

        //
        // POST: /QC/Create

        [HttpPost]
        public ActionResult Create(FormCollection collection)
        {
            try
            {
                // TODO: Add insert logic here

                return RedirectToAction("Index");
            }
            catch
            {
                return View();
            }
        }

        //
        // GET: /QC/Edit/5

        public ActionResult Edit(int id)
        {
            return View();
        }

        //
        // POST: /QC/Edit/5

        [HttpPost]
        public ActionResult Edit(int id, FormCollection collection)
        {
            try
            {
                // TODO: Add update logic here

                return RedirectToAction("Index");
            }
            catch
            {
                return View();
            }
        }

        //
        // GET: /QC/Delete/5

        public ActionResult Delete(int id)
        {
            return View();
        }

        //
        // POST: /QC/Delete/5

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
