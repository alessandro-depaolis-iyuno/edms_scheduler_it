using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Web;
using System.Web.Mvc;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;
using EDMS_Scheduler.Web;
using EDMS_Scheduler.Web.Models;

using Web.Infrastructure;
using EDMS_Scheduler.Web.GetResourcesFromEDMS;
using EDMS_Scheduler.Web.Infrastructure;
using System.Reflection;
using System.Data.SqlClient;
using Web.NAVRome;


namespace EDMS_Scheduler.Web.Controllers
{
    [Authorize]
    public class ResourceController : Controller
    {
        private IEDMSUnitOfWork uow;
        public ResourceController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }
        //
        // GET: /Resource/

        public ActionResult Index()
        {
            return View();
        }

        public ActionResult ResList()
        {
            List<ResourceViewModel> labs = new List<ResourceViewModel>();
            GridResourcesViewModel g = new GridResourcesViewModel();
            var resources = uow.Risorse;//.Where(p=>p.IsActive);
            var query = from p in resources.OrderBy(p => p.Cognome).ThenBy(p => p.Nome)
                        select
                            new ResourceViewModel
                            {
                                Id = p.idRisorsa,
                                Nominativo = p.Cognome + " " + p.Nome,
                                Active = p.Active
                            };
            IEnumerable<ResourceViewModel> lista = query.ToList();
            g.resList = lista;
            return View(g);
        }

        public ActionResult Create()
        {
            return View();
        }
        [HttpPost]
        public ActionResult Create(Risorsa r)
        {
            Message m = new Message()
            {
                color = "Green",
                message = "Resource CREATED successfully."
            };
            try
            {
                User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();

                if (ModelState.IsValid)
                {
                    var oldresource =
                        uow.Risorse.Where(
                            o =>
                                o.Cognome.ToUpper() == r.Cognome.ToUpper() && o.Nome.ToUpper() == r.Nome.ToUpper()).SingleOrDefault();


                    if (oldresource != null)
                    {
                        m.color = "Red";
                        m.message = "Resource UNSAVED, ALREADY EXIST!";
                        return Json(m);
                    }
                   List<Recordreader> resultrome = new List<Recordreader>();
                    GetResourcesFromeEDMSMILAN.MyClass[] resultmilan;
                    MailUtil mu = new MailUtil();
                    string[] TO = { "valentino.gulma@iyuno.com", "alessandro.depaolis@iyuno.com" };
                    using (var context = new BookingDbContext())
                    {
                        var connection = context.Database.Connection;
                        connection.Open();
                        using (var command = connection.CreateCommand()) {

                            command.CommandText = @"select r.id as idresource, r.cognome as lastname,r.nome as name from risorsa r where r.cognome =@cognome and r.nome=@nome";
                            command.Parameters.Add(new SqlParameter("@nome", r.Nome));
                            command.Parameters.Add(new SqlParameter("@cognome", r.Cognome));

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
                                resultrome.Add(rec);
                            }
                        }

                    }
                    if (resultrome.Count() == 0)
                    {
                        mu.SendMail("EDMS SCHEDULER Resource not found on EDMS",
                            string.Format("Resource {0} {1} not found on EDMS ROME", r.Cognome, r.Nome), TO, null,
                            null, null);
                    }
                    //if (office != null || 1==1)
                    //{
                    //    if ((office!=null  && office.Description.ToUpper() == "ROME") || 1 == 1) 
                    //    {
                    //        GetResourcesFromEDMS.GetResources gr = new GetResources();

                    //        resultrome = gr.GetResourceList(r.Nome + " " + r.Cognome);
                    //        if (resultrome.Count() == 0)
                    //        {
                    //            mu.SendMail("Resource not found on EDMS",
                    //                string.Format("Resource {0} {1} not found on EDMS ROME", r.Cognome, r.Nome), TO, null,
                    //                null, null);
                    //        }
                    //    }
                    //    else
                    //    {
                    //        Web.GetResourcesFromeEDMSMILAN.GetResources gr = new GetResourcesFromeEDMSMILAN.GetResources();

                    //        resultmilan = gr.GetResourceList(r.Nome + " " + r.Cognome);
                    //        if (resultmilan.Count() == 0)
                    //        {
                    //            mu.SendMail("Resource not found on EDMS",
                    //                string.Format("Resource {0} {1} not found on EDMS MILAN", r.Cognome, r.Nome), TO, null,
                    //                null, null);
                    //        }
                    //    }
                    //}
                    //else
                    //{
                    //    GetResourcesFromEDMS.GetResources gr = new GetResources();

                    //    resultrome = gr.GetResourceList(r.Nome + " " + r.Cognome);

                    //    GetResourcesFromeEDMSMILAN.GetResources grm = new GetResourcesFromeEDMSMILAN.GetResources();

                    //    resultmilan = grm.GetResourceList(r.Nome + " " + r.Cognome);
                    //    if (resultrome.Count() == 0 && resultmilan.Count() == 0  )
                    //    {
                    //        if (resultrome.Count() == 0)
                    //        {
                    //            mu.SendMail("Resource not found on EDMS",
                    //                string.Format("Resource {0} {1} not found on EDMS ROME", r.Cognome, r.Nome), TO, null,
                    //                null, null);
                    //        }
                    //        else
                    //        {
                    //            mu.SendMail("Resource not found on EDMS",
                    //            string.Format("Resource {0} {1} not found on EDMS ROME", r.Cognome, r.Nome), TO, null,
                    //            null, null);
                    //        }

                    //    }

                    //}

                    Risorsa resource = new Risorsa()
                    {
                        Nome = r.Nome.ToUpper(),
                        Cognome = r.Cognome.ToUpper(),
                        Active = true

                    };
                    uow.Risorse.Add(resource);

                    uow.Commit();

                }

            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error in Create Resource {ex.Message}");
                m.color = "Red";
                m.message = "Resource UNSAVED, error while saving!";
            }
            return Json(m);
        }

        public ActionResult Edit(int idRisorsa)
        {
            Risorsa res = uow.Risorse.Where(p => p.idRisorsa == idRisorsa).SingleOrDefault();
            return PartialView(res);
        }

        //
        // POST: /Customer/Edit/5

        [HttpPost]
        public ActionResult Edit(Risorsa resource)
        {
            Message m = new Message()
            {
                color = "Green",
                message = "Resource MODIFIED successfully."
            };
            Risorsa r = uow.Risorse.Where(pr => pr.idRisorsa == resource.idRisorsa).SingleOrDefault();
            if (ModelState.IsValid)
            {
                try
                {

                    r.Nome = resource.Nome;
                    r.Cognome = resource.Cognome;
                    r.Active = resource.Active;
                    uow.Commit();
                }
                catch (Exception ex)
                {
                    m.color = "Red";
                    m.message = "Resource UNSAVED, error while saving!";
                }
            }

            return Json(m);
        }

        public ActionResult Holidays(int idrisorsa)
        {
            ViewBag.IdRisorsa = idrisorsa;
            return View();
        }

        public ActionResult testmail()
        {
            MailUtil mu = new MailUtil();
            string[] TO = { "angela.pasanisi@iyuno.com", "alessandro.depaolis@iyuno.com" };

            mu.SendMail("Pranzo", "Socc come era buono il pane", TO, null, null, "luciano.ligabue@ligabue.com");
            return View();
        }

        [HttpPost]
        public ActionResult Delete(int idRisorsa)
        {
            string msg;
            try
            {

                Risorsa r = uow.Risorse.Where(pr => pr.idRisorsa == idRisorsa).SingleOrDefault();
                r.Active = false;
                // uow.Progetti.Remove(uow.Progetti.Where(p => p.idLaboratorio == idLaboratorio).SingleOrDefault());
                uow.Commit();
                msg = "Resource and his events successfully deleted";
            }
            catch (Exception ex)
            {
                msg = "An error occurring while deleting Resource.";
            }
            return Json(msg);
        }
        [HttpPost]
        public ActionResult UnDelete(int idRisorsa)
        {
            string msg;
            try
            {

                Risorsa r = uow.Risorse.Where(pr => pr.idRisorsa == idRisorsa).SingleOrDefault();
                r.Active = true;
                // uow.Progetti.Remove(uow.Progetti.Where(p => p.idLaboratorio == idLaboratorio).SingleOrDefault());
                uow.Commit();
                msg = "Resource and his events successfully UNDELETED";
            }
            catch (Exception ex)
            {
                msg = "An error occurring while undeleting Resource.";
            }
            return Json(msg);
        }

        [HttpPost]
        public JsonResult HolidaysManagement(int idRisorsa, DateTime datastart, DateTime dataend)
        {
            return null;
        }

        public JsonResult GetEventsSoundEngineer(int idrisorsa, string data)
        {
            DateTime date = DateTime.ParseExact(data, "dd/MM/yyyy", null);
            //  DateTime date = Convert.ToDateTime(data);//DateTime.Now);
            var firstDayOfMonth = new DateTime(date.Year, date.Month, 1);
            var lastDayOfMonth = firstDayOfMonth.AddMonths(1).AddDays(-1);
            Risorsa risorsa = uow.Risorse.Where(x => x.idRisorsa == idrisorsa).SingleOrDefault();
            var eventListq = from e in uow.TimeLines
                             where e.idRisorsa == risorsa.idRisorsa && (e.StartDate >= firstDayOfMonth && e.EndDate <= lastDayOfMonth)

                             select new
                             {
                                 id = e.idTimeLine,
                                 title = e.Progetto.Titolo,
                                 start = e.StartDate,
                                 end = e.EndDate,
                                 allDay = false,
                                 //    backgroundColor = "#Blue"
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
                               allDay = false,
                               //    backgroundColor= "#Red"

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
        public bool soundEngineerBusy(int idrisorsa, DateTime? datastart, DateTime? dataend)
        {

            //DateTime date = Convert.ToDateTime(data);//DateTime.Now);
            //var firstDayOfMonth = new DateTime(date.Year, date.Month, 1);
            //var lastDayOfMonth = firstDayOfMonth.AddMonths(1).AddDays(-1);
            var timeline =
                uow.TimeLines.Any(x => x.Risorsa.idRisorsa == idrisorsa && (x.StartDate >= datastart.Value && x.EndDate <= dataend.Value));

            var holidays = uow.Holidays.Any(x => x.Risorsa.idRisorsa == idrisorsa && (x.StartDate >= datastart && x.EndDate >= dataend));

            if (timeline)
            {
                return true;
            }
            if (holidays)
            {
                return true;
            }
            return false;
        }


        [HttpPost]
        public JsonResult SaveHolidays(int idrisorsa, string datastart, string dataend)
        {
            CultureInfo ci = new System.Globalization.CultureInfo("it-IT");
            ci.DateTimeFormat.LongTimePattern = "HH:mm:ss";
            Thread.CurrentThread.CurrentCulture = ci;
            Message m = new Message()
            {
                color = "Green",
                message = "Holiday CREATE successfully."
            };
            try
            {
                //if (!datastart || !dataend)
                //{
                //    m.color = "Red";
                //    m.message = " Some fields are missing. Holiday NOT UPDATED ";
                //    return Json(m);

                //}
                if (Convert.ToDateTime(datastart) > Convert.ToDateTime(dataend))
                {

                    m.color = "Red";
                    m.message = "Start Date cannot be greater than end date. Holiday NOT CREATED";
                    return Json(m);
                    throw new Exception("Date");
                }
                //t.StartDate = new DateTime(evento.datastart.Value.Year, evento.datastart.Value.Day, evento.datastart.Value.Month, evento.datastart.Value.Hour, evento.datastart.Value.Minute, 0); //evento.datastart.Value;
                //t.EndDate = new DateTime(evento.dataend.Value.Year, evento.dataend.Value.Day, evento.dataend.Value.Month, evento.dataend.Value.Hour, evento.dataend.Value.Minute, 0); // evento.dataend.Value;
                Holiday h = new Holiday();
                h.idSoundEngineer = idrisorsa;
                h.StartDate = Convert.ToDateTime(datastart);
                h.EndDate = Convert.ToDateTime(dataend);

                uow.Holidays.Add(h);
                uow.Commit();
            }
            catch (Exception ex)
            {
                if (ex.Message != "Date")
                {
                    Logger.Instance.Error($"{System.Web.HttpContext.Current.Request.Url} {ex.Message}");
                    m.color = "Red";
                    m.message = "Error updating event. Holiday NOT CREATED";
                }

            }
            return Json(m);






        }

        [HttpPost]
        public ActionResult DeleteHoliday(int idHoliday)
        {
            string msg;
            try
            {
                if (!uow.Holidays.Any(x => x.idHoliday == idHoliday))
                {
                    msg = "Holiday with id: " + idHoliday + "NOT EXIST!";
                    return Json(msg);

                }
                Holiday h = uow.Holidays.Where(x => x.idHoliday == idHoliday).SingleOrDefault();

                uow.Holidays.Remove(h);
                // uow.Progetti.Remove(uow.Progetti.Where(p => p.idLaboratorio == idLaboratorio).SingleOrDefault());
                uow.Commit();
                msg = "Holiday successfully deleted";
            }
            catch (Exception ex)
            {
                msg = "An error occurring while deleting Resource.";
            }
            return Json(msg);
        }
    }
}
