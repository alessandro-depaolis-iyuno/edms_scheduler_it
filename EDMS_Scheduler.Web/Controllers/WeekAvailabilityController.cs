using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Mvc;
using DayPilot.Web.Mvc;
using DayPilot.Web.Mvc.Enums;
using DayPilot.Web.Mvc.Events.Common;
using DayPilot.Web.Mvc.Events.Scheduler;
using DayPilot.Web.Mvc.Utils;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;

using System.Drawing;
using System.Web.UI.WebControls;
using System.IO;
using System.Drawing.Imaging;
using System.Data;
using System.Reflection;
using System.Web.UI;
using DayPilot.Web.Mvc.Data;
using DayPilot.Web.Ui.Events.Scheduler;
using DayPilot.Web.Ui.Data;
using OfficeOpenXml;
using EDMS_Scheduler.Web.Models;

namespace EDMS_Scheduler.Web.Controllers
{
    public class WeekAvailabilityController : Controller
    {
        //
        // GET: /Availability/
        private IEDMSUnitOfWork uow;
        public WeekAvailabilityController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }
        public static DateTime s_date;
        public static DateTime e_date;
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

        public ActionResult NewPrint()
        {
            string[] dt = Request.QueryString[0].Split('/');
            ViewBag.dt = dt;
            DateTime newdate = new DateTime(Convert.ToInt32(dt[2]), Convert.ToInt32(dt[1]), Convert.ToInt32(dt[0]));
            //ViewBag.datastart =  Convert.ToDateTime(Request.QueryString[0]);
            ViewBag.datastart = newdate;
            return View();
        }

        [HttpGet]
        public ActionResult Print(DateTime datastart)
        {
            DayPilot.Web.Ui.DayPilotScheduler DayPilotScheduler1 = new DayPilot.Web.Ui.DayPilotScheduler();

            DateTime input = Convert.ToDateTime(datastart);
            int delta = DayOfWeek.Monday - input.DayOfWeek;
            int deltaadd = DayOfWeek.Saturday - input.DayOfWeek;
            DateTime monday = input.AddDays(delta);
            DateTime saturday = input.AddDays(deltaadd);

            monday = s_date != DateTime.MinValue ? s_date : monday;
            saturday = e_date != DateTime.MinValue ? e_date : saturday;
            DateTime StartDate = monday;


            DayPilotScheduler1.StartDate = DayPilotScheduler1.DynamicLoading ? DayPilotScheduler1.ViewPort.Start : StartDate;


            DayPilotScheduler1.ScrollX = 0;
            DayPilotScheduler1.ScrollY = 0;
            DayPilotScheduler1.Resources.Clear();
            List<Laboratorio> laboratori = uow.Laboratori.Where(l => l.isActive).OrderBy(l => l.Position).ToList();
            DayPilot.Web.Ui.ResourceCollection listares = new DayPilot.Web.Ui.ResourceCollection();
            foreach (Laboratorio l in laboratori)
            {
                DayPilotScheduler1.Resources.Add(l.Descrizione, l.idLaboratorio.ToString());
            }
            DayPilotScheduler1.Width = Unit.Percentage(100);

            DayPilotScheduler1.DurationBarColor = ColorTranslator.FromHtml("#ccc");

            // match the theme
            DayPilotScheduler1.Theme = "scheduler_white";
            DayPilotScheduler1.HourNameBackColor = ColorTranslator.FromHtml("#F0F0F0");
            DayPilotScheduler1.BackColor = Color.White;
            DayPilotScheduler1.NonBusinessBackColor = Color.Honeydew;
            DayPilotScheduler1.BorderColor = ColorTranslator.FromHtml("#F0F0F0");
            DayPilotScheduler1.HeaderFontColor = ColorTranslator.FromHtml("#666");
            DayPilotScheduler1.CellBorderColor = ColorTranslator.FromHtml("#F0F0F0");
            DayPilotScheduler1.EventFontColor = ColorTranslator.FromHtml("#666");
            DayPilotScheduler1.EventFontSize = "10pt";
            DayPilotScheduler1.EventBorderColor = ColorTranslator.FromHtml("#F0F0F0");
            DayPilotScheduler1.EventBackColor = ColorTranslator.FromHtml("#fafafa");
            DayPilotScheduler1.EventHeight = 80;
            DayPilotScheduler1.CellWidth = 250;
            DayPilotScheduler1.Layout = DayPilot.Web.Ui.Enums.LayoutEnum.DivBased;

            DayPilotScheduler1.CellDuration = 1440;
            DayPilotScheduler1.Days = 7;
            DateTime dataend = StartDate.AddDays(7);
            var timelines = uow.TimeLines.Where(t => t.StartDate >= StartDate && t.StartDate <= dataend).OrderBy(t => t.StartDate).ToList();


            var events = from e in timelines
                         select new EventViewModelMini
                         {
                             id = e.idTimeLine,
                             datastart_str = e.StartDate.ToShortDateString(),
                             dataend_str = e.EndDate.ToShortDateString(),
                             datastart = e.StartDate,
                             dataend = e.EndDate,
                             // Testo = string.Format("<span style=\"color:#FFF\">{0}<br/>{1} - {2}<br/>Direttore: {3}<br/>{4}<br/>{5}</span>", e.Progetto.Cliente.DescrizioneCliente, e.StartDate.ToShortTimeString(), e.EndDate.ToShortTimeString(), e.Progetto.Director, e.Progetto.Titolo, e.Note != null ? "-- Special Instruction -- " : ""),
                             Testo = e.Progetto.Titolo + " " + e.Progetto.Director, //string.Format("{0} /r/n {1} - {2} /r/n Direttore: {3} /r/n {4} /r/n {5}", e.Progetto.Cliente.DescrizioneCliente, e.StartDate.ToShortTimeString(), e.EndDate.ToShortTimeString(), e.Progetto.Director, e.Progetto.Titolo, e.Note != null ? "-- Special Instruction -- " : ""),
                             DescrizioneCliente = e.Progetto.Cliente.DescrizioneCliente,
                             Direttore = e.Progetto.Director,
                             Titolo = e.Progetto.Titolo,
                             Resource = e.idLaboratorio,
                             //   color = e.Stato.Colore
                         };


            DataTable dt = ObjectQueryToDataTable(events);


            DayPilotScheduler1.DataSource = events;
            DayPilotScheduler1.DataStartField = "datastart";
            DayPilotScheduler1.DataEndField = "dataend";
            DayPilotScheduler1.DataIdField = "id";
            DayPilotScheduler1.DataTextField = "Testo";
            DayPilotScheduler1.DataResourceField = "Resource";

            DayPilotScheduler1.DataServerTagFields = "Titolo,DescrizioneCliente,Direttore";
            DayPilotScheduler1.DataBind();
            MemoryStream img = DayPilotScheduler1.Export(ImageFormat.Png);
            return Json(new { base64imgage = Convert.ToBase64String(img.ToArray()) }
                , JsonRequestBehavior.AllowGet);


        }

        protected void DayPilotScheduler1_BeforeEventRender(object sender,  BeforeEventRenderEventArgs e)
        {
            e.Areas.Add(new DayPilot.Web.Ui.Data.Area().Width(17).Bottom(9).Right(2).Top(3).CssClass("event_action_delete").JavaScript("dps_areas.commandCallBack('delete', {id:e.value() });"));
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
                if (e.Level == 1)
                    e.InnerHtml = String.Format("<span style='font-weight: bold'>{0}</span>", e.Start.ToShortDateString());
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

                int id = Convert.ToInt32(e.Id);
                TimeLine timeline = uow.TimeLines.Where(t => t.idTimeLine == id).SingleOrDefault();

                e.BubbleHtml = string.Format("<span style=\"color:#FFF\">{0}<br/>{1} - {2}<br/>Direttore: {3}<br/>{4}<br/>{5}</span>", timeline.Progetto.Cliente.DescrizioneCliente, timeline.StartDate.ToShortTimeString(), timeline.EndDate.ToShortTimeString(), timeline.Progetto.Director, timeline.Progetto.Titolo, timeline.Note != null ? "<b>-- Special Instruction --</b> <br/> " + timeline.Note : "");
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

                if (HeaderColumns.Count == 0)
                {
                    CornerHtml = String.Format("<div style='padding:5px; font-weight: bold; font-size:22px; text-align:center'>{0}</div>", Calendar.GetYear(StartDate));
                }
                DateTime input = Convert.ToDateTime(DateTime.Now.ToShortDateString());
                int delta = DayOfWeek.Monday - input.DayOfWeek;
                int deltaadd = DayOfWeek.Saturday - input.DayOfWeek;
                DateTime monday = input.AddDays(delta);
                DateTime saturday = input.AddDays(deltaadd);

                monday = s_date != DateTime.MinValue ? s_date : monday;
                saturday = e_date != DateTime.MinValue ? e_date : saturday;
                StartDate = monday;
                DateTime start = DynamicLoading ? ViewPort.Start : StartDate;
                DateTime end = DynamicLoading ? ViewPort.End : EndDate;

                //Separators.Clear();
                //Separators.Add(DateTime.Now, Color.Red);
                //start, end, (string)ClientState["filter"]

                var timelines = uow.TimeLines.Where(t => t.StartDate >= monday && t.StartDate <= saturday).OrderBy(t => t.StartDate).ToList();
                //var timelines = uow.TimeLines.Where(t => t.StartDate >= monday).ToList();
                if ((string)ClientState["filter"] != null)
                {
                    timelines = timelines.Where(t => t.Progetto.Titolo.Contains((string)ClientState["filter"])).ToList();
                }

                var events = from e in timelines
                             select new EventViewModel
                             {
                                 id = e.idTimeLine,
                                 datastart_str = e.StartDate.ToShortDateString(),
                                 dataend_str = e.EndDate.ToShortDateString(),
                                 Testo = string.Format("<span style=\"color:#FFF\">{0}<br/>{1} - {2}<br/>Direttore: {3}<br/>{4}<br/>{5}</span>", e.Progetto.Cliente.DescrizioneCliente, e.StartDate.ToShortTimeString(), e.EndDate.ToShortTimeString(), e.Progetto.Director, e.Progetto.Titolo, e.Note != null ? "-- Special Instruction -- " : ""),
                                 DescrizioneCliente = e.Progetto.Cliente.DescrizioneCliente,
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
                            DayPilot.Web.Mvc.Events.Common.EventInfo ei = SelectedEvents[0];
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
                    case "navigate_next":
                        parsedate = Convert.ToDateTime(e.Data.ToString().Split('T')[0]).AddDays(7);
                        int delta = DayOfWeek.Monday - parsedate.DayOfWeek;
                        int deltaadd = DayOfWeek.Saturday - parsedate.DayOfWeek;
                        DateTime monday = parsedate.AddDays(delta);
                        DateTime saturday = parsedate.AddDays(deltaadd);
                        StartDate = monday;

                        s_date = monday;
                        e_date = saturday;
                        UpdateWithMessage("Loading,, wait.....", CallBackUpdateType.Full);
                        //Update(CallBackUpdateType.Full);
                        break;
                    case "navigate_prev":
                        parsedate = Convert.ToDateTime(e.Data.ToString().Split('T')[0]).AddDays(-7);
                        delta = DayOfWeek.Monday - parsedate.DayOfWeek;
                        deltaadd = DayOfWeek.Saturday - parsedate.DayOfWeek;
                        monday = parsedate.AddDays(delta);
                        saturday = parsedate.AddDays(deltaadd);
                        StartDate = monday;
                        s_date = monday;
                        e_date = saturday;
                        UpdateWithMessage("Loading,, wait.....", CallBackUpdateType.Full);
                        //Update(CallBackUpdateType.Full);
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

        public DataTable ObjectQueryToDataTable<T>(IEnumerable<T> objlist)
        {
            DataTable dtReturn = new DataTable();

            PropertyInfo[] objProps = null;

            if (objlist == null)
            {
                return dtReturn;
            }

            foreach (T objRec in objlist)
            {
                if (objProps == null)
                {
                    objProps = ((Type)objRec.GetType()).GetProperties();
                    foreach (PropertyInfo objpi in objProps)
                    {
                        Type colType = objpi.PropertyType;

                        if ((colType.IsGenericType) && (colType.GetGenericTypeDefinition() == typeof(Nullable<>)))
                        {
                            colType = colType.GetGenericTypeDefinition();
                        }

                        dtReturn.Columns.Add(new DataColumn(objpi.Name, colType));
                    }
                }

                DataRow dr = dtReturn.NewRow();

                foreach (PropertyInfo pi in objProps)
                {
                    dr[pi.Name] = pi.GetValue(objRec, null) == null ? DBNull.Value : pi.GetValue(objRec, null);
                }

                dtReturn.Rows.Add(dr);
            }
            return dtReturn;
        }

        public ActionResult WeekAvailabilityToXLS(DateTime DataStart,DateTime DataEnd)
        {
            var timelines = uow.TimeLines.Where(t => t.StartDate.Month == DataStart.Month + 1 && t.StartDate.Year == DataStart.Year && t.StartDate.Day >= DataStart.Day && t.EndDate.Month == DataEnd.Month + 1 && t.EndDate.Year == DataEnd.Year && t.EndDate.Day >= DataEnd.Day && t.idRisorsa != null).ToList().OrderBy(x=>x.Laboratorio.Position);
            var billinglist = from e in timelines
                              select new BillingModel
                              {
                                  Cognome = uow.Risorse.Where(r => r.idRisorsa == e.idRisorsa).Select(r => r.Cognome).FirstOrDefault(),
                                  Nome = uow.Risorse.Where(r => r.idRisorsa == e.idRisorsa).Select(r => r.Nome).FirstOrDefault(),
                                  Progetto = e.Progetto.Titolo,
                                  DataInizio = e.StartDate,
                                  DataFine = e.EndDate,
                                  Nturni = e.Continuous ? (e.EndDate - e.StartDate).Hours % 3 == 0 ? (e.EndDate - e.StartDate).Hours / 3 : ((e.EndDate - e.StartDate).Hours / 3) + 1 : (e.EndDate - e.StartDate).Hours / 3,
                                  Sala = e.Laboratorio.Descrizione
                              };
            using (ExcelPackage pck = new ExcelPackage())
            {
                
            }
            //We load the data
          

            GridView gv = new GridView();
            gv.DataSource = billinglist;
            gv.DataBind();
            Response.ClearContent();
            Response.Buffer = true;
            string filename = string.Format("Availability_{0}_{1}.xls", DataStart.ToString() + "_" + DataEnd.ToString());
            Response.AddHeader("content-disposition", "attachment; filename=" + filename);

            Response.ContentType = "application/ms-excel";
            Response.Charset = "";
            StringWriter sw = new StringWriter();
            HtmlTextWriter htw = new HtmlTextWriter(sw);
            gv.RenderControl(htw);
            Response.Output.Write(sw.ToString());
            
            Response.Flush();
            Response.End();

            return RedirectToAction("Index");
        }
    }
}
