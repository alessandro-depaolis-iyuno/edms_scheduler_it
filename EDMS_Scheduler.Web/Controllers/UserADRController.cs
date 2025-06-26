using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;
using DayPilot.Web.Mvc;
using DayPilot.Web.Mvc.Enums;
using DayPilot.Web.Mvc.Events.Scheduler;
using EDMS_Scheduler.Infrastructure.Migrations;
using EDMS_Scheduler.Web.Models;
using Web.Infrastructure;

using DayPilotScheduler = DayPilot.Web.Mvc.DayPilotScheduler;
using SelectListItem = System.Web.WebPages.Html.SelectListItem;

namespace EDMS_Scheduler.Web.Controllers
{
    public class UserADRController : Controller
    {
        private IEDMSUnitOfWork uow;
        //
        // GET: /UserADR/

        public UserADRController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }
        public ActionResult Index()
        {
             User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
              Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();
              List<Laboratorio> laboratori = office == null ? uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList() : uow.Laboratori.Where(l => l.isActive && l.IdOffice==office.IdOffice).OrderBy(l => l.Position).ToList();

            var adrs = laboratori.Select(l => new SelectListItem() {Text = l.Descrizione, Value =l.idLaboratorio.ToString()}).ToList();
            SelectList labs = new SelectList(adrs, "Value", "text");
            ViewBag.Labs = labs;

            //if(System.Web.HttpContext.Current.User.IsInRole("SuperUser") )
            //{
                
            //}
            //var prjuser = System.Web.HttpContext.Current.User.IsInRole("SuperUser") ? uow.Utenti
            //        .Include(u => u.Projects)
            //        .SingleOrDefault() :
            //    uow.Utenti.Where(u => u.UserName == System.Web.HttpContext.Current.User.Identity.Name)
            //        .Include(u => u.Projects)
            //        .SingleOrDefault();

            
            List<int> idprjs = System.Web.HttpContext.Current.User.IsInRole("SuperUser")
                ? uow.Progetti.Select(p => p.idProgetto).ToList()
                : uow.Progetti.Where(p => p.IdUserCreation == user.IdUtente).Select(p => p.idProgetto).ToList();
            List<Progetto> projects =
                uow.WorkOrderFromEDMS.Select(w => w.Progetto).Where(w => idprjs.Contains(w.idProgetto)).ToList();

            ResourceCollection listares = new ResourceCollection();
            foreach (var p in projects.GroupBy(p1 => p1.idProgetto).Select(g => g.Key))
            {
                Progetto prj = uow.Progetti.Where(pr => pr.idProgetto == p).SingleOrDefault();
                listares.Add(new Resource { Name = prj.Titolo, Id = p.ToString() });
            }
            foreach (Resource e in listares)
            {
                e.Name = string.Join(Environment.NewLine, e.Name.Split().Select((word, index) => new { word, index })
                            .GroupBy(x => x.index / 4)
                                .Select(grp => string.Join(" ", grp.Select(x => x.word))));
            }
            ViewBag.PrjList = listares;

            return View();
        }

        public ActionResult Backend()
        {
            return new Dps(uow).CallBack(this);
        }

        private class Dps : DayPilotScheduler
        {
            Random random = new Random();
            private IEDMSUnitOfWork uow;
            public Dps(IEDMSUnitOfWork uow)
            {
                this.uow = uow;
            }
            protected override void OnInit(InitArgs ea)
            {
                ScrollTo(DateTime.Today.ToUniversalTime());
                Update(CallBackUpdateType.Full);
                // UpdateWithMessage("Welcome!", CallBackUpdateType.Full);
            }

            protected override void OnBeforeResHeaderRender(BeforeResHeaderRenderArgs e)
            {
                if (!e.IsCorner)
                {
                    e.Html = string.Join("<br/>", e.Html.Split().Select((word, index) => new { word, index })
                                        .GroupBy(x => x.index / 4)
                                            .Select(grp => string.Join(" ", grp.Select(x => x.word))));
                }
            }

            //protected override void BeforeResHeaderRender(object sender, BeforeResHeaderRenderArgs e)
            //{
            //    if (!e.IsCorner)
            //    {
            //        e.InnerHTML = String.Format("<div style='line-height:1.2'>{0}<br />Second line</div>",
            //                         e.InnerHTML);
            //    }
            //}
            protected override void OnBeforeTimeHeaderRender(BeforeTimeHeaderRenderArgs e)
            {
                //style=\"font-weight: bold\
                //if (e.Level == 0)
                //{
                //    e.InnerHtml = String.Format("<span style='color: white;' \">{0} {1}</span>", e.Start.Day.ToString("dd MM yyyy"), e.Start.DayOfWeek.ToString().Substring(0, 2));

                //    //  e.InnerHtml = String.Format("<span style=\"font-weigh:bold\" \">{0} {1} {2}</span>", e.Start.DayOfWeek, e.Start.Day, CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(e.Start.Month));
                //}
                //if (e.Level > 0 && e.Start.Hour >= 8)
                //    e.InnerHtml = String.Format("<span \">{0}</span>", e.Start.ToString("HH:mm"));
                //else if (e.Start.Hour < 8 && e.Level > 0)
                //{
                //    e.InnerHtml = String.Format("<span \">{0}</span>", e.Start.ToString("HH:mm"));
                //    e.Visible = false;
                //}
            }
            protected override void OnBeforeEventRender(BeforeEventRenderArgs e)
            {
                e.BackgroundColor = e.DataItem["color"] == DBNull.Value ? "" : e.DataItem["color"].ToString();// (string)e.DataItem["color"];
                e.Html = e.Text;
                e.EventClickEnabled = Convert.ToInt32(e.DataItem["Stato"].ToString()) != (int)StatusEnum.CLOSED;
                e.EventMoveEnabled = false;
                e.EventResizeEnabled = false;
                e.EventRightClickEnabled = false;
            }
            protected override void OnEventBubble(EventBubbleArgs e)
            {
                int id = Convert.ToInt32(e.Id);
                WorkOrderFromEDMS timeline = uow.WorkOrderFromEDMS.Where(t => t.idWOFromEDMS == id).SingleOrDefault();

                //e.BubbleHtml = string.Format("<span style=\"color:#FFF\">{0}<br/>{1} - {2}<br/>Direttore: {3}<br/>{4}<br/>{5}</span>", timeline.Progetto.Cliente.DescrizioneCliente, timeline.StartDate.ToShortTimeString(), timeline.EndDate.ToShortTimeString(), timeline.Progetto.Director, timeline.Progetto.Titolo, 
                //    timeline.Note != null ? "<b>-- Special Instruction --</b> <br/> " + timeline.Note : "");
                e.BubbleHtml = string.Format("<span style=\"color:#FFF\">{0}<br/>{1} - {2}<br/>Direttore: {3}<br/>{4}<br/>Risorsa: {5}<br/>{6}</span>",
                                            timeline.Progetto.Cliente.DescrizioneCliente,
                                            timeline.StartDate.ToShortTimeString(),
                                            timeline.EndDate.ToShortTimeString(),
                                            timeline.Progetto.Director,
                                            timeline.Progetto.Titolo,
                                            timeline.Risorsa != null ? timeline.Risorsa.Cognome + " " + timeline.Risorsa.Nome : "",
                                             timeline.Note != null ? "<b>-- Special Instruction --</b> <br/> " + timeline.Note : "");
                //e.BubbleHtml = "Event details for id: " + e.Id;
            }
            protected override void OnFinish()
            {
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


                        //Separators.Clear();
                        //Separators.Add(DateTime.Now, Color.Red);
                        //start, end, (string)ClientState["filter"]
                        var timelines = uow.WorkOrderFromEDMS;//.ToList();
                        List<WorkOrderFromEDMS> tls = timelines.ToList();
                        if ((string)ClientState["filter"] != null)
                        {
                            tls = tls.Where(t => t.Progetto.Titolo.Contains((string)ClientState["filter"])).ToList();
                        }

                        var events = from e in tls.GroupBy(t => t.StartDate).Select(g => g.ToList().First())
                                     select new EventViewModel
                                     {
                                         id = e.idWOFromEDMS,
                                         datastart = e.StartDate,
                                         dataend = e.EndDate,
                                         Testo = string.Format("<span style=\"color:#FFF\">{0}<br/>{1} - {2}<br/>Direttore: {3}<br/>{4}{5}<br/>{6}</span>",
                                                    e.Progetto.Cliente.DescrizioneCliente,
                                                    e.StartDate.ToShortTimeString(),
                                                    e.EndDate.ToShortTimeString(),
                                                    e.Progetto.Director,
                                                    e.Progetto.Titolo,
                                                    e.Risorsa != null ? "<br/>Risorsa:  " + e.Risorsa.Cognome + " " + e.Risorsa.Nome : "",
                                                    e.Note != null ? "-- Special Instruction -- " : ""),
                                         DescrizioneCliente = e.Progetto.Cliente.DescrizioneCliente,
                                         Direttore = e.Progetto.Director,
                                         Titolo = e.Progetto.Titolo,
                                         Resource = e.idProgetto,
                                         color = e.Stato.Colore,
                                         Stato = e.idStato.Value

                                     };


                        Events = events;
                        DateTime startDateTime = events.Min(x => x.datastart).Value;
                        DateTime endDateTime = events.Max(x => x.dataend).Value;
                        Days = endDateTime.Subtract(startDateTime).Days + 1;
                        DataStartField = "datastart";
                        DataEndField = "dataend";
                        DataTextField = "Testo";
                        DataIdField = "id";
                        DataResourceField = "Resource";
                        BusinessBeginsHour = 8;
                        BusinessEndsHour = 23;
                        DataTagFields = "id, Testo, Resource";
                        TimeHeaderCollection theaders = new TimeHeaderCollection();
                        
                        TimeHeader th = new TimeHeader();
                        th.GroupBy = GroupBy.Month;
                        th.Format = "MMMM yyyy";
                        theaders.Add(th);
                        th = new TimeHeader();
                        th.GroupBy = GroupBy.Day;
                        
                        //theaders.Add(th);
                        //th = new TimeHeader();
                        //th.GroupBy = GroupBy.Hour;
                        
                        theaders.Add(th);

                        TimeHeaders = theaders;

                        break;
                }





            }

        }
    }
}
