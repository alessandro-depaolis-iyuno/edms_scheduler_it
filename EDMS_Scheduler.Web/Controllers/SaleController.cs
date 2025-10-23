using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Web;
using System.Web.Hosting;
using System.Web.Mvc;
using System.Windows.Media.Animation;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;
using EDMS_Scheduler.Web.Controllers;
using EDMS_Scheduler.Web.Infrastructure;
using EDMS_Scheduler.Web.ResourcesForDayRome;
//using Web.EDMS_WS;
using Web.Infrastructure;

namespace EDMS_Scheduler.Web.Controllers
{
    public class SaleController : Controller
    {
        //
        // GET: /Sale/
        private IEDMSUnitOfWork uow;
        public SaleController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }

        public ActionResult Sale(string city = "",string piano="2")
        {
            ViewBag.city = city;
            ViewBag.piano = piano;
            return View();
        }
        public ActionResult Index(string city="castrense",string piano="2")
        {
            ViewBag.city = city;
            ViewBag.piano = piano;
            //int piano = 2;
            //  List<Laboratorio> laboratori = uow.Laboratori.Where(l => l.isActive && l.IsInternal && l.idLaboratorio == idlab).OrderBy(l => l.Position).ToList();
            //            IdOffice Description
            //1   Rome Castrense
            //2   Milan
            //3   Rome Crati
            //4   Rome Nevio
            //5   External Rome
            //6   Other Locations
            //7   External Milan
            Office office = uow.Offices.Where(x => x.Description.ToUpper().Contains(city.ToUpper())).FirstOrDefault();
            DateTime datastart = Convert.ToDateTime(DateTime.Now.ToShortDateString());
            int? idoffice = office != null ? office.IdOffice : (int?)null;
            DateTime datafine = datastart.AddDays(1);
            List<TimeLine> timelines = new List<TimeLine>();
            var query = uow.TimeLines.AsNoTracking().Where(t => t.StartDate >= datastart && t.EndDate <= datafine && t.Stato.Descrizione == "CONFIRMED" && !t.Deleted);
            if (idoffice.HasValue)
            {
                query=query.Where(t => t.Laboratorio.IdOffice == idoffice.Value);
            }
            if (piano != "999")
            {
                var lista = piano.Split(',').Select(int.Parse).ToList();
                query = query.Where(t => lista.Contains(t.Laboratorio.Floor));
            }
            timelines= query.ToList().OrderBy(t => t.Laboratorio.Descrizione).ThenBy(t => t.StartDate).ToList();
           // List <TimeLine> timelines = uow.TimeLines.AsNoTracking().Where(t => t.StartDate >= datastart && t.EndDate <= datafine && t.Stato.Descrizione == "CONFIRMED"
           // && !t.Deleted && (idoffice.HasValue ? t.Laboratorio.IdOffice == idoffice.Value : 1 == 1) &&
           //(piano == 999 ? 1 == 1 : t.Laboratorio.Floor == piano))
           //     .OrderBy(t => t.Laboratorio.Descrizione).ThenBy(t => t.StartDate).ToList();
           

            List<Turno> turni = new List<Turno>();
            turni.Add(new Turno() { inizioconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 0, 30, 0), inizio = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 9, 30, 0), fine = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 13, 30, 0), fineconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 13, 30, 0) });
            turni.Add(new Turno() { inizio = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 13, 30, 0), inizioconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 13, 30, 0), fine = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 16, 30, 0), fineconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 16, 30, 0) });
            turni.Add(new Turno() { inizio = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 16, 30, 0), inizioconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 16, 30, 0), fine = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 19, 30, 0), fineconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 19, 30, 0) });
            turni.Add(new Turno() { inizio = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 19, 30, 0), inizioconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 19, 30, 0), fine = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 22, 30, 0), fineconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 23, 30, 0) });

            ViewBag.NomeSala = string.Empty;// timelines.Where(x => x.idLaboratorio == idlab).Select(x => x.Laboratorio.Descrizione).First();
            ViewBag.Turni = turni;
            CultureInfo ci = new CultureInfo("it-IT");
            ViewBag.Giorno = ci.DateTimeFormat.DayNames[(int)System.DateTime.Now.DayOfWeek];
            //DateTime.Now.ToShortDateString();
            List<int> toremove = new List<int>();
            List<TimeLineViewModel> toadd = new List<TimeLineViewModel>();
            List<Recordreader> result = new List<Recordreader>();
            using (var context = new EDMSDbContext())
            {
                var connection = context.Database.Connection;
                connection.Open();
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = @"select distinct 
                    r.id as idresource,
                --  p.idScheduler,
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
                    p.idScheduler as idscheduler,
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
                    and c.qualifica_enpals like'%assis%'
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

            foreach (TimeLine t in timelines)
            {
                if (t.StartDate > t.EndDate)
                {
                    continue;
                }

                if (turni.Any(tu => tu.inizioconfronto <= t.StartDate && tu.fineconfronto >= t.EndDate))
                {
                    toadd.Add(new TimeLineViewModel()
                    {
                        EndDate = t.EndDate,
                        StartDate = t.StartDate,
                        Continuous = t.Continuous,
                        Laboratorio = t.Laboratorio,
                        Progetto = t.Progetto,
                        Risorsa = t.Risorsa,
                        idProgetto = t.idProgetto,
                        Note = t.Note,
                        Stato = t.Stato,
                        idLaboratorio = t.idLaboratorio,
                        idRisorsa = t.idRisorsa,
                        idStato = t.idStato,
                        idTimeLine = t.idTimeLine,
                        StartDateString = t.StartDate.ToShortDateString(),
                        EndDateString = t.EndDate.ToShortDateString(),
                        SoundEngineer = t.Risorsa != null ? t.Risorsa.Cognome.Trim() + " " + t.Risorsa.Nome.Trim() : "N.A.",
                        Assistant=result.Any(x=>x.idscheduler==t.idProgetto) ? result.Where(x=>x.idscheduler==t.idProgetto).First().name + " " + result.Where(x => x.idscheduler == t.idProgetto).First().lastname:""
                    });
                }
                else if (t.EndDate.Hour - t.StartDate.Hour <= 3)
                {
                    toadd.Add(new TimeLineViewModel()
                    {
                        EndDate = t.EndDate,
                        StartDate = t.StartDate,
                        Continuous = t.Continuous,
                        Laboratorio = t.Laboratorio,
                        Progetto = t.Progetto,
                        Risorsa = t.Risorsa,
                        idProgetto = t.idProgetto,
                        Note = t.Note,
                        Stato = t.Stato,
                        idLaboratorio = t.idLaboratorio,
                        idRisorsa = t.idRisorsa,
                        idStato = t.idStato,
                        idTimeLine = t.idTimeLine,
                        StartDateString = t.StartDate.ToShortDateString(),
                        EndDateString = t.EndDate.ToShortDateString(),
                        SoundEngineer = t.Risorsa != null ? t.Risorsa.Cognome.Trim() + " " + t.Risorsa.Nome.Trim() : "N.A.",
                        Assistant = result.Any(x => x.idscheduler == t.idProgetto) ? result.Where(x => x.idscheduler == t.idProgetto).First().name + " " + result.Where(x => x.idscheduler == t.idProgetto).First().lastname : ""

                    });
                }
                else if (t.EndDate.Hour - t.StartDate.Hour > 3)
                {
                    int ore = t.EndDate.Hour - t.StartDate.Hour;
                    for (int i = 3; i <= ore; i += 3)
                    {
                        DateTime inizio = i == 3 ? t.StartDate : t.StartDate.AddHours(3); ;
                        DateTime fine = i == ore ? inizio.AddHours(i - 3) : inizio.AddHours(3);
                        var check =
                            toadd.Where(
                                x => x.StartDate == inizio && x.EndDate == fine && x.idLaboratorio == t.idLaboratorio)
                                .Count() > 0;
                        if (check)
                        {
                            continue;
                        }
                        toadd.Add(new TimeLineViewModel()
                        {
                            EndDate = fine,
                            StartDate = inizio,
                            Continuous = t.Continuous,
                            Laboratorio = t.Laboratorio,
                            Progetto = t.Progetto,
                            Risorsa = t.Risorsa,
                            idProgetto = t.idProgetto,
                            Note = t.Note,
                            Stato = t.Stato,
                            idLaboratorio = t.idLaboratorio,
                            idRisorsa = t.idRisorsa,
                            idStato = t.idStato,
                            idTimeLine = t.idTimeLine,
                            StartDateString = t.StartDate.ToShortDateString(),
                            EndDateString = t.EndDate.ToShortDateString(),
                            SoundEngineer = t.Risorsa != null ? t.Risorsa.Cognome.Trim() + " " + t.Risorsa.Nome.Trim() : "N.A.",
                        Assistant = result.Any(x => x.idscheduler == t.idProgetto) ? result.Where(x => x.idscheduler == t.idProgetto).First().name + " " + result.Where(x => x.idscheduler == t.idProgetto).First().lastname : ""

                        });
                    }

                    foreach (Turno tt in turni)
                    {
                        //if()
                    }
                }
               
            }
            //    timelines.ToList().RemoveAll(t => toremove.Contains(t.idTimeLine));
            for (int i = 0; i < timelines.Count; i++)
            {
                var exist = toremove.ToList().Where(x => x == timelines[i].idTimeLine).SingleOrDefault();
                if (exist != null || timelines[i].StartDate > timelines[i].EndDate)
                {
                    timelines.RemoveAt(i);
                }
            }
            var sala5 = toadd.Where(x => x.idLaboratorio == 32).ToList();
            var test = sala5.ToList();
            foreach (var th in toadd)
            {
                timelines.Add(th);
            }
            var appoadd = toadd.ToList().OrderBy(t => t.Laboratorio.Descrizione).ThenBy(t => t.StartDate).ToList();
            foreach (TimeLineViewModel tlv in appoadd)
            {

            }
            return View(toadd.ToList().OrderBy(t => t.Laboratorio.Descrizione).ThenBy(t => t.StartDate).ToList());

        }

        public ActionResult Sale1()
        {
            return View();
        }
        public ActionResult Index1()
        {
            int idlab = 22;
            int piano = 1;
            int service=(int) ServiceEnum.ADR;
            //  List<Laboratorio> laboratori = uow.Laboratori.Where(l => l.isActive && l.IsInternal && l.idLaboratorio == idlab).OrderBy(l => l.Position).ToList();

            DateTime datastart = Convert.ToDateTime(DateTime.Now.ToShortDateString());
            DateTime datafine = datastart.AddDays(1);
            List<TimeLine> timelines = uow.TimeLines.Where(t => t.Laboratorio.Floor == piano && t.Laboratorio.IdService==service && t.StartDate >= datastart && t.EndDate <= datafine && t.Stato.Descrizione == "CONFIRMED" && !t.Deleted).Include(t => t.Risorsa).Include(t => t.Laboratorio).OrderBy(t => t.Laboratorio.Descrizione).ThenBy(t => t.StartDate).ToList();//.Include(l=>l.Risorsa).Include(l=>l.Progetto).ToList();

            List<Turno> turni = new List<Turno>();
            turni.Add(new Turno() { inizioconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 0, 30, 0), inizio = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 9, 30, 0), fine = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 13, 30, 0), fineconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 13, 30, 0) });
            turni.Add(new Turno() { inizio = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 13, 30, 0), inizioconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 13, 30, 0), fine = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 16, 30, 0), fineconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 16, 30, 0) });
            turni.Add(new Turno() { inizio = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 16, 30, 0), inizioconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 16, 30, 0), fine = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 19, 30, 0), fineconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 19, 30, 0) });
            turni.Add(new Turno() { inizio = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 19, 30, 0), inizioconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 19, 30, 0), fine = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 22, 30, 0), fineconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 23, 30, 0) });

            ViewBag.NomeSala = string.Empty;// timelines.Where(x => x.idLaboratorio == idlab).Select(x => x.Laboratorio.Descrizione).First();
            ViewBag.Turni = turni;
            CultureInfo ci = new CultureInfo("it-IT");
            ViewBag.Giorno = ci.DateTimeFormat.DayNames[(int)System.DateTime.Now.DayOfWeek];
            //DateTime.Now.ToShortDateString();
            List<int> toremove = new List<int>();
            List<TimeLineViewModel> toadd = new List<TimeLineViewModel>();
            foreach (TimeLine t in timelines)
            {
                if (t.StartDate > t.EndDate)
                {
                    continue;
                }

                if (turni.Any(tu => tu.inizioconfronto <= t.StartDate && tu.fineconfronto >= t.EndDate))
                {
                    toadd.Add(new TimeLineViewModel()
                    {
                        EndDate = t.EndDate,
                        StartDate = t.StartDate,
                        Continuous = t.Continuous,
                        Laboratorio = t.Laboratorio,
                        Progetto = t.Progetto,
                        Risorsa = t.Risorsa,
                        idProgetto = t.idProgetto,
                        Note = t.Note,
                        Stato = t.Stato,
                        idLaboratorio = t.idLaboratorio,
                        idRisorsa = t.idRisorsa,
                        idStato = t.idStato,
                        idTimeLine = t.idTimeLine,
                        StartDateString = t.StartDate.ToShortDateString(),
                        EndDateString = t.EndDate.ToShortDateString(),
                        SoundEngineer = t.Risorsa != null ? t.Risorsa.Cognome.Trim() + " " + t.Risorsa.Nome.Trim() : "N.A."

                    });
                }
                else if (t.EndDate.Hour - t.StartDate.Hour <= 3)
                {
                    toadd.Add(new TimeLineViewModel()
                    {
                        EndDate = t.EndDate,
                        StartDate = t.StartDate,
                        Continuous = t.Continuous,
                        Laboratorio = t.Laboratorio,
                        Progetto = t.Progetto,
                        Risorsa = t.Risorsa,
                        idProgetto = t.idProgetto,
                        Note = t.Note,
                        Stato = t.Stato,
                        idLaboratorio = t.idLaboratorio,
                        idRisorsa = t.idRisorsa,
                        idStato = t.idStato,
                        idTimeLine = t.idTimeLine,
                        StartDateString = t.StartDate.ToShortDateString(),
                        EndDateString = t.EndDate.ToShortDateString(),
                        SoundEngineer = t.Risorsa != null ? t.Risorsa.Cognome.Trim() + " " + t.Risorsa.Nome.Trim() : "N.A."

                    });
                }
                else if (t.EndDate.Hour - t.StartDate.Hour > 3)
                {
                    int ore = t.EndDate.Hour - t.StartDate.Hour;
                    for (int i = 3; i <= ore; i += 3)
                    {
                        DateTime inizio = i == 3 ? t.StartDate : t.StartDate.AddHours(3); ;
                        DateTime fine = i == ore ? inizio.AddHours(i - 3) : inizio.AddHours(3);
                        var check =
                            toadd.Where(
                                x => x.StartDate == inizio && x.EndDate == fine && x.idLaboratorio == t.idLaboratorio)
                                .Count() > 0;
                        if (check)
                        {
                            continue;
                        }
                        toadd.Add(new TimeLineViewModel()
                        {
                            EndDate = fine,
                            StartDate = inizio,
                            Continuous = t.Continuous,
                            Laboratorio = t.Laboratorio,
                            Progetto = t.Progetto,
                            Risorsa = t.Risorsa,
                            idProgetto = t.idProgetto,
                            Note = t.Note,
                            Stato = t.Stato,
                            idLaboratorio = t.idLaboratorio,
                            idRisorsa = t.idRisorsa,
                            idStato = t.idStato,
                            idTimeLine = t.idTimeLine,
                            StartDateString = t.StartDate.ToShortDateString(),
                            EndDateString = t.EndDate.ToShortDateString(),
                            SoundEngineer = t.Risorsa != null ? t.Risorsa.Cognome.Trim() + " " + t.Risorsa.Nome.Trim() : "N.A."

                        });
                    }

                    foreach (Turno tt in turni)
                    {
                        //if()
                    }
                }
                 
            }
            //    timelines.ToList().RemoveAll(t => toremove.Contains(t.idTimeLine));
            for (int i = 0; i < timelines.Count; i++)
            {
                var exist = toremove.ToList().Where(x => x == timelines[i].idTimeLine).SingleOrDefault();
                if (exist != null || timelines[i].StartDate > timelines[i].EndDate)
                {
                    timelines.RemoveAt(i);
                }
            }
            var sala5 = toadd.Where(x => x.idLaboratorio == 32).ToList();
            var test = sala5.ToList();
            foreach (var th in toadd)
            {
                timelines.Add(th);
            }
            var appoadd = toadd.ToList().OrderBy(t => t.Laboratorio.Descrizione).ThenBy(t => t.StartDate).ToList();
            foreach (TimeLineViewModel tlv in appoadd)
            {

            }
            return View(toadd.ToList().OrderBy(t => t.idLaboratorio).ThenBy(t => t.StartDate).ToList());

        }
        public ActionResult Trafic()
        {
            return View();
        }

        
        //
        // GET: /Sale/Details/5

        public ActionResult Details(int id)
        {
            return View();
        }

        //
        // GET: /Sale/Create

        public ActionResult Create()
        {
            return View();
        }

        //
        // POST: /Sale/Create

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
        // GET: /Sale/Edit/5

        public ActionResult Edit(int id)
        {
            return View();
        }

        //
        // POST: /Sale/Edit/5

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
        // GET: /Sale/Delete/5

        public ActionResult Delete(int id)
        {
            return View();
        }

        //
        // POST: /Sale/Delete/5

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


        [HttpPost]
        public ActionResult PartialSala(int volta)
        {
            int idlab = 30;
            int piano = 2;
            //  List<Laboratorio> laboratori = uow.Laboratori.Where(l => l.isActive && l.IsInternal && l.idLaboratorio == idlab).OrderBy(l => l.Position).ToList();

            DateTime datastart = Convert.ToDateTime(DateTime.Now.ToShortDateString());
            DateTime datafine = datastart.AddDays(1);
            List<TimeLine> timelines = uow.TimeLines.Where(t => t.Laboratorio.Floor == piano && t.StartDate >= datastart && t.EndDate <= datafine && t.Stato.Descrizione == "CONFIRMED" && !t.Deleted).OrderBy(t => t.Laboratorio.Descrizione).ThenBy(t => t.StartDate).ToList();//.Include(l=>l.Risorsa).Include(l=>l.Progetto).ToList();

            List<Turno> turni = new List<Turno>();
            turni.Add(new Turno() { inizioconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 0, 30, 0), inizio = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 9, 30, 0), fine = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 13, 30, 0), fineconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 13, 30, 0) });
            turni.Add(new Turno() { inizio = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 13, 30, 0), inizioconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 13, 30, 0), fine = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 16, 30, 0), fineconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 16, 30, 0) });
            turni.Add(new Turno() { inizio = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 16, 30, 0), inizioconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 16, 30, 0), fine = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 19, 30, 0), fineconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 19, 30, 0) });
            turni.Add(new Turno() { inizio = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 19, 30, 0), inizioconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 19, 30, 0), fine = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 22, 30, 0), fineconfronto = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 23, 30, 0) });

            ViewBag.NomeSala = timelines.Where(x => x.idLaboratorio == idlab).Select(x => x.Laboratorio.Descrizione).First();
            ViewBag.Turni = turni;
            List<int> toremove = new List<int>();
            List<TimeLine> toadd = new List<TimeLine>();
            foreach (TimeLine t in timelines)
            {
                foreach (Turno tu in turni)
                {
                    if (t.StartDate >= tu.inizioconfronto && t.EndDate > tu.fineconfronto)
                    {

                        foreach (Turno tu1 in turni)
                        {
                            if (tu1.fineconfronto <= t.EndDate)
                            {
                                toadd.Add(new TimeLine()
                                {
                                    EndDate = tu1.fine,
                                    StartDate = tu1.inizio,
                                    Continuous = t.Continuous,
                                    Laboratorio = t.Laboratorio,
                                    Progetto = t.Progetto,
                                    Risorsa = t.Risorsa,
                                    idProgetto = t.idProgetto,
                                    Note = t.Note,
                                    Stato = t.Stato,
                                    idLaboratorio = t.idLaboratorio,
                                    idRisorsa = t.idRisorsa,
                                    idStato = t.idStato,


                                });
                            }
                        }
                        toremove.Add(t.idTimeLine);
                        break;
                    }
                }


                //if (t.StartDate == turni.First().inizio && t.EndDate > turni.First().fine)
                //{

                //    t.Continuous = true;
                //}
            }
            timelines.RemoveAll(t => toremove.Contains(t.idTimeLine));
            for (int i = 0; i < timelines.Count; i++)
            {
                var exist = toremove.Where(x => x == timelines[i].idTimeLine).SingleOrDefault();
                if (exist != null)
                {
                    timelines.RemoveAt(i);
                }
            }
            foreach (var th in toadd)
            {
                timelines.Add(th);
            }
            ViewBag.timelines = timelines.OrderBy(t => t.Laboratorio.Descrizione).ThenBy(t => t.StartDate).ToList();
            return PartialView(timelines.OrderBy(t => t.Laboratorio.Descrizione).ThenBy(t => t.StartDate).ToList());
        }

        public ActionResult DemoSala()
        {
            //            HostingEnvironment.MapPath("~/Content/ReadyPlayerOneOfficialTrailer.avi");
            ViewBag.trailer = string.Format("{0}://{1}{2}{3}/Trailer/ReadyPlayerOneOfficialTrailer.webm",
              System.Web.HttpContext.Current.Request.Url.Scheme,
              System.Web.HttpContext.Current.Request.Url.Host,
              System.Web.HttpContext.Current.Request.Url.Port == 80 ? string.Empty : ":" + System.Web.HttpContext.Current.Request.Url.Port,
              System.Web.HttpContext.Current.Request.ApplicationPath);
            return View();
        }

        public JsonResult SingleRoom(int idRoom)
        {
            ViewBag.trailer = string.Format("{0}://{1}{2}{3}/Trailer/ReadyPlayerOneOfficialTrailer.webm",
            System.Web.HttpContext.Current.Request.Url.Scheme,
            System.Web.HttpContext.Current.Request.Url.Host,
            System.Web.HttpContext.Current.Request.Url.Port == 80 ? string.Empty : ":" + System.Web.HttpContext.Current.Request.Url.Port,
            System.Web.HttpContext.Current.Request.ApplicationPath);
            //ViewBag.trailer = string.Format("{0}://{1}{2}{3}/Trailer/ReadyPlayerOneOfficialTrailer.webm",
            //System.Web.HttpContext.Current.Request.Url.Scheme,
            //System.Web.HttpContext.Current.Request.Url.Host,
            //System.Web.HttpContext.Current.Request.Url.Port == 80 ? string.Empty : ":" + System.Web.HttpContext.Current.Request.Url.Port,
            //System.Web.HttpContext.Current.Request.ApplicationPath);
            SingleRoomViewModel result = new SingleRoomViewModel();
            ResourcesForDay infos = new ResourcesForDay();
            //Web.Resourcefordaytest.ResourcesForDay infos = new Resourcefordaytest.ResourcesForDay();
            var resultdata = infos.GetData(DateTime.Now);

            var sections = resultdata.Where(x => x.datastart <= DateTime.Now && x.dataend >= DateTime.Now).ToList();

            result.base64img = null;
            int prj = uow.TimeLines.Where(t => !t.Deleted &&
                t.StartDate <= DateTime.Now && t.EndDate >= DateTime.Now
                && t.idLaboratorio == idRoom).Select(t => t.idProgetto).SingleOrDefault();



            List<string> ret_res = new List<string>();

            foreach (var val in sections.Where(x => x.IdPrjScheduler == prj))
            {
                ret_res.Add(string.Format("{0} {1}", val.ResourceSurname, val.ResourceName));
            }
            result.resources = ret_res;
            return Json(result, JsonRequestBehavior.AllowGet);


        }
        [AllowAnonymous]
        public ActionResult GetSingleRoom(int idRoom)
        {
            ViewBag.IdRoom = idRoom;
            ViewBag.Studio = uow.Laboratori.Where(l => l.idLaboratorio == idRoom).Select(l => l.Descrizione).SingleOrDefault().Replace("SDI", "").Trim().ToUpper();
            //var tls = 
            //    uow.Progetti.Where(p => uow.TimeLines.Where(x => x.StartDate.Year == DateTime.Now.Year && x.StartDate.Month == DateTime.Now.Month && x.StartDate.Day == DateTime.Now.Day).Select(x => x.idProgetto).Contains(p.idProgetto)).ToList();
            var all = uow.TimeLines.Include(t => t.Progetto).Where(t => !t.Deleted &&
                                                                        t.StartDate.Year == DateTime.Now.Year &&
                                                                        t.StartDate.Month == DateTime.Now.Month &&
                                                                        t.StartDate.Day == DateTime.Now.Day
                                                                        && t.idLaboratorio == idRoom);
            ViewBag.Tls = uow.TimeLines.Include(t=>t.Progetto).Where(t => !t.Deleted &&
                                                 t.StartDate.Year == DateTime.Now.Year && t.StartDate.Month == DateTime.Now.Month && t.StartDate.Day == DateTime.Now.Day
                                                 && t.idLaboratorio == idRoom).ToList();
            
            
        
            return View();

        }

        [HttpPost]
        public JsonResult getroominfo(int IdRoom)
        {
            SingleRoomViewModel result = new SingleRoomViewModel();
            SingleRoomInfo resultview = new SingleRoomInfo();
            try
            {
               
                ResourcesForDay infos = new ResourcesForDay();
                //  Resourcefordaytest.ResourcesForDay infos = new Resourcefordaytest.ResourcesForDay();
                var resultdata = infos.GetData(DateTime.Now);

                return Json(resultdata);
            }
            catch
            {
                return Json(result);
            }
            
        }
        [AllowAnonymous]
        public ActionResult EffectRoom(int idRoom)
        {
            SingleRoomViewModel result = new SingleRoomViewModel();
            ResourcesForDay infos = new ResourcesForDay();
            //  Resourcefordaytest.ResourcesForDay infos = new Resourcefordaytest.ResourcesForDay();
            List<Turni> turni = uow.Turni.ToList();
            TimeSpan ts= new TimeSpan(DateTime.Now.Hour,DateTime.Now.Minute,DateTime.Now.Second);
            var resultdata = infos.GetData(DateTime.Now);

            var turno = turni.Where(x => x.Start >= ts).FirstOrDefault();
            DateTime dts = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day,turno.Start.Hours,turno.Start.Minutes,0);
            DateTime dte = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, turno.Stop.Hours, turno.Stop.Minutes, 0);

          //  var sections = resultdata.Where(x => x.datastart >=dts && x.dataend <= dte).ToList();

            result.base64img = null;
            int idprj = uow.TimeLines.Where(t => !t.Deleted &&
                t.StartDate <= DateTime.Now && t.EndDate >= DateTime.Now
                && t.idLaboratorio == idRoom).Select(t => t.idProgetto).SingleOrDefault();
            var tl = uow.TimeLines.Where(t => !t.Deleted &&
                                              t.StartDate <= dts && t.EndDate >= dte
                                              && t.idLaboratorio == idRoom);
            Progetto prj = uow.Progetti.Where(p => p.idProgetto == idprj).SingleOrDefault();
            var test = resultdata.Where(x => x.IdPrjScheduler == idprj).ToList();
            var sections = resultdata.Where(x => x.datastart >DateTime.Now && x.dataend <= dte && x.IdPrjScheduler==idprj).ToList();
            SingleRoomInfo resultview = new SingleRoomInfo();

            List<string> ret_res = new List<string>();

            foreach (var val in sections.Where(x => x.IdPrjScheduler == idprj))
            {
                ret_res.Add(string.Format("{0} {1}", val.ResourceSurname, val.ResourceName));
            }
            result.idRoom = idRoom;
            result.resources = ret_res;
            resultview.idRoom = idRoom;
            resultview.Asset =
                uow.Laboratori.Where(l => l.idLaboratorio == idRoom).Select(l => l.Descrizione).SingleOrDefault().Replace("SDI", "").Trim().ToUpper() ; 
            resultview.Title = prj != null ? !string.IsNullOrEmpty(prj.DisplayName) ? prj.DisplayName : prj.Titolo : string.Empty;
            resultview.Director = prj != null ? prj.Director : string.Empty;
            resultview.SoundEngineer = tl.Select(t => t.Risorsa.Cognome + " " + t.Risorsa.Nome).SingleOrDefault();
            resultview.Resources = ret_res;
            ViewBag.orario = turno.Start.ToString() + " - " + turno.Stop.ToString();
            return View(resultview);
        }
        
    }

    public class Turno
    {
        public DateTime inizio;
        public DateTime fine;

        public DateTime fineconfronto;
        public DateTime inizioconfronto;

    }

    public class TimeLineViewModel : TimeLine
    {
        public string StartDateString { get; set; }
        public string EndDateString { get; set; }

        public string SoundEngineer { get; set; }
        public string Assistant { get; set; }
    }



    public class SingleRoomViewModel
    {
        public string base64img
        {
            get;
            set;

        }
        public int idRoom { get; set; }
        public List<string> resources { get; set; }
    }

    public class SingleRoomInfo
    {
        public int idRoom { get; set; }
        public string imgbase64 { get; set; }

        public string Asset { get; set; }

        public string Title { get; set; }

        public string Director { get; set; }

        public string SoundEngineer { get; set; }

        public List<string> Resources { get; set; }
    }
}


