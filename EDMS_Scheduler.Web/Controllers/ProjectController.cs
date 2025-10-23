using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using DotNetOpenAuth.Messaging;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;

using System.Data;
using System.Data.Entity;
using System.Data.Entity.Core;
using System.Data.Entity.Migrations;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Web.Script.Serialization;
using System.Web.Services.Protocols;
using EDMS_Scheduler.Web.Models;
using EDMS_Scheduler.Web.GetResourcesFromEDMS;
using Web.UpdateProjectEDMS;
//using Message = Web.Models.Message;
using Web.Infrastructure;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using UpdateProjectSoap = EDMS_Scheduler.Web.UpdateProjectMilan.UpdateProjectSoap;
using System.Threading.Tasks;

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

        public ActionResult WoList(int idProgetto)
        {

            var wos = uow.TimeLines.Where(x => x.idProgetto == idProgetto).Include(x => x.Stato).Include(x => x.Progetto).Include(x => x.Risorsa).Include(x => x.Laboratorio).OrderBy(x => x.StartDate).ToList();



            var response = wos.Select(x => new WOListModel()
            {
                Id = x.idTimeLine,
                startdate = x.StartDate,
                enddate = x.EndDate,
                resource = x.Risorsa != null ? x.Risorsa.Cognome + " " + x.Risorsa.Nome : "N.A.",
                director = x.Progetto.Director,
                status = x.Deleted?"DELETED": x.Stato.Descrizione,
                laboratory = x.Laboratorio.Descrizione

            }).ToList();
            return View(response.ToList());
        }


        

        private bool getEntity(string entityname, string comparision)
        {
            return entityname.ToUpper().Contains(comparision.ToUpper());
        }
        public async Task<bool> UpdateEDMSPrj(int idproject,string Titolo,string NavNumber)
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
            Progetto prj = uow.Progetti.Where(pr => pr.idProgetto == idprj).SingleOrDefault();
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
                            using (EDMSDbContext dbContext = new EDMSDbContext())
                            {
                                using (var transaction = dbContext.Database.BeginTransaction())
                                {
                                    try
                                    {
                                        // Use parameterized query to prevent SQL injection
                                        string sql = "UPDATE EDMS.dbo.progetto SET titolo=@titolo, codice=@codice WHERE idscheduler=@idscheduler";

                                        dbContext.Database.ExecuteSqlCommand(
                                            sql,
                                            new SqlParameter("@titolo", Titolo.Trim()),
                                            new SqlParameter("@codice", WO_Number),
                                            new SqlParameter("@idscheduler", prj.idProgetto)
                                        );

                                        transaction.Commit();
                                        response = true;
                                    }
                                    catch (Exception ex)
                                    {
                                        response = false;
                                        m.color = "Red";
                                        m.message = "ERROR while updating EDMS project - maybe project doesn't exist!";
                                        transaction.Rollback();
                                    }
                                }
                            }


                        }
                        catch (SoapException sex)
                        {
                            Elmah.ErrorLog.GetDefault(System.Web.HttpContext.Current).Log(new Elmah.Error(sex));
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
                    prj.Director = Director;
                    //  prj.TimeLines = TimeLines;
                    prj.ProjectActivities = prjActivities;
                    prj.PaymentLineCode = PaymentLineCode;
                    prj.Is_Closed = IsClosed;
                    prj.idStato = IsClosed?(int)StatusEnum.CLOSED:(int)StatusEnum.CONFIRMED;
                    prj.DisplayName = DisplayName;
                    uow.Progetti.AddOrUpdate(prj);
                    uow.Commit();
                     
                }
                catch (Exception ex)
                {
                    Elmah.ErrorLog.GetDefault(System.Web.HttpContext.Current).Log(new Elmah.Error(ex));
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
            }
            ViewBag.ChangeLog = lvModels;

            return PartialView(prj);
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
            var projects = uow.Progetti;//.Where(p=>p.IsActive);
            var query = from p in projects.OrderBy(p => p.Titolo)
                        select
                            new PrjViewModel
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

                            };
            IEnumerable<PrjViewModel> lista = query.ToList();
            g.prjList = lista;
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
                            select new { Id = p.idProgetto, Description = p.Titolo,Director=p.Director };

            var response = quaryBase.Select(r => new
            {
                Text = r.Description,
                ID = r.Id,
                Director=r.Director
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
                        Elmah.ErrorLog.GetDefault(System.Web.HttpContext.Current).Log(new Elmah.Error(sex));
                       
                    }

                }
                catch (SoapException sex)
                {
                    Elmah.ErrorLog.GetDefault(System.Web.HttpContext.Current).Log(new Elmah.Error(sex));
                    return Json("KO");
                }
                
                uow.Progetti.AddOrUpdate(prj);
                uow.Commit();

                return Json("OK");
            }
            catch (Exception ex)
            {
                Elmah.ErrorLog.GetDefault(System.Web.HttpContext.Current).Log(new Elmah.Error(ex));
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



    }


}
