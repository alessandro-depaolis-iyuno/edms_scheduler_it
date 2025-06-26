using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using EDMS_Scheduler.Infrastructure;
using DayPilot.Web.Mvc;
using DayPilot.Web.Mvc.Enums;
using DayPilot.Web.Mvc.Events.Scheduler;
using EDMS_Scheduler.Model;
using EDMS_Scheduler.Web.Models;
using DayPilot.Web.Mvc.Utils;
using DayPilot.Web.Mvc.Events.Common;
using DayPilot.Web.Ui.Enums;
using CallBackUpdateType = DayPilot.Web.Mvc.Enums.CallBackUpdateType;
using DayPilot.Web.Mvc.Data;

namespace EDMS_Scheduler.Web.Controllers
{
    public class ProjectHistoryController : Controller
    {
        public static DateTime s_date;
        public static DateTime e_date;
        public static int days;
        public static int Idprj = 0;
        private IEDMSUnitOfWork uow;
        private static ResourceCollection resultres;
        public ProjectHistoryController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }
        //
        // GET: /ProjectHistory/

        public ActionResult Index()
        {
            ViewBag.ViewGrid = false;
            ViewBag.PrjTitle = null;
            ViewBag.Idprj = null;
            return View();
        }

        //
        // GET: /ProjectHistory/Details/5

        public ActionResult HistoryIndex(int id,int idtimeline=0)
        {

            User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
            Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();
            resultres = new ResourceCollection();
            DateTime dtstart = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);
            DateTime dtend = dtstart.AddDays(1);
            Progetto prj = idtimeline>0?uow.TimeLines.Where(x=>x.idTimeLine==idtimeline).First().Progetto: uow.Progetti.Find(id);
            Idprj = prj.idProgetto;
            resultres.Add(new Resource { Name = prj.Titolo, Id = prj.idProgetto.ToString() });
            Session["Idproject"] = prj.idProgetto;

            ViewBag.Litarisorse = resultres;
            return PartialView(prj);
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
                User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();
                //if (resultres.Count == 0)
                //{
                //    Progetto prj = uow.Progetti.Find(Idprj);

                //    resultres.Add(new Resource {Name = prj.Titolo, Id = prj.idProgetto.ToString()});
                //}
                ScrollTo(DateTime.Today.ToUniversalTime());
                Update(CallBackUpdateType.Full);
                // UpdateWithMessage("Welcome!", CallBackUpdateType.Full);
            }
            protected virtual void OnInclueCell(BeforeResHeaderRenderArgs e)
            {
            }
            protected override void OnBeforeTimeHeaderRender(BeforeTimeHeaderRenderArgs e)
            {



                if (e.Level == 0)
                {
                    e.InnerHtml = e.Start.ToString("dd MMMM");
                }
                if (e.Level > 0 && e.Start.Hour >= 9)
                {
                    e.InnerHtml = String.Format("<span title=\"{0}\" \">{0} - {1}</span>", e.Start.Hour, e.Start.AddHours(3).Hour);
                    e.ToolTip = e.Start.ToString("HH:mm") + "-" + e.Start.AddHours(3).ToString("HH:mm");

                }



            }
            protected override void OnBeforeCellRender(BeforeCellRenderArgs e)
            {

            }
            protected override void OnBeforeEventRender(BeforeEventRenderArgs e)
            {
                e.Html = e.Text;
                e.DurationBarColor = "#000000";
                e.DurationBarVisible = true;

                e.BackgroundColor = e.DataItem["color"] == DBNull.Value ? "" : e.DataItem["color"].ToString();// (string)e.DataItem["color"];
                e.FontColor = "#000000";
                if (e.BackgroundColor == "#ffdd00" || e.BackgroundColor == "#7ec3ff" || e.BackgroundColor == "#eeeeee")
                {
                    e.FontColor = "#000000";
                }
            }


            protected override void OnEventMove(EventMoveArgs e)
            {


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

                e.BubbleHtml = string.Format("<span style=\"color:#FFF\">{0}<br/>{1} - {2}<br/><b><u>Sala: {3}</u></b><br/>Direttore: {4}<br/>{5}<br/>Risorsa: {6}<br/>{7}</span>",
                                            timeline.Progetto.Cliente.DescrizioneCliente,
                                            timeline.StartDate.ToShortTimeString(),
                                            timeline.EndDate.ToShortTimeString(),
                                            timeline.Laboratorio.Descrizione,
                                            timeline.Progetto.Director,
                                            timeline.Progetto.Titolo,
                                            timeline.Risorsa != null ? timeline.Risorsa.Cognome + " " + timeline.Risorsa.Nome : "",
                                             timeline.Note != null ? "<b>-- Special Instruction --</b> <br/> " + timeline.Note : "");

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
                        //int? idproject = System.Web.HttpContext.Current.Session["Idproject"] != null
                        //      ? Convert.ToInt32(System.Web.HttpContext.Current.Session["Idproject"])
                        //      : (int?)null;
                        DateTime start = DynamicLoading ? ViewPort.Start : StartDate;
                        DateTime end = start.AddDays(days);

                        var timelines =
                            uow.TimeLines.Include(x => x.Risorsa)
                                .Include(x => x.Progetto)
                                .Where(
                                    x => x.idProgetto == Idprj);
                        List<TimeLine> tls = timelines.ToList();
                        if ((string)ClientState["filter"] != null)
                        {
                            tls = tls.Where(t => t.Progetto.Titolo.Contains((string)ClientState["filter"])).ToList();
                        }

                        var events = tls.Select(e => new EventViewModel()
                        {
                            id = e.idTimeLine,
                                         datastart = e.StartDate,
                                         dataend = e.EndDate,
                                         Testo = string.Format("<span style=\"color:#FFF\">{0}<br/>{1} - {2}<br/>Direttore: {3}<br/>{4}<br/>{5}</span>",
                                                    e.Progetto.Cliente.DescrizioneCliente,


                                                    e.StartDate.ToShortTimeString(),
                                                    e.EndDate.ToShortTimeString(),
                                                    e.Progetto.Director,
                                                      e.Risorsa != null ? "<br/>Resource:  " + e.Risorsa.Cognome + " " + e.Risorsa.Nome : "",
                                                    e.Note != null ? "-- Special Instruction -- " : ""),
                                         DescrizioneCliente = e.Progetto.Cliente.DescrizioneCliente,
                                         Direttore = e.Progetto.Director,
                                         Titolo = e.Progetto.Titolo,
                                         Resource = e.Laboratorio.Service.IdService,
                                         color = e.Stato.Colore,
                                         Stato = e.idStato,
                                         idProgetto = e.idProgetto,
                                         idRisorsa = e.idRisorsa
                        }).ToList();
                            
                          
                        Events = events;

                        resultres = new ResourceCollection();
                        foreach (var service in tls.OrderBy(x=>x.Laboratorio.IdService).GroupBy(x => x.Laboratorio.IdService).ToList())
                        {
                            resultres.Add(new Resource()
                            {
                                Id = service.Key.ToString(),
                                Name = uow.Service.Find(service.Key).Description
                            });
                        }
                         
                        //string TimezoneId = System.Configuration.ConfigurationManager.AppSettings[System.Threading.Thread.CurrentThread.CurrentCulture.Name];

                        //for (int conta = 1; conta < days; conta++)
                        //{
                        //    DateTime appo = start.AddDays(conta);
                        //    DateTime newdate = new DateTime(appo.Year, appo.Month, appo.Day, 0, 0, 0);
                        //    Separators.Add(new Separator()
                        //    {
                        //        Color = System.Drawing.Color.Black,
                        //        Width = 2,
                        //        Location = TimeZoneInfo.ConvertTime(newdate, TimeZoneInfo.FindSystemTimeZoneById("Central Europe Standard Time"))
                        //    });

                        //}

                        foreach (Resource r in resultres)
                        {
                            Resources.Add(r);
                        }
                        StartDate = tls.Min(t => t.StartDate);
                        DataStartField = "datastart";
                        DataEndField = "dataend";
                        DataTextField = "Testo";
                        DataIdField = "id";
                        DataResourceField = "Resource";
                        BusinessBeginsHour = 9;//tls.Min(t => t.StartDate).Hour;
                        BusinessEndsHour = 21;//tls.Max(t => t.StartDate).Hour;
                        DataTagFields = "id, Testo, Resource";
                        DateTime a = tls.Max(t => t.EndDate);
                        DateTime b = tls.Min(t => t.StartDate);

                        Days = (a - b).Days;
                        CellDuration = Days < 5 ? 60 : Days < 8 ? 90 : 180;
                        break;
                }





            }

            protected override void OnCommand(CommandArgs e)
            {
                switch (e.Command)
                {
                    case "filter":
                        Update();
                        break;

                    case "refresh":
                        StartDate = new DateTime(((DateTime)e.Data).Year, ((DateTime)e.Data).Month, ((DateTime)e.Data).Day);
                        Update(CallBackUpdateType.Full);
                        break;
                    case "refreshall":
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
                    case "delete":
                        string id = (string)e.Data["id"];

                        UpdateWithMessage("Loading, wait.....", CallBackUpdateType.Full);
                        break;
                    case "navigate":


                        DateTime parsedate = new DateTime();



                        StartDate = new DateTime(((DateTime)e.Data).Year, ((DateTime)e.Data).Month, ((DateTime)e.Data).Day);


                        UpdateWithMessage("Loading, wait.....", CallBackUpdateType.Full);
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

                        //DataStartField = "datastart";
                        //DataEndField = "dataend";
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

    }

    public class HistoryPVModel
    {
        public string PrjTitle { get; set; }
        public int Idprj { get; set; }

    }
}
