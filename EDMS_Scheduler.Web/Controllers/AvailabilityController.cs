using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using DayPilot.Web.Mvc;
using DayPilot.Web.Mvc.Enums;
using DayPilot.Web.Mvc.Events.Common;
using DayPilot.Web.Mvc.Events.Scheduler;
using DayPilot.Web.Mvc.Utils;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;
using EDMS_Scheduler.Web.Models;


namespace EDMS_Scheduler.Web.Controllers
{
    public class AvailabilityController : Controller
    {
        //
        // GET: /Availability/
        private IEDMSUnitOfWork uow;
        public AvailabilityController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }
        public ActionResult Index()
        {
            List<Laboratorio> laboratori = uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList();
            ResourceCollection listares = new ResourceCollection();
            foreach (Laboratorio l in laboratori)
            {
                listares.Add(new Resource { Name = l.Descrizione, Id = l.idLaboratorio.ToString() });
            }
            ViewBag.Litarisorse = listares;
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
                ScrollTo(DateTime.Today.ToUniversalTime());
                Update(CallBackUpdateType.Full);
                // UpdateWithMessage("Welcome!", CallBackUpdateType.Full);
            }
            
            protected override void OnBeforeTimeHeaderRender(BeforeTimeHeaderRenderArgs e)
            {
                //style=\"font-weight: bold\
                //if (e.Level > 0 && e.Start.Hour >= 8)
                //   e.InnerHtml = String.Format("<span \">{0}</span>", e.Start.ToShortDateString());
                //else if (e.Start.Hour < 8)
                  // e.Visible = false;
            }
            protected override void OnBeforeCellRender(BeforeCellRenderArgs e)
            {

            }
            protected override void OnBeforeEventRender(BeforeEventRenderArgs e)
            {
                e.BackgroundColor = e.DataItem["color"] == DBNull.Value ? "" : e.DataItem["color"].ToString();// (string)e.DataItem["color"];
                e.Html = e.Text;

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
                e.BubbleHtml = "Event details for id: " + e.Id;
            }

            protected override void OnTimeRangeSelected(TimeRangeSelectedArgs e)
            {
                TimeLine tl = new TimeLine();

                User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                tl.IdUser = user.IdUtente;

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

                if (HeaderColumns.Count == 0)
                {
                    CornerHtml = String.Format("<div style='padding:5px; font-weight: bold; font-size:22px; text-align:center'>{0}</div>", Calendar.GetYear(StartDate));
                }
                StartDate = DateTime.Now;
                 
                DateTime start = DynamicLoading ? ViewPort.Start : StartDate;
                DateTime end = DynamicLoading ? ViewPort.End : EndDate;

                //Separators.Clear();
                //Separators.Add(DateTime.Now, Color.Red);
                //start, end, (string)ClientState["filter"]
                var timelines = uow.TimeLines.OrderBy(t=>t.StartDate).ToList();
                if ((string)ClientState["filter"] != null)
                {
                    timelines = timelines.Where(t => t.Progetto.Titolo.Contains((string)ClientState["filter"])).ToList();
                }

                var events = from e in timelines
                             select new EventViewModel
                             {
                                 id = e.idTimeLine,
                                 //datastart = e.StartDate,
                                 //dataend = e.EndDate,
                                 datastart_str = e.StartDate.ToShortDateString(),
                                 dataend_str = e.EndDate.ToShortDateString(),
                                 Testo = string.Format("{1} - {2}\r\nDirector: {3}\r\n{4}", e.Progetto.Cliente.DescrizioneCliente, e.StartDate.ToShortTimeString(), e.EndDate.ToShortTimeString(), e.Progetto.Director, e.Progetto.Titolo),
                                 //DescrizioneCliente = e.Progetto.Cliente.DescrizioneCliente,
                                 Direttore = e.Progetto.Director,
                                 Titolo = e.Progetto.Titolo,
                                 Resource = e.idLaboratorio,
                                 color = e.Stato.Colore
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
                
            }

            protected override void OnCommand(CommandArgs e)
            {
                switch (e.Command)
                {
                    case "filter":
                        Update();
                        break;
                    case "refresh":
                        UpdateWithMessage("Refreshed");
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
                            UpdateWithMessage("Event removed from selection: " + ei.Text);
                        }

                        break;
                    case "delete":
                        string id = (string)e.Data["id"];
                        //new EventManager(Controller).EventDelete(id);
                        Update(CallBackUpdateType.EventsOnly);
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
                        Update(CallBackUpdateType.Full);
                        break;
                    
                    case "edit":
                        id = (string)e.Data["id"];
                        //new EventManager(Controller).EventDelete(id);
                        Update(CallBackUpdateType.EventsOnly);
                        break;
                    case "print":
                        
                        
                        break;
                }
            }

            protected override void OnEventMenuClick(EventMenuClickArgs e)
            {
                int id = Convert.ToInt32(e.Id);
                switch (e.Command)
                {
                    case "Delete":
                        TimeLine t = uow.TimeLines.Where(tl => tl.idTimeLine == id).SingleOrDefault();
                        uow.TimeLines.Remove(t);
                        uow.Commit();

                        UpdateWithMessage("Item deleted successfully");
                        break;

                }
            }

            
            

        }
    }
}
