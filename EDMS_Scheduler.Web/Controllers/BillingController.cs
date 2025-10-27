using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Xml.Serialization;
using EDMS_Scheduler.Infrastructure;

using DayPilot.Web.Mvc;
using DayPilot.Web.Mvc.Data;
using DayPilot.Web.Mvc.Enums.Gantt;
using DayPilot.Web.Mvc.Events.Gantt;
using EDMS_Scheduler.Web.Models;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using EDMS_Scheduler.Web.Infrastructure;

namespace EDMS_Scheduler.Web.Controllers
{
    public class BillingController : Controller
    {
        //
        // GET: /Billing/
        private IEDMSUnitOfWork uow;
        public BillingController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }
        public ActionResult Index()
        {

            //var events = from e in timelines
            return View();
        }
        [HttpPost]

        public ActionResult Index(int month, int year)
        {

            var timelines = uow.TimeLines.Where(t => t.StartDate.Month == month && t.StartDate.Year == year && t.EndDate.Month == month && t.EndDate.Year == year && t.idRisorsa != null).ToList();
            var billinglist = from e in timelines
                              select new BillingModel
                              {
                                  Cognome = uow.Risorse.Where(r => r.idRisorsa == e.idRisorsa).Select(r => r.Cognome).FirstOrDefault(),
                                  Nome = uow.Risorse.Where(r => r.idRisorsa == e.idRisorsa).Select(r => r.Nome).FirstOrDefault(),
                                  Progetto = e.Progetto.Titolo,
                                  DataInizio = e.StartDate,
                                  DataFine = e.EndDate,
                                  // Nturni = e.Continuous ? (e.EndDate - e.StartDate).Hours % 3 == 0 ? (e.EndDate - e.StartDate).Hours / 3 : ((e.EndDate - e.StartDate).Hours / 3) + 1 : (e.EndDate - e.StartDate).Hours / 3
                                  Nturni = e.Continuous ? (e.EndDate - e.StartDate).Hours % 3 == 0 ? 1 : ((e.EndDate - e.StartDate).Hours / 3) + 1 : (e.EndDate - e.StartDate).Hours % 3 == 0 ? 1 : (e.EndDate - e.StartDate).Hours / 3
                              };
            BillingListViewModel billinglistVM = new BillingListViewModel();
            billinglistVM.dataricerca = month + "/" + year;
            billinglistVM.billList = billinglist.AsQueryable();
            //var events = from e in timelines
            //                select new Billing
            return View(billinglistVM);
        }
        [HttpPost]
        public FileResult Excel(int month, int year)
        {
            try
            {
                List<HiringModel> billinglist = new List<HiringModel>();

                //We load the data
                //var timelines = uow.TimeLines.Where(t => t.StartDate.Month == month && t.StartDate.Year == year && t.EndDate.Month == month && t.EndDate.Year == year && t.idRisorsa != null).ToList();
                var timelines =
                    uow.TimeLines.Where(
                        t => t.StartDate.Month == month && t.StartDate.Year == year && !t.Deleted && t.idRisorsa != null)
                        .ToList();

                foreach (var t in timelines.ToList())
                {
                    HiringModel h = new HiringModel();
                    h.Resource =
                        uow.Risorse.Where(r => r.idRisorsa == t.idRisorsa).Select(r => r.Cognome).FirstOrDefault() + " " +
                        uow.Risorse.Where(r => r.idRisorsa == t.idRisorsa).Select(r => r.Nome).FirstOrDefault();
                    h.Project = t.Progetto.Titolo;
                    h.NavisionCode = t.Progetto.WO_Number != null ? t.Progetto.WO_Number : "N/A";
                    h.StartDate = t.StartDate;
                    h.EndDate = t.EndDate;
                    if (t.Continuous)
                    {
                        if ((t.EndDate - t.StartDate).Hours%3 == 0)
                        {
                            h.ShiftsNo = 1;
                        }
                        else
                        {
                            h.ShiftsNo = ((t.EndDate - t.StartDate).Hours/3) + 1;
                        }
                    }
                    else
                    {

                        if ((t.EndDate - t.StartDate).Hours%3 == 0)
                        {
                            h.ShiftsNo = (t.EndDate - t.StartDate).Hours/3 == 0 ? 1 : (t.EndDate - t.StartDate).Hours/3;
                            //h.ShiftsNo = 1;
                        }
                        else
                        {
                            h.ShiftsNo = (t.EndDate - t.StartDate).Hours/3 == 0 ? 1 : (t.EndDate - t.StartDate).Hours/3;
                        }
                    }

                    //h.ShiftsNo = (t.EndDate - t.StartDate).Hours % 3 + 1;
                    h.Room = t.Laboratorio.Descrizione;
                    billinglist.Add(h);
                }
                //GridView gv = new GridView();
                //gv.DataSource = billinglist;
                //gv.DataBind();
                //Response.ClearContent();
                //Response.Buffer = true;
                //string filename = string.Format("Billing_{0}.xls", (month + 1) + "_" + year);
                //Response.AddHeader("content-disposition", "attachment; filename=" + filename);
                //Response.ContentType = "application/ms-excel";
                //Response.Charset = "";
                //StringWriter sw = new StringWriter();
                //HtmlTextWriter htw = new HtmlTextWriter(sw);
                //gv.RenderControl(htw);
                //Response.Output.Write(sw.ToString());
                //Response.Flush();
                //Response.End();

                string[] intestazioni = new string[]
                {
                    "Resource Name",
                    "Navision Code",
                    "Project",
                    "Start Date",
                    "End Date",
                    "Room",
                    "Shifts #",

                };
                using (ExcelPackage pck = new ExcelPackage())
                {
                    ExcelWorksheet ws_fatture = pck.Workbook.Worksheets.Add("Resource Booking");
                    ws_fatture.Cells["A1"].LoadFromCollection(billinglist.ToList(), true);
                    //using (ExcelRange rng = ws_fatture.Cells["A1:F1"])
                    //{
                    //    rng.Style.Font.Bold = true;
                    //    rng.Style.Fill.PatternType = ExcelFillStyle.Solid;                      //Set Pattern for the background to Solid
                    //    rng.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(79, 129, 189));  //Set color to dark blue
                    //    rng.Style.Font.Color.SetColor(Color.FromArgb(9,9,9));
                    //    rng.Style.WrapText = true;
                    //    rng.IsRichText = true;

                    //}
                    //using (ExcelRange rng = ws_fatture.Cells["A1:F1"])
                    //{
                    //    rng.AutoFitColumns(30, 40);
                    //}
                    for (int c = 0; c < intestazioni.Length; c++)
                    {
                        ws_fatture.Cells[1, c + 1].Value = intestazioni[c];
                    }
                    using (ExcelRange rng = ws_fatture.Cells["A1:G1"])
                    {
                        rng.AutoFitColumns(60, 60);
                    }
                    using (ExcelRange rng = ws_fatture.Cells["A1:G1"])
                    {
                        rng.Style.Font.Bold = true;
                        rng.Style.Fill.PatternType = ExcelFillStyle.Solid; //Set Pattern for the background to Solid
                        rng.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(79, 129, 189)); //Set color to dark blue
                        rng.Style.Font.Color.SetColor(Color.White);
                        //   rng.Style.WrapText = true;
                        //     rng.IsRichText = true;

                    }
                    ws_fatture.Column(4).Style.Numberformat.Format = "dd-mm-yyyy hh:mm:ss";
                    ws_fatture.Column(5).Style.Numberformat.Format = "dd-mm-yyyy hh:mm:ss";
                    for (int c = 2; c < ws_fatture.Dimension.End.Row; c++)
                    {
                        if (ws_fatture.Cells[c, 3].Text.ToUpper().Contains("FERIE") || ws_fatture.Cells[c, 3].Text.ToUpper().Contains("ASSENZ"))
                        {
                            continue;
                        }
                        CultureInfo ci = new CultureInfo("IT-it");
                        DateTime dtstart = Convert.ToDateTime(ws_fatture.Cells[c, 4].Text,ci);
                        DateTime dtend = Convert.ToDateTime(ws_fatture.Cells[c, 5].Text,ci);

                        bool colora = false;
                        bool colorawek = false;
                        if (dtend.DayOfWeek == DayOfWeek.Saturday || dtend.DayOfWeek == DayOfWeek.Sunday)
                        {
                            colorawek = true;
                        }
                        if ((dtend.Hour < 14 && dtstart.Hour >= 12) &&!colorawek)
                        {
                            colora = true;
                        }
                        else if (dtend.Hour < 14 )
                        {
                            if (((dtend - dtstart).Minutes / 60) > 3 && !colorawek)
                            {
                                colora = true;
                            }
                        }
                        else if (dtend.Hour > 19 && !colorawek)
                        {
                            colora = true;
                        }
                        else if ((dtend - dtstart).Hours > 3 && dtstart.Hour < 12)
                        {
                            if (Convert.ToInt32(((dtend - dtstart).Hours / 3)) != Convert.ToInt32(ws_fatture.Cells[c, 7].Text))
                            {
                                colora = true;


                            }
                        }
                        if (colorawek)
                        {
                            using (ExcelRange rng = ws_fatture.Cells[c, intestazioni.Length, c, intestazioni.Length])
                            {
                                rng.Style.Font.Bold = true;
                                rng.Style.Fill.PatternType = ExcelFillStyle.Solid; //Set Pattern for the background to Solid
                               if (dtend.DayOfWeek == DayOfWeek.Saturday)
                                {
                               
                                    rng.Style.Fill.BackgroundColor.SetColor(Color.MediumPurple); //Set color to dark blue
                                }
                                else
                                {
                                    rng.Style.Fill.BackgroundColor.SetColor(Color.MediumVioletRed); //Set color to dark blue

                                }
                                rng.Style.Font.Color.SetColor(Color.White);

                            }

                            
                        }
                        if (colora)
                        {


                            using (ExcelRange rng = ws_fatture.Cells[c, intestazioni.Length, c, intestazioni.Length])
                            {
                                rng.Style.Font.Bold = true;
                                rng.Style.Fill.PatternType = ExcelFillStyle.Solid; //Set Pattern for the background to Solid
                                if (dtend.Hour > 18)
                                {
                                    rng.Style.Fill.BackgroundColor.SetColor(Color.Purple); //Set color to dark blue
                                }
                                else
                                {
                                    rng.Style.Fill.BackgroundColor.SetColor(Color.Salmon); //Set color to dark blue

                                }
                                rng.Style.Font.Color.SetColor(Color.White);

                            }
                        }

                    }

                    //Response.Clear();
                    //Response.Expires = -1;
                    //Response.Buffer = true;
                    // Response.ContentType = "application/ms-excel";
                    //string mmstr = "0" + DateTime.Now.Month.ToString();
                    //Response.AddHeader("content-disposition",
                    //    "attachment;  filename=ResourceBooking_" + (month) + "_" + year + ".xls");
                    //Response.AddHeader("content-length",pck.Stream.Length.ToString());
                    //Response.BinaryWrite(pck.GetAsByteArray());
                    //Response.Flush();
                    //Response.Close();
                    string mmstr = "0" + DateTime.Now.Month.ToString();
                    var stream = new MemoryStream();
                    pck.SaveAs(stream);

                    string fileName = "ResourceBooking_" + (month) + "_" + year + ".xlsx";
                    string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

                    stream.Position = 0;
                    return File(stream, contentType, fileName);

                }
               // return RedirectToAction("Index", new {month = month, year = year});
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"{System.Web.HttpContext.Current.Request.Url} {ex.Message}");
            }
            //return RedirectToAction("Index", new { month = month, year = year });
            return null;
        }

        public ActionResult MonthlyBilling()
        {
            //var timelines = uow.TimeLines.Where(t => t.StartDate.Month == month + 1 && t.StartDate.Year == year && t.EndDate.Month == month + 1 && t.EndDate.Year == year && t.idRisorsa != null).ToList();
            //var billinglist = from e in timelines
            //                  select new BillingModel
            //                  {
            //                      Cognome = uow.Risorse.Where(r => r.idRisorsa == e.idRisorsa).Select(r => r.Cognome).FirstOrDefault(),
            //                      Nome = uow.Risorse.Where(r => r.idRisorsa == e.idRisorsa).Select(r => r.Nome).FirstOrDefault(),
            //                      Progetto = e.Progetto.Titolo,
            //                      DataInizio = e.StartDate,
            //                      DataFine = e.EndDate,
            //                      Nturni = e.Continuous ? (e.EndDate - e.StartDate).Hours % 3 == 0 ? (e.EndDate - e.StartDate).Hours / 3 : ((e.EndDate - e.StartDate).Hours / 3) + 1 : (e.EndDate - e.StartDate).Hours / 3
            //                  };
            //BillingListViewModel billinglistVM = new BillingListViewModel();
            //billinglistVM.dataricerca = month + "/" + year;
            //billinglistVM.billList = billinglist.AsQueryable();
            ////var events = from e in timelines
            ////                select new Billing
            return View(new BillingListViewModel());
        }
        [HttpPost]
        public ActionResult MonthlyBilling(int month, int year)
        {
            var timelines = uow.TimeLines.Where(t => t.StartDate.Month == (month) && t.StartDate.Year == year && t.EndDate.Month == (month) && t.EndDate.Year == year && t.idRisorsa != null).OrderBy(t => t.Risorsa.Cognome).GroupBy(t => t.Risorsa.idRisorsa).Select(t => new
            {
                Risorsa = t.ToList().Select(x => x.Risorsa),
                Progetto = t.ToList().Select(x => x.Progetto),
                StartDate = t.ToList().Select(x => x.StartDate),
                EndDate = t.ToList().Select(x => x.EndDate),
                Continuous = t.ToList().Select(x => x.Continuous)


            }).ToList();
            var billinglist = from e in timelines
                              select new BillingModel
                              {
                                  Cognome = e.Risorsa.First().Cognome,
                                  Nome = e.Risorsa.First().Nome,
                                  IdRisorsa = e.Risorsa.First().idRisorsa,
                                  IdProgetto = e.Progetto.First().idProgetto,
                                  DisplayName = e.Risorsa.First().Cognome + " " + e.Risorsa.First().Nome,
                                  Progetto = e.Progetto.First().Titolo,
                                  Turni = getTurni(month + 1, year, e.Risorsa.First().idRisorsa, e.Progetto.First().idProgetto)
                              };
            //{
            //    //Cognome = uow.Risorse.Where(r => r.idRisorsa == e.idRisorsa).Select(r => r.Cognome).FirstOrDefault(),
            //    //Nome = uow.Risorse.Where(r => r.idRisorsa == e.idRisorsa).Select(r => r.Nome).FirstOrDefault(),
            //    //Progetto = e.Progetto.Titolo,
            //    //DataInizio = e.StartDate,
            //    //DataFine = e.EndDate,
            //    //Nturni = e.Continuous ? (e.EndDate - e.StartDate).Hours % 3 == 0 ? (e.EndDate - e.StartDate).Hours / 3 : ((e.EndDate - e.StartDate).Hours / 3) + 1 : (e.EndDate - e.StartDate).Hours / 3
            //};
            BillingListViewModel billinglistVM = new BillingListViewModel();
            billinglistVM.dataricerca = month + "/" + year;
            billinglistVM.billList = billinglist.ToList().AsQueryable();
            //var events = from e in timelines
            //                select new Billing
            return View(billinglistVM);
        }

        private List<TurnoBillingModel> getTurni(int month, int year, int idRisorsa, int idProgetto)
        {
            var ret = uow.TimeLines.Where(
                t => t.idProgetto == idProgetto &&
                    t.StartDate.Month == month && t.StartDate.Year == year && t.EndDate.Month == month &&
                    t.EndDate.Year == year && t.idRisorsa == idRisorsa).ToList().Select(x => new TurnoBillingModel()
                    {
                        inizio = x.StartDate,
                        fine = x.EndDate,
                        turno = null
                    }).ToList();
            return ret;
        }

        private List<TurnoBillingModel> getTurniPrj(int month, int year, int idRisorsa, int idProgetto)
        {
            var ret = uow.TimeLines.Where(
                t => t.idProgetto == idProgetto &&
                    t.StartDate.Month == month && t.StartDate.Year == year && t.EndDate.Month == month &&
                    t.EndDate.Year == year && t.idRisorsa == idRisorsa).OrderBy(x => x.StartDate).ToList().Select(x => new TurnoBillingModel()
                    {
                        inizio = Convert.ToDateTime(x.StartDate.ToShortDateString()),
                        fine = Convert.ToDateTime(x.EndDate.ToShortDateString()),
                        turno = null
                    }).ToList();
            return ret;
        }

        public ActionResult ShowProjects(int Risorsa, int Month, int Year)
        {

            //var timelines =
            //    uow.TimeLines.Where(
            //        t =>
            //           t.idRisorsa == Risorsa &&
            //            t.StartDate.Month == Month  && t.StartDate.Year == Year && t.EndDate.Month == Month  &&
            //            t.EndDate.Year == Year && t.idRisorsa != null).OrderBy(t => t.StartDate).ToList();
            var timelines1 = uow.TimeLines.Where(t => t.StartDate.Month == Month && t.StartDate.Year == Year && t.EndDate.Month == Month && t.EndDate.Year == Year && t.idRisorsa == Risorsa && t.Progetto.Titolo != "FERIE" && t.Progetto.Titolo != "ASSENZA").OrderBy(t => t.Progetto.idProgetto).GroupBy(t => t.Progetto.idProgetto).Select(t => new
            {
                Risorsa = t.ToList().Select(x => x.Risorsa),
                Progetto = t.ToList().Select(x => x.Progetto),
                StartDate = t.ToList().Select(x => x.StartDate),
                EndDate = t.ToList().Select(x => x.EndDate),
                Continuous = t.ToList().Select(x => x.Continuous)


            }).ToList();
            var billinglist = from e in timelines1
                              select new BillingProjectViewModelProjectsData()
                          {
                              idprogetto = e.Progetto.First().idProgetto,
                              idrisorsa = Risorsa,
                              DisplayName = e.Progetto.First().Titolo,
                              //Turni = getTurni(Month, Year, Risorsa,e.Progetto.First().idProgetto )
                              Turni = getTurniPrj(Month, Year, e.Risorsa.First().idRisorsa, e.Progetto.First().idProgetto).OrderBy(x => x.inizio).GroupBy(x => x.inizio).Select(x => new TurnoBillingModel()
                              {
                                  inizio = x.Key,
                                  fine = x.Select(f => f.fine).FirstOrDefault(),
                                  turno = x.Count()
                              }).ToList()
                          };
            //{
            //    //Cognome = uow.Risorse.Where(r => r.idRisorsa == e.idRisorsa).Select(r => r.Cognome).FirstOrDefault(),
            //    //Nome = uow.Risorse.Where(r => r.idRisorsa == e.idRisorsa).Select(r => r.Nome).FirstOrDefault(),
            //    //Progetto = e.Progetto.Titolo,
            //    //DataInizio = e.StartDate,
            //    //DataFine = e.EndDate,
            //    //Nturni = e.Continuous ? (e.EndDate - e.StartDate).Hours % 3 == 0 ? (e.EndDate - e.StartDate).Hours / 3 : ((e.EndDate - e.StartDate).Hours / 3) + 1 : (e.EndDate - e.StartDate).Hours / 3
            //};
            BillingProjectViewModel resultVM = new BillingProjectViewModel();
            var tecnico = uow.Risorse.Where(r => r.idRisorsa == Risorsa).SingleOrDefault();
            resultVM.ResourceDisplayName = tecnico.Cognome + " " + tecnico.Nome;
            resultVM.ProjectsData = billinglist.ToList();
            // var result = billinglist.ToList();
            return PartialView(resultVM);
        }
    }
}
