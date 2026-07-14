using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Web.Infrastructure;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Drawing;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Web.Infrastructure;

namespace EDMS_Scheduler.Web.Areas.Charts.Controllers
{
    public class StudioChartController : Controller
    {
        private IEDMSUnitOfWork uow;
        public StudioChartController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }
        // GET: Charts/StudioChart
        public ActionResult Index()
        {
            return View();
        }
        [HttpPost]
        public JsonResult getgriddata(DateTime from, DateTime to)
        {
            var result = uow.TimeLines.Where(x => !x.Deleted && DbFunctions.TruncateTime(x.StartDate) >= from && DbFunctions.TruncateTime(x.EndDate) <= to).GroupBy(t => t.Laboratorio).Select(x => new
            {


            }).ToList();
            return Json(result);
        }

        public static string ColorToHex(Color color)
        {
            return $"#{color.R:x2}{color.G:x2}{color.B:x2}";
        }

        [HttpPost]
        public JsonResult getstudiokpis(DateTime from, DateTime to)
        {
            //var castingcolor = uow.Stati.Where(x => x.idStato == (int)WOStatusEnum.CASTINGSESSON).FirstOrDefault();
            //var editcolor = uow.Stati.Where(x => x.idStato == (int)WOStatusEnum.EDITSESSION).FirstOrDefault();
            //var melodynecolor = uow.Stati.Where(x => x.idStato == (int)WOStatusEnum.MELODYNESESSION).FirstOrDefault();
            //var mixingcolor = uow.Stati.Where(x => x.idStato == (int)WOStatusEnum.MIXSESSION).FirstOrDefault();
            //var maintenancecolor = uow.Stati.Where(x => x.idStato == (int)WOStatusEnum.MAINTENANCE).FirstOrDefault();
            //var reservationcolor = uow.Stati.Where(x => x.idStato == (int)WOStatusEnum.RESERVATION).FirstOrDefault();
            var servicesforcolor = uow.Service.Select(x => x.Description.ToUpper()).ToList();
            // Dizionario per memorizzare l'associazione tra servizi e colori
            Dictionary<string, Color> serviceColors = new Dictionary<string, Color>();

            // Metodo 1: Associa i colori in base all'indice (se hai meno servizi che colori)
            for (int i = 0; i < servicesforcolor.Count; i++)
            {
                // Usa l'operatore modulo per rimanere entro i limiti della lista colori
                int colorIndex = i % colori.Count;
                serviceColors[servicesforcolor[i]] = colori[colorIndex];
            }
            var labs = uow.Laboratori.Where(l => l.isActive && l.IdParent.HasValue).Select(x => new Labels()
            {
                idstudio = x.idLaboratorio,
                Name = x.Office.Description + " " + x.Descrizione,
                Position = x.Position,
                Service = x.Service.Description
            }).ToList();
            var sessions = uow.TimeLines.Where(x => !x.Deleted && DbFunctions.TruncateTime(x.StartDate) >= from && DbFunctions.TruncateTime(x.EndDate) <= to).Select(x => new
            {
                idstudio = x.idLaboratorio,
                Service = x.Laboratorio.Service.Description,
                bgcolor = "",//serviceColors[x.Laboratorio.Service.Description.ToUpper()],
                Start = x.StartDate,
                End = x.EndDate,
            }).ToList();
            Chartdata resultdata = new Chartdata();
            resultdata.Labels = labs;
            resultdata.DataSet = new List<ChartDataSet>();
            var services = sessions.Select(x => new { Service = x.Service, bgcolor = x.bgcolor }).Distinct().ToList();

            var groupedsessios = sessions.GroupBy(x => x.Service).ToList();
            resultdata.ServicesBgColor = services.Select(x => new Bgcolors()
            {
                BgColor = ColorToHex(serviceColors[x.Service]),
                Service = x.Service
            }).ToList();
            labs.ForEach(x =>
            {
                ChartDataSet cds = new ChartDataSet();
                cds.Label = x.Name;
                cds.values = new List<chartvalues>();

                services.ForEach(ser =>
                {
                    if (groupedsessios.Any(s => s.Key == ser.Service && s.Any(t => t.idstudio == x.idstudio)))
                    {
                        groupedsessios.Where(s => s.Key == ser.Service && s.Any(t => t.idstudio == x.idstudio)).ToList().ForEach(det =>
                        {
                            cds.values.Add(new chartvalues
                            {
                                key = ser.Service,
                                values = det.Where(dd => dd.idstudio == x.idstudio).Sum(val => (val.End - val.Start).TotalHours),
                                backgroundcolor = ser.bgcolor
                            });
                        });
                    }
                    else
                    {
                        cds.values.Add(new chartvalues
                        {
                            key = ser.Service,
                            values = 0,
                            backgroundcolor = ser.bgcolor
                        });
                    }

                });
                resultdata.DataSet.Add(cds);

            });
            resultdata.Labels = labs;
            return Json(resultdata);
        }

        //[HttpPost]
        //public JsonResult getstudiokpisbyoffice(DateTime from, DateTime to)
        //{
        //    // Get all active labs (studios)
        //    var labs = uow.Laboratori.Where(l => l.isActive && l.IdParent.HasValue).Select(x => new OfficeLabels()
        //    {
        //        idstudio = x.idLaboratorio,
        //        Name = x.Descrizione,//x.Office.Description + " " + x.Descrizione,
        //        Position = x.Position,
        //        Service = x.Service.Description,
        //        OfficeId = x.Office.IdOffice,
        //        OfficeName = x.Office.Description
        //    }).ToList();

        //    var sessions = uow.TimeLines.Where(x => DbFunctions.TruncateTime(x.StartDate) >= from && DbFunctions.TruncateTime(x.EndDate) <= to).Select(x => new
        //    {
        //        idstudio = x.idLaboratorio,
        //        Service = x.Laboratorio.Service.Description,
        //        bgcolor = "",
        //        Start = x.StartDate,
        //        End = x.EndDate,
        //        OfficeId = x.Laboratorio.Office.IdOffice,
        //        servicepo=x.Laboratorio.Service.Position,
        //        studioposition=x.Laboratorio.Position
        //    }).ToList();

        //    // Get all offices
        //    var offices = uow.Offices.Select(o => new Office
        //    {
        //        id = o.IdOffice,
        //        name = o.Description,
        //        position=o.Position
        //    }).ToList();

        //    // Set up service colors
        //    var servicesforcolor = uow.Service.Select(x => x.Description.ToUpper()).ToList();
        //    Dictionary<string, Color> serviceColors = new Dictionary<string, Color>();
        //    for (int i = 0; i < servicesforcolor.Count; i++)
        //    {
        //        int colorIndex = i % colori.Count;
        //        serviceColors[servicesforcolor[i]] = colori[colorIndex];
        //    }

        //    // Create result object with data grouped by office
        //    var result = new OfficeChartData();
        //    result.Offices = offices;
        //    result.OfficeData = new List<OfficeDataItem>(); // Inizializza come lista invece di dizionario

        //    // Process each office
        //    foreach (var office in offices.OrderBy(x=>x.position).ToList())
        //    {
        //        var officeId = office.id;
        //        var officeLabels = labs.Where(l => l.OfficeId == officeId).OrderBy(l=>l.Position).ToList();
        //        var officeSessions = sessions.Where(s => s.OfficeId == officeId).OrderBy(x=>x.studioposition).ToList();

        //        OfficeChartdata resultdata = new OfficeChartdata();
        //        resultdata.Labels = officeLabels;
        //        resultdata.DataSet = new List<ChartDataSet>();

        //        var services = officeSessions.Select(x => new { Service = x.Service, bgcolor = x.bgcolor }).Distinct().ToList();
        //        var groupedsessios = officeSessions.GroupBy(x => x.Service).ToList();

        //        resultdata.ServicesBgColor = services.Select(x => new Bgcolors()
        //        {
        //            BgColor = ColorToHex(serviceColors.ContainsKey(x.Service.ToUpper()) ? serviceColors[x.Service.ToUpper()] : Color.Gray),
        //            Service = x.Service
        //        }).ToList();

        //        officeLabels.ForEach(x =>
        //        {
        //            ChartDataSet cds = new ChartDataSet();
        //            cds.Label = x.Name;
        //            cds.values = new List<chartvalues>();

        //            services.ForEach(ser =>
        //            {
        //                if (groupedsessios.Any(s => s.Key == ser.Service && s.Any(t => t.idstudio == x.idstudio)))
        //                {
        //                    groupedsessios.Where(s => s.Key == ser.Service && s.Any(t => t.idstudio == x.idstudio)).ToList().ForEach(det =>
        //                    {
        //                        cds.values.Add(new chartvalues
        //                        {
        //                            key = ser.Service,
        //                            values = det.Where(dd => dd.idstudio == x.idstudio).Sum(val => (val.End - val.Start).TotalHours),
        //                            backgroundcolor = ser.bgcolor
        //                        });
        //                    });
        //                }
        //                else
        //                {
        //                    cds.values.Add(new chartvalues
        //                    {
        //                        key = ser.Service,
        //                        values = 0,
        //                        backgroundcolor = ser.bgcolor
        //                    });
        //                }
        //            });
        //            resultdata.DataSet.Add(cds);
        //        });

        //        // Add office data to result list
        //        result.OfficeData.Add(new OfficeDataItem
        //        {
        //            OfficeId = officeId,
        //            Data = resultdata
        //        });
        //    }

        //    return Json(result);
        //}
       
        public List<Color> colori = new List<Color>
        {
            Color.FromArgb(255, 0, 0),       // Rosso
            Color.FromArgb(0, 128, 0),       // Verde
            Color.FromArgb(0, 0, 255),       // Blu
            Color.FromArgb(255, 165, 0),     // Arancione
            Color.FromArgb(128, 0, 128),     // Viola
            Color.FromArgb(255, 192, 203),   // Rosa
            Color.FromArgb(255, 255, 0),     // Giallo
            Color.FromArgb(0, 255, 255),     // Ciano
            Color.FromArgb(128, 128, 128),   // Grigio
            Color.FromArgb(165, 42, 42),     // Marrone
            Color.FromArgb(0, 128, 128),     // Verde acqua
            Color.FromArgb(0, 0, 128),       // Blu navy
            Color.FromArgb(255, 0, 255),     // Magenta
            Color.FromArgb(192, 192, 192),   // Argento
            Color.FromArgb(128, 0, 0),       // Bordeaux
            Color.FromArgb(128, 128, 0),     // Oliva
            Color.FromArgb(70, 130, 180),    // Blu acciaio
            Color.FromArgb(244, 164, 96),    // Sabbia
            Color.FromArgb(218, 165, 32),    // Oro
            Color.FromArgb(143, 188, 143)    // Verde mare
        };

        [HttpPost]
        public JsonResult getstudiokpisbyoffice(DateTime from, DateTime to)
        {
            // Ottieni TUTTI i servizi in ordine di Position
            var allServices = uow.Service
                .OrderBy(s => s.Position)
                .Select(s => new
                {
                    IdService = s.IdService,
                    Description = s.Description,
                    Position = s.Position
                })
                .ToList();

            // Crea un dictionary per lookup veloce dei servizi per ID
            var serviceById = allServices.ToDictionary(s => s.IdService, s => s);
            var serviceByDescription = allServices.ToDictionary(s => s.Description, s => s);

            // Get all active labs (studios) with correct service position
            var labs = uow.Laboratori
                .Where(l => l.isActive && l.IdParent.HasValue)
                .Select(x => new OfficeLabels()
                {
                    idstudio = x.idLaboratorio,
                    Name = x.Descrizione,
                    Position = x.Position,
                    Service = x.Service.Description,
                    ServiceId = x.IdService.HasValue ? x.IdService.Value :0,  // Aggiungiamo l'ID del servizio
                    OfficeId = x.Office.IdOffice,
                    OfficeName = x.Office.Description,
                    Floor = x.Floor
                })
                .ToList();

            // Imposta la position corretta del servizio per ogni lab
            foreach (var lab in labs)
            {
                if (serviceByDescription.ContainsKey(lab.Service))
                {
                    lab.ServicePosition = serviceByDescription[lab.Service].Position;
                }
            }

            var sessions = uow.TimeLines
                .Where(x => !x.Deleted && DbFunctions.TruncateTime(x.StartDate) >= from && DbFunctions.TruncateTime(x.EndDate) <= to)
                .Select(x => new
                {
                    idstudio = x.idLaboratorio,
                    Service = x.Laboratorio.Service.Description,
                    ServiceId = x.Laboratorio.IdService,
                    bgcolor = "",
                    Start = x.StartDate,
                    End = x.EndDate,
                    OfficeId = x.Laboratorio.Office.IdOffice,
                    studioposition = x.Laboratorio.Position
                })
                .ToList();

            // Get all offices
            var offices = uow.Offices
                .OrderBy(o => o.Position)
                .Select(o => new Office
                {
                    id = o.IdOffice,
                    name = o.Description,
                    position = o.Position
                })
                .ToList();

            // Set up color mapping for ALL services
            Dictionary<string, Color> serviceColors = new Dictionary<string, Color>();
            for (int i = 0; i < allServices.Count; i++)
            {
                int colorIndex = i % colori.Count;
                serviceColors[allServices[i].Description.ToUpper()] = colori[colorIndex];
            }

            // Create result object with data grouped by office
            var result = new OfficeChartData();
            result.Offices = offices;
            result.OfficeData = new List<OfficeDataItem>();

            // Process each office
            foreach (var office in offices)
            {
                var officeId = office.id;

                // Ordina i laboratori per Position all'interno di questo ufficio
                var officeLabels = labs
         .Where(l => l.OfficeId == officeId)
         .OrderBy(l => l.ServicePosition)  // Prima ordina per tipo di servizio
         .ThenBy(l => l.Position)         // Poi per posizione all'interno del servizio
         .ToList();


                var officeSessions = sessions
                    .Where(s => s.OfficeId == officeId)
                    .ToList();

                // Crea oggetto per i dati di questo ufficio
                OfficeChartdata resultdata = new OfficeChartdata();
                resultdata.Labels = officeLabels;
                resultdata.DataSet = new List<ChartDataSet>();

                // Imposta i colori per TUTTI i servizi nell'ordine corretto
                resultdata.ServicesBgColor = allServices
                    .OrderBy(s => s.Position)  // Riordina esplicitamente per Position
                    .Select(service => new Bgcolors
                    {
                        Service = service.Description,
                        BgColor = ColorToHex(serviceColors.ContainsKey(service.Description.ToUpper()) ?
                                serviceColors[service.Description.ToUpper()] : Color.Gray),
                        Position = service.Position  // Usa la Position corretta dal database
                    })
                    .ToList();

                // Prepara i dati per ogni studio
                foreach (var studio in officeLabels)
                {
                    ChartDataSet cds = new ChartDataSet();
                    cds.Label = studio.Name;
                    cds.Position = studio.Position;
                    cds.values = new List<chartvalues>();

                    // Aggiungi valori per TUTTI i servizi, anche quelli non usati
                    foreach (var service in allServices.OrderBy(s => s.Position))
                    {
                        // Calcola le ore per questo servizio e studio
                        double hours = 0;
                        var studioSessions = officeSessions
                            .Where(s => s.Service == service.Description && s.idstudio == studio.idstudio);

                        if (studioSessions.Any())
                        {
                            hours = studioSessions.Sum(s => (s.End - s.Start).TotalHours);
                        }

                        // Aggiungi il valore per questo servizio
                        cds.values.Add(new chartvalues
                        {
                            key = service.Description,
                            values = hours,
                            position = service.Position  // Usa la Position corretta dal database
                        });
                    }

                    resultdata.DataSet.Add(cds);
                }

                // Add office data to result
                result.OfficeData.Add(new OfficeDataItem
                {
                    OfficeId = officeId,
                    Data = resultdata,
                    Position = office.position
                });
            }

            // Log dell'output JSON per debug
            var jsonResult = Json(result, JsonRequestBehavior.AllowGet);
            var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
            var jsonString = serializer.Serialize(result);
            System.Diagnostics.Debug.WriteLine("JSON Output: " + jsonString);

            return jsonResult;
        }
    }
    // Classe di supporto per mantenere le informazioni sul servizio
    public class ServiceInfo
    {
        public string Name { get; set; }
        public int Position { get; set; }
    }
    // Classe esistente - non modificare
    internal class Chartdata
    {
        public List<Labels> Labels { get; set; }
        public List<ChartDataSet> DataSet { get; set; }
        public List<Bgcolors> ServicesBgColor { get; set; }
    }

    // Classe esistente - non modificare
    public class Bgcolors
    {
        public string Service { get; set; }
        public string BgColor { get; set; }
        public int Position { get; set; }
    }
    // Classe esistente - non modificare
    public class ChartDataSet
    {
        public string Label { get; set; }
        public List<chartvalues> values { get; set; }
        public int Position { get; set; }
    }
    // Classe esistente - non modificare
    public class chartvalues
    {
        public string key { get; set; }
        public double values { get; set; }
        public string backgroundcolor { get; set; }
        public int position { get; set; }
    }
    // Classe esistente - non modificare
    public class Labels
    {
        public int idstudio { get; set; }
        public string Name { get; set; }
        public int Position { get; set; }
        public string Service { get; set; }
    }

    // Nuove classi per la vista per ufficio
    public class Office
    {
        public int id { get; set; }
        public string name { get; set; }
        public int position { get; set; }
    }

    public class OfficeChartData
    {
        public List<Office> Offices { get; set; }
        public List<OfficeDataItem> OfficeData { get; set; } // Modificato da Dictionary a List
    }

    public class OfficeDataItem
    {
        public int OfficeId { get; set; }
        public OfficeChartdata Data { get; set; }
        public int Position { get; set; }
    }

    public class OfficeLabels : Labels
    {
        public int OfficeId { get; set; }
        public string OfficeName { get; set; }
        public int ServiceId { get; set; }
        public int ServicePosition { get; set; }
        public int Floor { get; set; }
    }

    public class OfficeChartdata
    {
        public List<OfficeLabels> Labels { get; set; }
        public List<ChartDataSet> DataSet { get; set; }
        public List<Bgcolors> ServicesBgColor { get; set; }
    }
}