using DotNetOpenAuth.Messaging;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;
using EDMS_Scheduler.Web.BC_PROD;

using EDMS_Scheduler.Web.GetResourcesFromEDMS;
using EDMS_Scheduler.Web.Infrastructure;
using EDMS_Scheduler.Web.Models;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Core;
using System.Data.Entity.Migrations;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.Script.Serialization;
using System.Web.Services.Protocols;
//using Message = Web.Models.Message;
using Web.Infrastructure;
using Web.UpdateProjectEDMS;
using UpdateProjectSoap = EDMS_Scheduler.Web.UpdateProjectMilan.UpdateProjectSoap;

namespace EDMS_Scheduler.Web.Controllers
{
    public class ProjectController : Controller
    {
        //
        // GET: /Project/
        private IEDMSUnitOfWork uow;
        public ProjectController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }
        public ActionResult Index()
        {


            return View();
        }
        public ActionResult Create()
        {

            var labs = from lab in uow.Laboratori
                       where lab.isActive
                       orderby lab.Position ascending
                       select new { Idlab = lab.idLaboratorio, Descrizione = lab.Descrizione };
            SelectList listalabs = new SelectList(labs, "Idlab", "Descrizione");
            var activities = uow.Activities.ToList();

            SelectList quotes = new SelectList(activities, "idActivity", "Description");

            ViewBag.Laboratori = listalabs;
            ViewBag.Quotes = quotes;

            //var stati = from stato in uow.Stati
            //            select new { IdStato = stato.idStato, Descrizione = stato.Descrizione };
            //SelectList Stati = new SelectList(stati, "IdStato", "Descrizione");
            //ViewBag.Stati = Stati;

            var shifts = uow.Turni.ToList();
            SelectList shiftslist = new SelectList(shifts, "idTurno", "Descrizione");
            ViewBag.Shifts = shiftslist;
            var clients = from cli in uow.Clienti.OrderBy(x => x.DescrizioneCliente)
                          select new { idClient = cli.idClient, Descrizione = cli.DescrizioneCliente };

            SelectList Committenti = new SelectList(clients, "idClient", "Descrizione");
            ViewBag.Committente = Committenti;
            var soundengineers = uow.Risorse.OrderBy(y => y.Cognome).ThenBy(x => x.Nome).Select(x => new { id = x.idRisorsa, Nominativo = x.Cognome + " " + x.Nome }).ToList();

            var soundengineers1 =
                soundengineers.GroupBy(x => x.Nominativo).Select(x => new { Nominativo = x.Key, id = x.ToList().Select(y => y.id).FirstOrDefault() }).ToList();
            //GetSoundEngineers()
            //    .AsEnumerable()
            //    .Select(x => new { id = x.Field<int>("id"), Nominativo = x.Field<string>("Nominativo") });
            SelectList Fonici = new SelectList(soundengineers1, "id", "Nominativo");
            ViewBag.Fonici = Fonici;
            return View();
        }


        [HttpPost]
        public ActionResult Create(Progetto p)
        {
            List<Message> messages = new List<Message>();
            bool save = true;

            if (ModelState.IsValid)
            {
                p.PaymentLineCode = string.IsNullOrEmpty(p.PaymentLineCode) ? null : p.PaymentLineCode.ToUpper();
                //if (p.PaymentLineCode.Length < 2 || !p.PaymentLineCode.ToUpper().Contains("B"))
                //{
                //    Message m = new Message()
                //    {
                //        color = "Red",
                //        message = "Project UNSAVED, Payment Line Code NOT VALID"
                //    };
                //    messages.Add(m);
                //    return Json(messages);
                //}
                if (uow.Progetti.Any(x => x.Titolo == p.Titolo))
                {
                    Message m = new Message()
                    {
                        color = "Red",
                        message = "Project UNSAVED, Title already exist"
                    };
                    messages.Add(m);
                    return Json(messages);
                }
                var labs = from lab in uow.Laboratori
                           select new { Idlab = lab.idLaboratorio, Descrizione = lab.Descrizione };


                var clients = from cli in uow.Clienti
                              select new { idClient = cli.idClient, Descrizione = cli.DescrizioneCliente };
                SelectList Committenti = new SelectList(clients, "idClient", "Descrizione", p.idClient);
                ViewBag.Committente = Committenti;

                var test = p.ProjectActivities.Any(x => x.NumberOfActivities == 0);
                var test1 = p.ProjectActivities.Any(x => x.UnitCost == 0);
                if (test)
                {
                    Message m = new Message()
                    {
                        color = "Red",
                        message = "Project UNSAVED, error while saving! (Some activities doesn't have value)"
                    };
                    messages.Add(m);
                }
                foreach (TimeLine t in p.TimeLines)
                {
                    bool isbusylab = uow.TimeLines.Any(x => x.StartDate >= t.StartDate && x.EndDate <= t.EndDate && x.idLaboratorio == t.idLaboratorio);
                    if (isbusylab)
                    {
                        save = false;
                        Laboratorio l = uow.Laboratori.Where(x => x.idLaboratorio == t.idLaboratorio).SingleOrDefault();
                        Message m = new Message()
                        {
                            color = "Red",
                            message = string.Format("Laboratory {0}   is busy in date {1} from {2} to {3}", l.Descrizione, t.StartDate.ToShortDateString(), t.StartDate.ToShortTimeString(), t.EndDate.ToShortTimeString())
                        };
                        messages.Add(m);
                    }

                    bool isbusy =
                        uow.TimeLines.Any(
                            x => x.StartDate >= t.StartDate && x.EndDate <= t.EndDate && x.idRisorsa == t.idRisorsa);
                    if (isbusy)
                    {
                        save = false;
                        Risorsa r = uow.Risorse.Where(x => x.idRisorsa == t.idRisorsa).SingleOrDefault();
                        Message m = new Message()
                        {
                            color = "Red",
                            message = string.Format("Sond Engineer {0} {1} is busy in date {2} from {3} to {4}", r.Cognome, r.Nome, t.StartDate.ToShortDateString(), t.StartDate.ToShortTimeString(), t.EndDate.ToShortTimeString())
                        };
                        messages.Add(m);
                    }


                }

                //Progetto prj = new Progetto();
                //if (!p.Titolo.ToUpper().Contains("FERIE") && !p.Titolo.ToUpper().Contains("ASSENZA") &&
                //    (p.WO_Number.Contains("SDIRO") && p.WO_Number.Contains("SDIIT")))
                //{
                //    prj = uow.Progetti.Where(pr => pr.WO_Number == p.WO_Number)
                //        .OrderByDescending(pr => pr.idProgetto)
                //        .FirstOrDefault();
                //}


                //string progressive = prj == null ? "001" : string.IsNullOrEmpty(prj.PaymentLineProgressive) ? "001" : (Convert.ToInt32(prj.PaymentLineProgressive)+1).ToString();
                User user =
                    uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name)
                        .SingleOrDefault();
                if (user == null)
                {
                    Message m = new Message()
                    {
                        color = "Red",
                        message = "Project UNSAVED, error on User Identity!"
                    };
                    messages.Add(m);
                    return Json(messages);
                }
                //Office office = user.IdOffice > 0
                //    ? uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault()
                //    : uow.Offices.Where(o => o.IdOffice == 1).SingleOrDefault();
                //if (user.IdOffice != null)
                //{

                //}
                Progetto progetto = new Progetto()
                {

                    idClient = p.idClient,
                    // idLaboratorio = p.idLaboratorio,
                    //Status = p.Status,
                    Titolo = p.Titolo,
                    WO_Number = p.WO_Number.IndexOf('/') <= 0 && p.WO_Number.Length > 8 ? p.WO_Number.IndexOf("-IT") <= 0 ? p.WO_Number + "-IT" : p.WO_Number : p.WO_Number,
                    Director = p.Director,
                    IsActive = true,
                    ProjectActivities = p.ProjectActivities,
                    TimeLines = p.TimeLines,
                    PaymentLineCode = p.PaymentLineCode,
                    PaymentLineProgressive = "001",// progressive
                    CreationDate = DateTime.Now,
                    IdUserCreation = user.IdUtente,
                    IdOffice = user.IdOffice == 0 ? 1 : user.IdOffice,
                    DisplayName = p.DisplayName

                };

                // Associate selected payment lines to the project
                if (p.Paymentlines != null && p.Paymentlines.Any())
                {
                    foreach (var pl in p.Paymentlines)
                    {
                        pl.CreationDate = DateTime.Now;
                        progetto.Paymentlines.Add(pl);
                    }
                }

                if (save) { uow.Progetti.Add(progetto); }
                try
                {
                    if (save) { uow.Commit(); }

                }
                catch (Exception ex)
                {

                    Message m = new Message()
                    {
                        color = "Red",
                        message = "Project UNSAVED, error while saving!"
                    };
                    messages.Add(m);
                }
                finally
                {
                    if (save)
                    {
                        Message m = new Message()
                        {
                            color = "Green",
                            message = "Project CREATED successfully."
                        };
                        messages.Add(m);

                    }

                }

            }
            else
            {
                Message m = new Message()
                {
                    color = "Red",
                    message = "Project UNSAVED, error while saving!"
                };
                messages.Add(m);
            }
            return Json(messages);
        }

        [HttpPost]
        public ActionResult CreateWithoutPlines(Progetto p)
        {
            List<Message> messages = new List<Message>();
            bool save = true;

            if (ModelState.IsValid)
            {
                p.PaymentLineCode = string.IsNullOrEmpty(p.PaymentLineCode) ? null : p.PaymentLineCode.ToUpper();
                //if (p.PaymentLineCode.Length < 2 || !p.PaymentLineCode.ToUpper().Contains("B"))
                //{
                //    Message m = new Message()
                //    {
                //        color = "Red",
                //        message = "Project UNSAVED, Payment Line Code NOT VALID"
                //    };
                //    messages.Add(m);
                //    return Json(messages);
                //}
                if (uow.Progetti.Any(x => x.Titolo == p.Titolo))
                {
                    Message m = new Message()
                    {
                        color = "Red",
                        message = "Project UNSAVED, Title already exist"
                    };
                    messages.Add(m);
                    return Json(messages);
                }
                var labs = from lab in uow.Laboratori
                           select new { Idlab = lab.idLaboratorio, Descrizione = lab.Descrizione };


                var clients = from cli in uow.Clienti
                              select new { idClient = cli.idClient, Descrizione = cli.DescrizioneCliente };
                SelectList Committenti = new SelectList(clients, "idClient", "Descrizione", p.idClient);
                ViewBag.Committente = Committenti;

                var test = p.ProjectActivities.Any(x => x.NumberOfActivities == 0);
                var test1 = p.ProjectActivities.Any(x => x.UnitCost == 0);
                if (test)
                {
                    Message m = new Message()
                    {
                        color = "Red",
                        message = "Project UNSAVED, error while saving! (Some activities doesn't have value)"
                    };
                    messages.Add(m);
                }
                foreach (TimeLine t in p.TimeLines)
                {
                    bool isbusylab = uow.TimeLines.Any(x => x.StartDate >= t.StartDate && x.EndDate <= t.EndDate && x.idLaboratorio == t.idLaboratorio);
                    if (isbusylab)
                    {
                        save = false;
                        Laboratorio l = uow.Laboratori.Where(x => x.idLaboratorio == t.idLaboratorio).SingleOrDefault();
                        Message m = new Message()
                        {
                            color = "Red",
                            message = string.Format("Laboratory {0}   is busy in date {1} from {2} to {3}", l.Descrizione, t.StartDate.ToShortDateString(), t.StartDate.ToShortTimeString(), t.EndDate.ToShortTimeString())
                        };
                        messages.Add(m);
                    }

                    bool isbusy =
                        uow.TimeLines.Any(
                            x => x.StartDate >= t.StartDate && x.EndDate <= t.EndDate && x.idRisorsa == t.idRisorsa);
                    if (isbusy)
                    {
                        save = false;
                        Risorsa r = uow.Risorse.Where(x => x.idRisorsa == t.idRisorsa).SingleOrDefault();
                        Message m = new Message()
                        {
                            color = "Red",
                            message = string.Format("Sond Engineer {0} {1} is busy in date {2} from {3} to {4}", r.Cognome, r.Nome, t.StartDate.ToShortDateString(), t.StartDate.ToShortTimeString(), t.EndDate.ToShortTimeString())
                        };
                        messages.Add(m);
                    }


                }

                //Progetto prj = new Progetto();
                //if (!p.Titolo.ToUpper().Contains("FERIE") && !p.Titolo.ToUpper().Contains("ASSENZA") &&
                //    (p.WO_Number.Contains("SDIRO") && p.WO_Number.Contains("SDIIT")))
                //{
                //    prj = uow.Progetti.Where(pr => pr.WO_Number == p.WO_Number)
                //        .OrderByDescending(pr => pr.idProgetto)
                //        .FirstOrDefault();
                //}


                //string progressive = prj == null ? "001" : string.IsNullOrEmpty(prj.PaymentLineProgressive) ? "001" : (Convert.ToInt32(prj.PaymentLineProgressive)+1).ToString();
                User user =
                    uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name)
                        .SingleOrDefault();
                if (user == null)
                {
                    Message m = new Message()
                    {
                        color = "Red",
                        message = "Project UNSAVED, error on User Identity!"
                    };
                    messages.Add(m);
                    return Json(messages);
                }
                //Office office = user.IdOffice > 0
                //    ? uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault()
                //    : uow.Offices.Where(o => o.IdOffice == 1).SingleOrDefault();
                //if (user.IdOffice != null)
                //{

                //}
                Progetto progetto = new Progetto()
                {

                    idClient = p.idClient,
                    // idLaboratorio = p.idLaboratorio,
                    //Status = p.Status,
                    Titolo = p.Titolo,
                    WO_Number = p.WO_Number.IndexOf('/') <= 0 && p.WO_Number.Length > 8 ? p.WO_Number.IndexOf("-IT") <= 0 ? p.WO_Number + "-IT" : p.WO_Number : p.WO_Number,
                    Director = p.Director,
                    IsActive = true,
                    ProjectActivities = p.ProjectActivities,
                    TimeLines = p.TimeLines,
                    PaymentLineCode = p.PaymentLineCode,
                    PaymentLineProgressive = "001",// progressive
                    CreationDate = DateTime.Now,
                    IdUserCreation = user.IdUtente,
                    IdOffice = user.IdOffice == 0 ? 1 : user.IdOffice,
                    DisplayName = p.DisplayName

                };
                if (save) { uow.Progetti.Add(progetto); }
                try
                {
                    if (save) { uow.Commit(); }

                }
                catch (Exception ex)
                {

                    Message m = new Message()
                    {
                        color = "Red",
                        message = "Project UNSAVED, error while saving!"
                    };
                    messages.Add(m);
                }
                finally
                {
                    if (save)
                    {
                        Message m = new Message()
                        {
                            color = "Green",
                            message = "Project CREATED successfully."
                        };
                        messages.Add(m);

                    }

                }

            }
            else
            {
                Message m = new Message()
                {
                    color = "Red",
                    message = "Project UNSAVED, error while saving!"
                };
                messages.Add(m);
            }
            return Json(messages);
        }

        [AcceptVerbs(HttpVerbs.Get)]
        public JsonResult GetShifts()
        {

            //using (var client = new EDMS_WS.WebServiceEdmsSoapClient("EDMS_WSSoap"))
            //{
            //    var test = client.AutocompletaListaProgetti(query);
            //}



            var response = uow.Turni.ToList();
            return Json(response, JsonRequestBehavior.AllowGet);
        }
        public JsonResult ChangeStatus(int id)
        {


            return null;
            //return Json(response, JsonRequestBehavior.AllowGet);
        }

        //public ActionResult OldWoList(int idProgetto)
        //{

        //    var wos = uow.TimeLines.Where(x => x.idProgetto == idProgetto).Include(x => x.Stato).Include(x => x.Progetto).Include(x => x.Risorsa).Include(x => x.Laboratorio).OrderBy(x => x.StartDate).ToList();



        //    var response = wos.Select(x => new WOListModel()
        //    {
        //        Id = x.idTimeLine,
        //        startdate = x.StartDate,
        //        enddate = x.EndDate,
        //        resource = x.Risorsa != null ? x.Risorsa.Cognome + " " + x.Risorsa.Nome : "N.A.",
        //        director = x.Progetto.Director,
        //        status = x.Deleted?"DELETED": x.Stato.Descrizione,
        //        laboratory = x.Laboratorio.Descrizione

        //    }).ToList();
        //    return View(response.ToList());
        //}




        private bool getEntity(string entityname, string comparision)
        {
            return entityname.ToUpper().Contains(comparision.ToUpper());
        }
        public async Task<bool> UpdateEDMSPrj(int idproject, string Titolo, string NavNumber)
        {
            EDMSDbContext dbContext = new EDMSDbContext();
            using (var transaction = dbContext.Database.BeginTransaction())
            {
                try
                {
                    string sql = "update EDMS.dbo.progetto set titolo={0},codice={1} where idscheduler={2}";
                    string finalSql = string.Format(sql, Titolo, NavNumber, idproject);
                    await dbContext.Database.ExecuteSqlCommandAsync(finalSql);
                }
                catch (Exception)
                {

                    return false;
                }


            }
            return true;
        }
        [HttpPost]
        //public JsonResult Edit(Progetto updatedPrj)
        public JsonResult Edit(string idProgetto, string idClient, string Titolo, string WO_Number, string Director, string TimeLines, ProjectActivity[] prjActivities, string PaymentLineCode, bool IsClosed, string DisplayName)
        {
            Message m = new Message()
            {
                color = "Green",
                message = "Project Updated successfully."

            };
            bool response = true;
            int idprj = Convert.ToInt32(idProgetto);
            Progetto prj = uow.Progetti.Include(x => x.TimeLines).Where(pr => pr.idProgetto == idprj).SingleOrDefault();
            User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
            //if (user.IdOffice > 0)
            //{

            //    if (user.IdOffice == 2 && prj.IdOffice != user.IdOffice)
            //    {
            //        m.color = "Red";
            //        m.message = "Project UNSAVED, USER cannot edit!";
            //        return Json(m);
            //    }

            //}

            //if (prj.IdOffice == 0 && WO_Number.Contains("SDIRO"))
            //{
            //    prj.IdOffice = 1;
            //}
            //if (prj.IdOffice == 0 && WO_Number.Contains("SDIIT"))
            //{
            //    prj.IdOffice = 2;
            //}
            if (ModelState.IsValid)
            {
                string old_prjno = prj.WO_Number;
                string old_prjname = prj.Titolo;
                // prj.IdOffice=prj.IdOffice==0? 
                try
                {

                    if (old_prjno != WO_Number || old_prjname != Titolo)
                    {
                        //todo modificare su EDMS
                        try
                        {
                            EDMSDbContext dbContext = new EDMSDbContext();
                            using (var transaction = dbContext.Database.BeginTransaction())
                            {
                                try
                                {
                                    //string sql = "update EDMS.dbo.progetto set titolo='{0}',codice='{1}' where idscheduler={2}";
                                    //string finalSql = string.Format(sql, Titolo.Trim(), WO_Number, prj.idProgetto);
                                    //// dbContext.Database.ExecuteSqlCommandAsync(finalSql);
                                    //dbContext.Database.ExecuteSqlCommand(finalSql);
                                    dbContext.Database.ExecuteSqlCommand(
        "update EDMS.dbo.progetto set titolo=@titolo, codice=@codice where idscheduler=@id",
        new SqlParameter("@titolo", Titolo.Trim()),
        new SqlParameter("@codice", WO_Number),
        new SqlParameter("@id", prj.idProgetto)
    );
                                    transaction.Commit();
                                }
                                catch (Exception ex)
                                {
                                    response = false;
                                    m.color = "Red";
                                    m.message = "Project SAVED; ERROR while update EDMS maybe project don't exist!";
                                    transaction.Rollback();
                                }
                                response = true;

                            }


                        }
                        catch (SoapException exception)
                        {
                            string message = exception != null ? exception.InnerException != null && !string.IsNullOrEmpty(exception.InnerException.Message) ? exception.InnerException.Message : exception.Message : "";
                            string stacktrace = exception != null ? exception.StackTrace : "";
                            Logger.Instance.Error($"Error saving Prj (Edit) {message}");
                            Logger.Instance.Error($"Error saving Prj (Edit) {stacktrace}");
                            //Elmah.ErrorLog.GetDefault(System.Web.HttpContext.Current).Log(new Elmah.Error(sex));
                            m.color = "Red";
                            m.message = "Project SAVED; ERROR while update EDMS maybe project don't exist!";
                        }



                    }
                    prj.idProgetto = Convert.ToInt32(idProgetto);
                    // prj.idLaboratorio = p.idLaboratorio;
                    prj.idClient = Convert.ToInt32(idClient);
                    prj.Titolo = Titolo;
                    prj.WO_Number = WO_Number;
                    //prj.WO_Number = WO_Number.IndexOf('/') <= 0 && WO_Number.Length > 8
                    //    ? WO_Number.IndexOf("-IT") <= 0 ? WO_Number + "-IT" : WO_Number
                    //    : WO_Number;
                    if (prj.Director != Director)
                    {
                        
                        var tochange = prj.TimeLines.Where(x => x.StartDate.Date > DateTime.Now.Date && x.Director.ToUpper() != prj.Director).ToList();
                        Logger.Instance.Info($"Edit project changing {tochange.Count()} WOs old director: {prj.Director} new director {Director}");
                        foreach (var item in tochange)
                        {
                            item.Director = Director;
                        }
                    }
                    prj.Director = Director;
                    //  prj.TimeLines = TimeLines;
                    prj.ProjectActivities = prjActivities;
                    prj.PaymentLineCode = PaymentLineCode;
                    prj.Is_Closed = IsClosed;
                    prj.idStato = IsClosed ? (int)StatusEnum.CLOSED : (int)StatusEnum.CONFIRMED;
                    prj.DisplayName = DisplayName;
                    uow.Progetti.AddOrUpdate(prj);
                    uow.Commit();

                }
                catch (Exception exception)
                {
                    string message = exception != null ? exception.InnerException != null && !string.IsNullOrEmpty(exception.InnerException.Message) ? exception.InnerException.Message : exception.Message : "";
                    string stacktrace = exception != null ? exception.StackTrace : "";
                    Logger.Instance.Error($"Error saving Prj (Edit) {message}");
                    Logger.Instance.Error($"Error saving Prj (Edit) {stacktrace}");
                    m.color = "Red";
                    m.message = "Project UNSAVED, error while saving! ";// + ex.Message + " " + ex.StackTrace;
                }
            }
            else
            {
                m.color = "Red";
                m.message = "Project UNSAVED, error while saving check fields!";
            }
            //var labs = from lab in uow.Laboratori
            //           select new { Idlab = lab.idLaboratorio, Descrizione = lab.Descrizione };
            //SelectList listalabs = new SelectList(labs, "Idlab", "Descrizione", prj.idLaboratorio);
            //ViewBag.Laboratori = listalabs;


            var clients = from cli in uow.Clienti
                          select new { idClient = cli.idClient, Descrizione = cli.DescrizioneCliente };
            SelectList Committenti = new SelectList(clients, "idClient", "Descrizione", prj.idClient);
            return Json(m);
        }


        public ActionResult Edit(int idProgetto)
        {
            Progetto prj = uow.Progetti.Where(p => p.idProgetto == idProgetto).Include(p => p.ProjectActivities).SingleOrDefault();
            prj.idStato = prj.Is_Closed ? (int)StatusEnum.CLOSED : prj.idStato;
            var labs = from lab in uow.Laboratori
                       select new { Idlab = lab.idLaboratorio, Descrizione = lab.Descrizione };
            //SelectList listalabs = new SelectList(labs, "Idlab", "Descrizione", prj.idLaboratorio);
            //ViewBag.Laboratori = listalabs;

            //var stati = from stato in uow.Stati
            //            select new { IdStato = stato.idStato, Descrizione = stato.Descrizione };
            //SelectList Stati = new SelectList(stati, "IdStato", "Descrizione");
            //ViewBag.Stati = Stati;
            var activities = uow.Activities.ToList();

            SelectList quotes = new SelectList(activities, "idActivity", "Description");


            ViewBag.Quotes = quotes;

            var clients = from cli in uow.Clienti
                          select new { idClient = cli.idClient, Descrizione = cli.DescrizioneCliente };
            SelectList Committenti = new SelectList(clients, "idClient", "Descrizione", prj.idClient);
            ViewBag.Committente = Committenti;

            //List<ChangeLog> Logs =
            //    uow.ChangeLogs.Where(
            //        c =>
            //            c.OldValue.Contains("idProgetto|" + idProgetto.ToString()) ||
            //            c.NewValue.Contains("idProgetto|" + idProgetto.ToString()) && c.IdProject==null

            //            ).ToList();
            List<ChangeLog> Logs = new List<ChangeLog>();// log1.Union(log2).ToList();
            List<LogViewModel> lvModels = new List<LogViewModel>();

            if (User.IsInRole("Super User") || User.IsInRole("SuperUser"))
            {


                var log1 = uow.ChangeLogs.Where(c =>
                            c.OldValue.Contains("idProgetto|" + idProgetto.ToString()) ||
                            c.NewValue.Contains("idProgetto|" + idProgetto.ToString()) && c.IdProject == null
                            ).ToList();

                var log2 = uow.ChangeLogs.Where(c => c.IdProject == idProgetto).ToList();

                Logs = log1.Union(log2).ToList();

                //  test.Select(a=>a)
                //List<ChangeLog> Logs = 
                foreach (ChangeLog log in Logs.Where(l => l.OperationType > 0).OrderByDescending(l => l.DateChanged))
                {
                    LogViewModel lvm = new LogViewModel();
                    lvm.Operation = GetEnumDescription.GetDescription<OperationType>(log.OperationType);
                    lvm.OperationDate = log.DateChanged;
                    if (log.EntityName.Contains("EDMS_Scheduler.Model"))
                    {
                        lvm.Class = log.EntityName.Split(new[] { "EDMS_Scheduler.Model." }, StringSplitOptions.None)[1].ToUpper();
                    }
                    else if (log.EntityName.Contains("_"))
                    {
                        lvm.Class = log.EntityName.Split('_')[0].ToUpper();
                    }
                    else
                    {
                        lvm.Class = log.EntityName.ToUpper();
                    }
                    switch (lvm.Class)
                    {
                        case "TIMELINE":
                            lvm.Class = "WorkOrder";
                            break;
                        default:
                            lvm.Class = "N/A";
                            break;
                    }
                    lvm.Property = log.PropertyName;
                    lvm.OldValue = log.OldValue;
                    lvm.NewValue = log.NewValue;
                    lvm.UserName = log.User.UserName.Replace(".", " ").ToUpper();
                    lvModels.Add(lvm);

                }
                //BCHelper helper = new BCHelper();
                //var plines=helper.getpaymentlines(prj.WO_Number);
            }
            ViewBag.ChangeLog = lvModels;

            return PartialView(prj);
        }

        [HttpPost]
        public JsonResult GetPaymentLines(string projectId,string BCCODE, int draw, int start, int length,
           string searchValue = "", string sortColumn = "", string sortDirection = "asc")
        {
            try
            {
                // Ottieni il progetto per il WO_Number
                // Assumendo che tu abbia un modo per ottenere il progetto dal projectId
                var project = string.IsNullOrEmpty(projectId) ? new Progetto() { WO_Number=BCCODE} :uow.Progetti.Find(Convert.ToInt32(projectId)); // GetProjectById(int.Parse(projectId)); // Implementa questo metodo

                if (project == null || string.IsNullOrEmpty(project.WO_Number))
                {
                    return Json(new
                    {
                        draw = draw,
                        recordsTotal = 0,
                        recordsFiltered = 0,
                        data = new List<object>()
                    });
                }

                BCHelper helper = new BCHelper();
                var plines = helper.getpaymentlines(project.WO_Number);

                // Applica filtro di ricerca se presente
                if (!string.IsNullOrEmpty(searchValue))
                {
                    plines = plines.Where(p =>
                        (p.Code != null && p.Code.ToLower().Contains(searchValue.ToLower())) ||
                        (p.Description != null && p.Description.ToLower().Contains(searchValue.ToLower())) ||
                        (p.ProjectNo != null && p.ProjectNo.ToLower().Contains(searchValue.ToLower())) ||
                        (p.PaymentType != null && p.PaymentType.ToLower().Contains(searchValue.ToLower())) ||
                        (p.Service != null && p.Service.ToLower().Contains(searchValue.ToLower()))
                    ).ToList();
                }

                var totalRecords = plines.Count;

                // Applica ordinamento
                if (!string.IsNullOrEmpty(sortColumn))
                {
                    switch (sortColumn.ToLower())
                    {
                        case "code":
                            plines = sortDirection == "asc" ?
                                plines.OrderBy(p => p.Code).ToList() :
                                plines.OrderByDescending(p => p.Code).ToList();
                            break;
                        case "description":
                            plines = sortDirection == "asc" ?
                                plines.OrderBy(p => p.Description).ToList() :
                                plines.OrderByDescending(p => p.Description).ToList();
                            break;
                        case "amount":
                            plines = sortDirection == "asc" ?
                                plines.OrderBy(p => p.Amount).ToList() :
                                plines.OrderByDescending(p => p.Amount).ToList();
                            break;
                        case "planinvoicedate":
                            plines = sortDirection == "asc" ?
                                plines.OrderBy(p => p.PlanInvoiceDate).ToList() :
                                plines.OrderByDescending(p => p.PlanInvoiceDate).ToList();
                            break;
                        default:
                            plines = plines.OrderBy(p => p.Code).ToList();
                            break;
                    }
                }

                // Applica paginazione
                var pagedData = plines.Skip(start).Take(length).ToList();

                // Formatta i dati per DataTables
                var formattedData = plines.Select(p => new
                {
                    Code = p.Code ?? "",
                    Description = p.Description ?? "",
                    CurrencyCode = p.CurrencyCode ?? "",
                    Amount = p.Amount?.ToString("N2") ?? "0.00",
                    AmountLCY = p.AmountLCY?.ToString("N2") ?? "0.00",
                    PaymentType = p.PaymentType ?? "",
                    IsPosted = p.IsPosted ? "Yes" : "No",
                    PlanInvoiceDate = p.PlanInvoiceDate?.ToString("dd/MM/yyyy") ?? "",
                    TaskCode = p.TaskCode ?? "",
                    CustomerNo = p.CustomerNo ?? "",
                    IsReadyToInvoice = p.IsReadyToInvoice ? "Yes" : "No",
                    PoStatus = p.PoStatus ?? "",
                    PlannedDeliveryDate = p.PlannedDeliveryDate?.ToString("dd/MM/yyyy") ?? "",
                    UnitPrice = p.UnitPrice?.ToString("N2") ?? "0.00",
                    Service = p.Service ?? "",
                    ProjectManager = string.Join(", ", p.ProjectManager ?? new List<string>()),
                    CmComments = p.CmComments ?? ""
                }).ToArray();

                return Json(new
                {
                    draw = draw,
                    recordsTotal = plines.Count(),// helper.getpaymentlines(project.WO_Number).Count, // Total senza filtri
                    recordsFiltered = totalRecords, // Total con filtri
                    data = formattedData
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    draw = draw,
                    recordsTotal = 0,
                    recordsFiltered = 0,
                    data = new List<object>(),
                    error = ex.Message
                });
            }
        }
        [HttpPost]
        public ActionResult Delete(int idProgetto)
        {
            string msg;
            try
            {

                Progetto prj = uow.Progetti.Where(pr => pr.idProgetto == idProgetto).SingleOrDefault();
                if (prj.Is_Closed == true)
                {
                    return Json("Project Is closed; the project cannot be deleted");
                }
                prj.IsActive = false;
                // uow.Progetti.Remove(uow.Progetti.Where(p => p.idProgetto == idProgetto).SingleOrDefault());
                uow.Commit();
                msg = "Project and his events successfully deleted";
            }
            catch (Exception ex)
            {
                msg = "An error occurring while deleting project.";
            }
            return Json(msg);
        }
        [HttpPost]
        public ActionResult UnDelete(int idProgetto)
        {
            string msg;
            try
            {

                Progetto prj = uow.Progetti.Where(pr => pr.idProgetto == idProgetto).SingleOrDefault();
                prj.IsActive = true;
                // uow.Progetti.Remove(uow.Progetti.Where(p => p.idProgetto == idProgetto).SingleOrDefault());
                uow.Commit();
                msg = "Project and his events successfully UNDELETED";
            }
            catch (Exception ex)
            {
                msg = "An error occurring while undeleting project.";
            }
            return Json(msg);
        }
        public ActionResult PrjList()
        {
            List<PrjViewModel> prjs = new List<PrjViewModel>();
            GridViewModel g = new GridViewModel();
            var projects = uow.Progetti.AsNoTracking().OrderByDescending(x=>x.CreationDate).Select(p => new PrjViewModel
            {
                Id = p.idProgetto,
                Titolo = p.Titolo,
                //   Laboratorio = p.Laboratorio.Descrizione,
                Ciente = p.Cliente.DescrizioneCliente,
                Director = p.Director,
                WO_Number = p.WO_Number,
                Active = p.IsActive,
                StartDate = uow.TimeLines.Where(t => t.idProgetto == p.idProgetto).OrderBy(t => t.StartDate).Select(t => t.StartDate).Take(1).FirstOrDefault(),
                EndDate = uow.TimeLines.Where(t => t.idProgetto == p.idProgetto).OrderByDescending(t => t.EndDate).Select(t => t.EndDate).Take(1).FirstOrDefault(),
                CreationDate = p.CreationDate,
                UserCreation = p.UserCreation.UserName,
                IsClosed = p.Is_Closed,
                Office = p.Office.Description.ToUpper()

            }).ToList(); //.Where(p=>p.IsActive);
            //var query = from p in projects.OrderBy(p => p.Titolo)
            //            select
            //                new PrjViewModel
            //                {
            //                    Id = p.idProgetto,
            //                    Titolo = p.Titolo,
            //                    //   Laboratorio = p.Laboratorio.Descrizione,
            //                    Ciente = p.Cliente.DescrizioneCliente,
            //                    Director = p.Director,
            //                    WO_Number = p.WO_Number,
            //                    Active = p.IsActive,
            //                    StartDate = uow.TimeLines.Where(t => t.idProgetto == p.idProgetto).OrderBy(t => t.StartDate).Select(t => t.StartDate).Take(1).FirstOrDefault(),
            //                    EndDate = uow.TimeLines.Where(t => t.idProgetto == p.idProgetto).OrderByDescending(t => t.EndDate).Select(t => t.EndDate).Take(1).FirstOrDefault(),
            //                    CreationDate = p.CreationDate,
            //                    UserCreation = p.UserCreation.UserName,
            //                    IsClosed = p.Is_Closed,
            //                    Office = p.Office.Description.ToUpper()

            //                };
            //IEnumerable<PrjViewModel> lista = query.ToList();
            g.prjList = projects;
            return View(g);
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

        [AcceptVerbs(HttpVerbs.Get)]
        public JsonResult GetTitles(string query)
        {

            var quaryBase = from p in uow.Progetti
                            where (p.Titolo.Contains(query) && p.IsActive)
                            select new { Id = p.idProgetto, Description = p.Titolo, Director = p.Director };

            var response = quaryBase.Select(r => new
            {
                Text = r.Description,
                ID = r.Id,
                Director = r.Director
            });

            return Json(response, JsonRequestBehavior.AllowGet);
        }


        public ActionResult GetTitleList(string query)
        {
            return Json(_GetTitleList(query), JsonRequestBehavior.AllowGet);
        }

        private List<Autocomplete> _GetTitleList(string query)
        {
            List<Autocomplete> titles = new List<Autocomplete>();
            try
            {


                var resources = uow.Progetti.Where(p => p.Titolo.Contains(query) && p.IsActive);
                //var results = (from p in resources
                //               where (p.).Contains(query)
                //               orderby p.Titolo
                //               select p).ToList();
                foreach (var r in resources.Take(20))
                {
                    // create objects
                    Autocomplete prj = new Autocomplete();

                    prj.Name = string.Format("{0}", r.Titolo);
                    prj.Id = string.Format("{0}", "0");

                    titles.Add(prj);
                }

            }
            catch (Exception eceex)
            {
                if (eceex.InnerException != null)
                {
                    throw eceex.InnerException;
                }
                throw;
            }

            return titles;
        }
        public ActionResult GetDirectorList(string query)
        {
            return Json(_GetDirectors(query), JsonRequestBehavior.AllowGet);
        }

        public class Autocomplete
        {
            public string Id { get; set; }

            public string Name { get; set; }
        }
        private List<Autocomplete> _GetDirectors(string query)
        {
            List<Autocomplete> people = new List<Autocomplete>();
            try
            {

                GetResourcesFromEDMS.GetResources getres = new GetResources();
                var resources = getres.GetResourceList(query);
                //var results = (from p in resources
                //               where (p.).Contains(query)
                //               orderby p.Titolo
                //               select p).ToList();
                foreach (var r in resources.Take(20))
                {
                    // create objects
                    Autocomplete person = new Autocomplete();

                    person.Name = string.Format("{0}", r.Text);
                    person.Id = string.Format("{0}", r.Text);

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

        public JsonResult UpdateNavisionCode(int idprj, string navcod)
        {
            Progetto prj = uow.Progetti.Find(idprj);

            prj.WO_Number = navcod;

            try
            {
                try
                {

                    //if (prj.IdOffice == 1 || prj.IdOffice == 0)
                    //{
                    //   // UploadprjTestRome.UpdateProjectSoapClient c = new UploadprjTestRome.UpdateProjectSoapClient();
                    //    UpdateProjectSoapClient c = new UpdateProjectSoapClient();
                    //    c.UpdatePrj(prj.idProgetto, navcod.ToUpper(), prj.Titolo.ToUpper());
                    //}
                    //else
                    //{
                    //    //  EDMS_Scheduler.Web.UploadPrjMilantest.UpdateProjectSoapClient c = new EDMS_Scheduler.Web.UploadPrjMilantest.UpdateProjectSoapClient();
                    //    UpdateProjectMilan.UpdateProjectSoapClient c = new UpdateProjectMilan.UpdateProjectSoapClient();
                    //    c.UpdatePrj(prj.idProgetto, navcod.ToUpper(), prj.Titolo.ToUpper());
                    //}
                    try
                    {
                        EDMSDbContext dbContext = new EDMSDbContext();
                        using (var transaction = dbContext.Database.BeginTransaction())
                        {
                            try
                            {
                                string sql = "update EDMS.dbo.progetto set titolo='{0}',codice='{1}' where idscheduler={2}";
                                string finalSql = string.Format(sql, prj.Titolo.ToUpper().Trim(), navcod.ToUpper(), prj.idProgetto);
                                // dbContext.Database.ExecuteSqlCommandAsync(finalSql);
                                dbContext.Database.ExecuteSqlCommand(finalSql);
                                transaction.Commit();
                            }
                            catch (Exception ex)
                            {
                                //response = false;
                                //m.color = "Red";
                                //m.message = "Project SAVED; ERROR while update EDMS maybe project don't exist!";
                                transaction.Rollback();
                            }
                            // response = true;

                        }


                    }
                    catch (SoapException sex)
                    {
                        //Elmah.ErrorLog.GetDefault(System.Web.HttpContext.Current).Log(new Elmah.Error(sex));
                        Logger.Instance.Info("Error : " + sex.Message);

                    }

                }
                catch (SoapException sex)
                {
                    //Elmah.ErrorLog.GetDefault(System.Web.HttpContext.Current).Log(new Elmah.Error(sex));
                    Logger.Instance.Info("Error : " + sex.Message);

                    return Json("KO");
                }

                uow.Progetti.AddOrUpdate(prj);
                uow.Commit();

                return Json("OK");
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"{System.Web.HttpContext.Current.Request.Url} {ex.Message}");
                return Json("KO");

            }

        }

        public ActionResult PrjExportList()
        {
            string[] intestazioni = new string[]{
                    "Navision Code",
                    "Title",
                    "Creation Date",
                    "Client Manager"


                };




            var List = uow.Progetti.Where(p => p.IsActive && p.CreationDate != null).OrderBy(p => p.WO_Number).Select(x => new
            {
                NavCode = x.WO_Number,
                Title = x.Titolo,
                CreationeDate = x.CreationDate,
                ClientManager = x.UserCreation.UserName
            }).ToList();

            using (ExcelPackage pck = new ExcelPackage())
            {
                ExcelWorksheet ws = pck.Workbook.Worksheets.Add("Project List");
                ws.Cells["A1"].LoadFromCollection(List, true);
                for (int c = 0; c < intestazioni.Length; c++)
                {
                    ws.Cells[1, c + 1].Value = intestazioni[c];
                }
                using (ExcelRange rng = ws.Cells["A1:D1"])
                {
                    rng.Style.Font.Bold = true;
                    rng.Style.Fill.PatternType = ExcelFillStyle.Solid;                      //Set Pattern for the background to Solid
                    rng.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(79, 129, 189));  //Set color to dark blue
                    rng.Style.Font.Color.SetColor(Color.White);


                }
                ws.Column(3).Style.Numberformat.Format = "dd/mm/yyyy";
                //Response.Clear();
                //Response.Expires = -1;
                //Response.Buffer = true;
                //Response.ContentType = "application/ms-excel";

                //Response.AddHeader("content-disposition", "attachment;  filename=ProjectList.xlsx");
                //Response.AddHeader("content-length", pck.Stream.Length.ToString());
                //Response.BinaryWrite(pck.GetAsByteArray());
                //Response.Flush();
                //Response.Close();
                string mmstr = "0" + DateTime.Now.Month.ToString();
                var stream = new MemoryStream();
                pck.SaveAs(stream);

                string fileName = "ProjectList.xlsx";
                string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

                stream.Position = 0;
                return File(stream, contentType, fileName);
            }
            return View();
        }
        //NAV-BC connection
        #region NAV-BC
        //[HttpPost]
        //public JsonResult getNavTitlesBC(string query, string type)
        //{
        //    // local = Facility == "LV" || Facility == "LV" ? true : local;
        //    //local = true;
        //    NAV.BPM_WS ws = new NAV.BPM_WS();
        //    List<NAVPrjDto> result = new List<NAVPrjDto>();
        //    projects vs = new projects();
        //    try
        //    {
        //        ws.Credentials = new NetworkCredential("bpm_prod_ws", "3ucEp8PH", "EU");
        //        //ws.Credentials = new NetworkCredential("bpm_prod_ws", "3ucEp8PH", "EU");
        //        ws.Timeout = 1000000;
        //        search s = new search();
        //        prefix p = new prefix();
        //        s.contains = new contains[] { new contains { fieldName = type=="TITLE"? "Description" :"No.", Text = new string[] { query } } };
        //        ws.GetProjectsByPrefix(s, ref vs);

        //        result = vs.project == null ? new List<NAVPrjDto>()
        //            :
        //            vs.project.ToList().Select(x => new NAVPrjDto()
        //            {
        //                billToCustomerName = x.billToCustomerName,
        //                billToCustomerNo = x.billToCustomerNo,
        //                description = x.description,
        //                description2 = x.description2,
        //                no = x.no,
        //                opsDubbingProjectStatus = "",
        //                projectManager = string.Join("\r\n", x.projectManager.ToList())
        //                //x.opsDubbingProjectStatus,


        //            }).ToList();
        //        return Json(result);

        //    }
        //    catch (Exception ex)
        //    {
        //        Logger.Instance.Error("Error getNavTitlesbyPrjnumber " + ex.Message);
        //        Logger.Instance.Error("Error getNavTitlesbyPrjnumber " + ex.StackTrace);
        //    }


        //    return Json(result, JsonRequestBehavior.AllowGet);
        //}



        [HttpPost]
        public JsonResult getTitlesBC(string title, string bccode)
        {
            // local = Facility == "LV" || Facility == "LV" ? true : local; 
            //local = true;
            BC_PROD.BPM_WS ws = new BC_PROD.BPM_WS();
            List<NAVPrjDto> result = new List<NAVPrjDto>();
            projects vs = new projects();
            try
            {
                Logger.Instance.Info("Start getNavTitlesbyPrjnumberBC");

                BCHelper helper = new BCHelper();
                result = helper.getBCTitles(title, bccode);

            }
            catch (Exception ex)
            {
                Logger.Instance.Error("Error getNavTitlesbyPrjnumber " + ex.Message);
                Logger.Instance.Error("Error getNavTitlesbyPrjnumber " + ex.StackTrace);
            }


            return Json(result, JsonRequestBehavior.AllowGet);
        }
        [HttpPost]
        public JsonResult getCustomerBC(string query)
        {
            BC_PROD.BPM_WS ws = new BC_PROD.BPM_WS();
            customers vs = new customers();

            List<BCcustomerDto> result = new List<BCcustomerDto>();

            try
            {
                BCHelper bcProd = new BCHelper();

                result = bcProd.GetCustomerBC(query);

            }
            catch (Exception ex)
            {
                Logger.Instance.Error("Error getCustomerBC " + ex.Message);
                Logger.Instance.Error("Error getCustomerBC " + ex.StackTrace);
            }
            if (result != null && result.Count() > 0)
            {
                Client cust = new Client();
                var c = result.First();
                if (!uow.Clienti.Any(x => x.DescrizioneCliente.ToUpper() == c.name.ToUpper()))
                {

                    //cust.Address = c.address;
                    //cust.AoRFile = null;
                    //cust.City = c.city;
                    //cust.Country = c.country;
                    //cust.CustomerNo = c.id;
                    cust.DescrizioneCliente = c.name;
                    // cust.EMail = string.Empty;
                    //cust.IdFinalCustomer = null;
                    //cust.IsActive = true;
                    //cust.PhoneNo = string.Empty;
                    uow.Clienti.Add(cust);
                    uow.Commit();
                }
                else
                {
                    cust = uow.Clienti.Where(x => x.DescrizioneCliente.ToUpper() == c.name.ToUpper()).First();
                }
                //uow.Clienti.AddOrUpdate(cust);
                //uow.Commit();
                return Json(new { IdClient = cust.idClient, DescrizioneCliente = cust.DescrizioneCliente });
            }

            return Json(result, JsonRequestBehavior.AllowGet);

            // return Json(response, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult getFinalCustomerBC(string query)
        {
            if (query == null)
            {
                return Json(new { IdClient = (int?)null, DescrizioneCliente = "" });
            }
            BC_PROD.BPM_WS ws = new BC_PROD.BPM_WS();
            customers vs = new customers();
            try
            {
                // ws.Credentials = new NetworkCredential("bpm_prod_ws", "3ucEp8PH", "EU");
                ws.Credentials = new NetworkCredential("bpm_prod_ws", "3ucEp8PH", "EU");
                //ws.Credentials = new NetworkCredential("bpm_prod_ws", "3ucEp8PH", "EU");

                ws.Timeout = 1000000;

                search s = new search();
                prefix p = new prefix();

                s.contains = new contains[] { new contains { fieldName = "Name", Text = new string[] { query } } };

                //s.contains = new contains[] { new contains { fieldName = "Description", Text = new string[] { query } }};
                ws.getCustomerByPrefix(s, ref vs);

                if (vs.customer != null)
                {
                    var c = vs.customer.ToList().First();

                    return Json(new { IdClient = 0, DescrizioneCliente = vs.customer.First().name });
                }
                else
                {
                    return Json(new { IdClient = 0, DescrizioneCliente = string.Empty });

                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error("Error getFinalCustomerBC " + ex.Message);
                Logger.Instance.Error("Error getFinalCustomerBC " + ex.StackTrace);
            }

            return Json(vs.customer != null ? vs.customer.ToList() : new List<customer>(), JsonRequestBehavior.AllowGet);
            // return Json(response, JsonRequestBehavior.AllowGet);
        }


        //[HttpPost]
        //public JsonResult getNavTitlesBC(string query, bool local)
        //{
        //    // local = Facility == "LV" || Facility == "LV" ? true : local;
        //    //local = true;
        //    BC_PROD.BPM_WS ws = new BC_PROD.BPM_WS();
        //    List<NAVPrjDto> result = new List<NAVPrjDto>();
        //    projects vs = new projects(); 

        //    try
        //    {


        //        result = getBCTitles(query, "");

        //    }
        //    catch (Exception ex)
        //    {
        //        Logger.Instance.Error("Error getNavTitlesbyPrjnumber " + ex.Message);
        //        Logger.Instance.Error("Error getNavTitlesbyPrjnumber " + ex.StackTrace);
        //    }


        //    return Json(result, JsonRequestBehavior.AllowGet);
        //}

        #endregion

        public ActionResult WoList(int idProgetto)
        {
            var model = new WOListViewModel();
            ViewBag.IdPrj = idProgetto;
            return View(model);
        }

        [HttpPost]
        public JsonResult GetWOListData(int idprj)
        {
            try
            {
                // Read DataTables parameters from Request.Form
                var draw = int.Parse(Request.Form["draw"]);
                var start = int.Parse(Request.Form["start"]);
                var length = int.Parse(Request.Form["length"]);
                var searchValue = Request.Form["search[value]"];
                var sortColumnIndex = int.Parse(Request.Form["order[0][column]"]);
                var sortDirection = Request.Form["order[0][dir]"];

                // Get column search values
                var columnSearchValues = new Dictionary<string, string>();
                for (int i = 0; i < 9; i++)
                {
                    var columnSearch = Request.Form[$"columns[{i}][search][value]"];
                    if (!string.IsNullOrEmpty(columnSearch))
                    {
                        var columnName = Request.Form[$"columns[{i}][name]"];
                        columnSearchValues[columnName] = columnSearch;
                    }
                }

                // Start with base query
                var query = uow.TimeLines
                    .Where(x => x.idProgetto == idprj) // && !x.Deleted || x.Deleted) // Include all or filter as needed
                    .Select(x => new
                    {
                        x.idTimeLine,
                        x.StartDate,
                        x.EndDate,
                        Resource = x.Risorsa != null ? x.Risorsa.Cognome + " " + x.Risorsa.Nome : "N.A.",
                        Director = x.Director ?? (x.Progetto != null ? x.Progetto.Director : ""),
                        Status = x.Deleted ? "DELETED" : (x.Stato != null ? x.Stato.Descrizione : ""),
                        Studio = x.Laboratorio != null ? x.Laboratorio.Descrizione : ""
                    });

                // Get total count before filtering
                var totalRecords = query.Count();

                // Apply global search
                if (!string.IsNullOrEmpty(searchValue))
                {
                    query = query.Where(x =>
                        x.Resource.Contains(searchValue) ||
                        x.Director.Contains(searchValue) ||
                        x.Status.Contains(searchValue) ||
                        x.Studio.Contains(searchValue)
                    );
                }

                // Apply column-specific search
                foreach (var columnSearch in columnSearchValues)
                {
                    var columnName = columnSearch.Key;
                    var searchVal = columnSearch.Value;

                    switch (columnName)
                    {
                        case "Data":
                            // Search by date (you may need to adjust format)
                            query = query.Where(x =>
                                x.StartDate.ToString().Contains(searchVal));
                            break;
                        case "StartTime":
                            query = query.Where(x =>
                                x.StartDate.ToString().Contains(searchVal));
                            break;
                        case "EndTime":
                            query = query.Where(x =>
                                x.EndDate.ToString().Contains(searchVal));
                            break;
                        case "Studio":
                            query = query.Where(x => x.Studio.Contains(searchVal));
                            break;
                        case "Resource":
                            query = query.Where(x => x.Resource.Contains(searchVal));
                            break;
                        case "Director":
                            query = query.Where(x => x.Director.Contains(searchVal));
                            break;
                        case "Status":
                            query = query.Where(x => x.Status.Contains(searchVal));
                            break;
                    }
                }

                // Get filtered count
                var filteredRecords = query.Count();

                // Apply sorting
                switch (sortColumnIndex)
                {
                    case 1: // Date
                        query = sortDirection == "asc"
                            ? query.OrderBy(x => x.StartDate)
                            : query.OrderByDescending(x => x.StartDate);
                        break;
                    case 2: // Start Time
                        query = sortDirection == "asc"
                            ? query.OrderBy(x => x.StartDate)
                            : query.OrderByDescending(x => x.StartDate);
                        break;
                    case 3: // End Time
                        query = sortDirection == "asc"
                            ? query.OrderBy(x => x.EndDate)
                            : query.OrderByDescending(x => x.EndDate);
                        break;
                    case 4: // Studio
                        query = sortDirection == "asc"
                            ? query.OrderBy(x => x.Studio)
                            : query.OrderByDescending(x => x.Studio);
                        break;
                    case 5: // Resource
                        query = sortDirection == "asc"
                            ? query.OrderBy(x => x.Resource)
                            : query.OrderByDescending(x => x.Resource);
                        break;
                    case 6: // Director
                        query = sortDirection == "asc"
                            ? query.OrderBy(x => x.Director)
                            : query.OrderByDescending(x => x.Director);
                        break;
                    case 7: // Status
                        query = sortDirection == "asc"
                            ? query.OrderBy(x => x.Status)
                            : query.OrderByDescending(x => x.Status);
                        break;
                    default:
                        query = query.OrderByDescending(x => x.StartDate);
                        break;
                }

                // Apply pagination
                var data = query
                    //.Skip(start)
                    //.Take(length)
                    .ToList()
                    .Select(x => new WOListModel
                    {
                        Id = x.idTimeLine,
                        Data = x.StartDate.ToString("dd/MM/yyyy"),
                        StartTime = x.StartDate.ToString("HH:mm"),
                        EndTime = x.EndDate.ToString("HH:mm"),
                        Resource = x.Resource,
                        Director = x.Director,
                        Status = x.Status,
                        Studio = x.Studio
                    })
                    .ToList();

                // Return DataTables response
                return Json(new
                {
                    draw = draw,
                    recordsTotal = totalRecords,
                    recordsFiltered = filteredRecords,
                    data = data
                });
            }
            catch (Exception ex)
            {
                // Log exception
                return Json(new
                {
                    draw = 0,
                    recordsTotal = 0,
                    recordsFiltered = 0,
                    data = new List<WOListModel>(),
                    error = ex.Message
                });
            }
        }

        [HttpPost]
        public JsonResult DeleteTimeLines(List<int> ids)
        {
            try
            {
                if (ids == null || !ids.Any())
                {
                    return Json(new { success = false, message = "No IDs provided" });
                }

                // Get the timelines to delete
                var timelines = uow.TimeLines
                    .Where(x => ids.Contains(x.idTimeLine))
                    .ToList();

                // Perform soft delete or hard delete based on your requirements
                foreach (var timeline in timelines)
                {
                    timeline.Deleted = true; // Soft delete
                    // Or use: _context.TimeLine.Remove(timeline); for hard delete
                }

                uow.Commit();

                return Json(new
                {
                    success = true,
                    message = $"Successfully deleted {timelines.Count} item(s)"
                });
            }
            catch (Exception ex)
            {
                // Log exception
                return Json(new
                {
                    success = false,
                    message = "Error deleting items: " + ex.Message
                });
            }
        }



    }

    public class PlinesDTO
    {
        public string projectNo { get; set; }

        public string code { get; set; }

        public string description { get; set; }

        public string currencyCode { get; set; }

        public string amount { get; set; }

        public string amountLCY { get; set; }

        public string paymentType { get; set; }

        public string posted { get; set; }

        public string planInvoiceDate { get; set; }

        public string taskCode { get; set; }

        public string customerNo { get; set; }

        public string readyToInvoice { get; set; }

        public string cmComments { get; set; }

        public string poStatus { get; set; }

        public string plannedDeliveryDate { get; set; }

        public string createdDate { get; set; }

        public string unitPrice { get; set; }

        public string service { get; set; }

        public string[] description2 { get; set; }

        public string[] projectManager { get; set; }

        public string[] projectDescription2 { get; set; }

        public string[] projectLanguageCode { get; set; }

        public string[] personResponsible { get; set; }

        public string[] projectDescription { get; set; }
    }
    public class NAVPrjDto
    {


        private string noField;

        private string descriptionField;

        private string description2Field;

        private string billToCustomerNoField;

        private string billToCustomerNameField;

        private string projectManagerField;

        private string finalCustomerNameField;

        private string opsDubbingProjectStatusField;

        /// <remarks/>
        public string no
        {
            get
            {
                return this.noField;
            }
            set
            {
                this.noField = value;
            }
        }

        /// <remarks/>
        public string description
        {
            get
            {
                return this.descriptionField;
            }
            set
            {
                this.descriptionField = value;
            }
        }

        /// <remarks/>
        public string description2
        {
            get
            {
                return this.description2Field;
            }
            set
            {
                this.description2Field = value;
            }
        }

        /// <remarks/>
        public string billToCustomerNo
        {
            get
            {
                return this.billToCustomerNoField;
            }
            set
            {
                this.billToCustomerNoField = value;
            }
        }

        /// <remarks/>
        public string billToCustomerName
        {
            get
            {
                return this.billToCustomerNameField;
            }
            set
            {
                this.billToCustomerNameField = value;
            }
        }

        /// <remarks/>
        public string projectManager
        {
            get
            {
                return this.projectManagerField;
            }
            set
            {
                this.projectManagerField = value;
            }
        }

        /// <remarks/>
        public string finalCustomerName
        {
            get
            {
                return this.finalCustomerNameField;
            }
            set
            {
                this.finalCustomerNameField = value;
            }
        }

        /// <remarks/>
        public string opsDubbingProjectStatus
        {
            get
            {
                return this.opsDubbingProjectStatusField;
            }
            set
            {
                this.opsDubbingProjectStatusField = value;
            }
        }
    }

    public class BCcustomerDto
    {

        public string id { get; set; }
        public string name { get; set; }
        public string searchname { get; set; }
        public string city { get; set; }
        public string country { get; set; }
        public string postCode { get; set; }
        public string address { get; set; }
        public string address2 { get; set; }

    }




    // ViewModel for the view
    public class WOListViewModel
    {
        // Empty for now, can be used for additional view data
    }

    // Model for DataTables rows
    public class WOListModel
    {
        public int Id { get; set; }
        public string Data { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }
        public string Resource { get; set; }
        public string Director { get; set; }
        public string Status { get; set; }
        public string Studio { get; set; }
    }

    // DataTables request model
    public class DataTablesRequest
    {
        public int Draw { get; set; }
        public int Start { get; set; }
        public int Length { get; set; }
        public List<DataTablesColumn> Columns { get; set; }
        public List<DataTablesOrder> Order { get; set; }
        public DataTablesSearch Search { get; set; }
    }

    //public class DataTablesColumn
    //{
    //    public string Data { get; set; }
    //    public string Name { get; set; }
    //    public bool Searchable { get; set; }
    //    public bool Orderable { get; set; }
    //    public DataTablesSearch Search { get; set; }
    //}

    //public class DataTablesOrder
    //{
    //    public int Column { get; set; }
    //    public string Dir { get; set; }
    //}

    //private class DataTablesSearch
    //{
    //    public string Value { get; set; }
    //    public bool Regex { get; set; }
    //}

    // DataTables response model
    public class DataTablesResponse<T>
    {
        public int Draw { get; set; }
        public int RecordsTotal { get; set; }
        public int RecordsFiltered { get; set; }
        public List<T> Data { get; set; }
    }


}
