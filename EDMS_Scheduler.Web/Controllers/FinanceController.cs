using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Migrations;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mime;
using System.Reflection;
using System.Text;
using System.Web;
using System.Web.Mvc;
using DayPilot.Web.Mvc.Json;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;
using EDMS_Scheduler.Web.Infrastructure;
using iTextSharp.text.pdf;
using iTextSharp.text.pdf.parser;
using Web.Infrastructure;

using OfficeOpenXml;
using OfficeOpenXml.FormulaParsing.Excel.Functions.Text;
using OfficeOpenXml.Style;
using System.Web.UI.WebControls;
using Newtonsoft.Json;
using Web.KPIInfo;

//using PaymentLine = EDMS_Scheduler.Infrastructure.Migrations.PaymentLine;

namespace EDMS_Scheduler.Web.Controllers
{
    public class FinanceController : Controller
    {
        private IEDMSUnitOfWork uow;
        private Dictionary<string, string> mapping = new Dictionary<string, string>();

        public FinanceController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }
        //
        // GET: /Finance/
        
        public ActionResult Index()
        {
            return View();
        }

        public ActionResult PaymentLinesFromNAV()
        {
            return View();
        }

        [HttpPost]
        public JsonResult UploadFiles()
        {
            List<ResultData> results = new List<ResultData>();
            string navcode = string.Empty;
            string PLCode = string.Empty;
            string customPLCode = string.Empty;
            string currentrow = string.Empty;
            if (Request.Files.Count > 0)
            {
                DateTime datastart = new DateTime(2017, 8, 31);
                HttpFileCollectionBase files = Request.Files;
                for (int i = 0; i < files.Count; i++)
                {

                    HttpPostedFileBase file = files[i];
                    DataTable dt = getDataTableFromExcel(file);
                    var appo = dt.AsEnumerable().ToList().Where(x => x.Field<int>("PID YEAR") >= 2017 || x.Field<int>("Delivery Year") >= 2017);

                    List<object> employeeList = DataTableHelper.DataTableToList<object>(dt);

                    //List<DataRow> list = dt.AsEnumerable().ToList();
                    Progetto prj = new Progetto();
                    try
                    {
                        foreach (DataRow row in dt.Rows)
                        {

                            currentrow = string.Format("#{0}#,#{1}#,#{2}#", row[18].ToString(), row[19].ToString(),
                                row[20].ToString());
                            DateTime data = GetDateTime(row[18].ToString());//Convert.ToDateTime(row[18]);
                            //if (data.Year < 2017)
                            //{
                            //    continue;
                            //}
                            if (GetDateTime(row[18].ToString()) < datastart)
                            {
                                continue;
                            }


                            if (row[28].ToString().Contains("CANCELLED"))
                            {
                                continue;
                            }
                            LogUploadPaymentLine log = new LogUploadPaymentLine();
                            log.ClientManager = row[8].ToString();
                            log.CreationDate = DateTime.Now;
                            log.PID = data;
                            PaymentLine pl = new PaymentLine();
                            navcode = row[3].ToString();
                            customPLCode = row[28].ToString().Contains("#") ? row[28].ToString().Split('#')[1].Split('#')[0] : row[28].ToString();
                            PLCode = row[4].ToString().Contains("#") ? row[4].ToString().Split('#')[1].Split('#')[0] : row[4].ToString();
                            bool iscustomsearchcode = row[28].ToString().Contains("#");
                            string searchcode = row[28].ToString().Contains("#")
                                ? row[28].ToString().Split('#')[1].Split('#')[0]
                                : row[4].ToString();
                            //   if (!uow.Progetti.Any(p => p.WO_Number == navcode && (p.PaymentLineProgressive == customPLCode || p.PaymentLineProgressive == PLCode)))
                            string newscode = string.Format("#{0}#", searchcode);
                            bool isclosed = uow.Progetti.Any(p => p.WO_Number == navcode && p.IsActive && p.Is_Closed);
                            if (isclosed)
                            {
                                continue;
                            }
                            bool findprj = false;
                            findprj = uow.Progetti.Any(p => p.WO_Number == navcode && p.IsActive);

                            if (!findprj)
                            {
                                results.Add(new ResultData()
                                {
                                    codice = row[3].ToString(),
                                    descrizione = string.Format("No Project found for: Code: {0}", navcode, customPLCode, PLCode)
                                });
                                log.NavCode = navcode;
                                log.Message =
                                    string.Format(
                                        "No Project found for: Code: {0}", navcode);
                                log.PlDesc = row[7].ToString();
                                log.PrjDesc = row[6].ToString();
                                log.PLCreated = false;
                                uow.LogUploadPaymentLines.Add(log);
                                continue;
                            }
                            findprj = uow.Progetti.Any(p => p.WO_Number == navcode && (p.PaymentLineCode == searchcode || p.PaymentLineCode == newscode)); ;

                            if (!findprj)
                            {
                                results.Add(new ResultData()
                                {
                                    codice = row[3].ToString(),
                                    descrizione = string.Format("No Project found for: Code: {0},customCode: {1},Code: {2}", navcode, customPLCode, PLCode)
                                });
                                log.NavCode = navcode;
                                log.Message =
                                    string.Format(
                                         "No Project found for: Code: {0},customCode: {1},Code: {2},searchcode={3}",
                                        navcode, customPLCode, PLCode, searchcode);
                                log.PlDesc = row[7].ToString();
                                log.PrjDesc = row[6].ToString();
                                log.PLCreated = false;
                                uow.LogUploadPaymentLines.Add(log);
                            }
                            else
                            {

                                int count = uow.Progetti.Where(p => p.WO_Number == navcode && p.IsActive && (p.PaymentLineCode == searchcode || p.PaymentLineCode == newscode)).Count();



                                if (count > 1)
                                {
                                    results.Add(new ResultData()
                                    {
                                        codice = row[3].ToString(),
                                        descrizione =
                                            string.Format(
                                                "More than 1 Project found for: Code: {0},customCode: {1},searchcode: {2}",

                                                navcode, customPLCode, PLCode)
                                    });
                                    log.NavCode = navcode;
                                    log.Message =
                                        string.Format(
                                            "More than 1 Project found for: Code: {0},customCode: {1},Code: {2},searchcode={3}",
                                            navcode, customPLCode, PLCode, searchcode);
                                    log.PlDesc = row[7].ToString();
                                    log.PrjDesc = row[6].ToString();
                                    log.PLCreated = false;
                                    uow.LogUploadPaymentLines.Add(log);
                                }
                                else
                                {

                                    prj =
                                       uow.Progetti.Where(p => p.WO_Number == navcode && p.IsActive && (p.PaymentLineCode == searchcode || p.PaymentLineCode == newscode)).SingleOrDefault();
                                    string progressive = row[4].ToString().Trim();
                                    PaymentLine pline =
                                        uow.PaymentLines.Where(p => p.NavisionCode == navcode && (p.Progressive == searchcode || p.Progressive == newscode || p.Progressive == progressive))
                                            .FirstOrDefault();
                                    if (pline != null)
                                    {
                                        pline.AddingDate = row[20] != null && !string.IsNullOrEmpty(row[20].ToString()) ? GetDateTime(row[20].ToString()) : (DateTime?)null;
                                        pline.Amount = row[12] != null ? Convert.ToDecimal(row[12]) : decimal.MinValue;
                                        pline.CreationDate = DateTime.Now;
                                        pline.Description = row[7].ToString();
                                        pline.IdProject = prj.idProgetto;
                                        pline.NavisionCode = row[3].ToString();
                                        pline.PaymentType = row[11].ToString();
                                        CultureInfo cul = new CultureInfo("en-US");


                                        pline.PlanningAddDate = row[20] != null && !string.IsNullOrEmpty(row[20].ToString()) ? GetDateTime(row[20].ToString()) : (DateTime?)null;
                                        pline.PlanningInvoiceDate = row[18] != null && !string.IsNullOrEmpty(row[18].ToString()) ? GetDateTime(row[18].ToString()) : (DateTime?)null;
                                        pline.PlanningDDate = row[19] != null && !string.IsNullOrEmpty(row[19].ToString()) ? GetDateTime(row[19].ToString()) : (DateTime?)null;
                                        pline.Posted = row[17] != null && !string.IsNullOrEmpty(row[17].ToString())
                                            ? row[17].ToString() == "NO" ? false : true
                                            : false;
                                        pline.PostedAmount = row[12] != null ? Convert.ToDecimal(row[12]) : decimal.MinValue;
                                        pline.Progressive = row[4].ToString();
                                        pline.EDMSProgressive = searchcode;
                                        pline.ProjectManager = row[8].ToString();
                                        pline.RTI = row[15] != null && !string.IsNullOrEmpty(row[15].ToString())
                                            ? row[15].ToString() == "NO" ? false : true
                                            : false;
                                        pline.Reference = row[27].ToString();
                                        pline.Status = row[26].ToString();
                                        pline.Supplier = row[1].ToString();
                                        pline.Customer = row[30].ToString();
                                        results.Add(new ResultData()
                                        {
                                            codice = string.Format("{0} {1} {2} {3}", row[3].ToString(), row[4].ToString(), row[6].ToString(), row[7].ToString()),
                                            descrizione = string.Format("Paymentline updated for: Code: {0},cusotmCode: {1},Code: {2}", navcode, customPLCode, PLCode)
                                        });
                                        uow.PaymentLines.AddOrUpdate(pline);
                                        log.NavCode = navcode;
                                        log.Message =
                                            string.Format(
                                                "Paymentline updated for: Code: {0},customCode: {1},Code: {2},searchcode:{3}",
                                                navcode, customPLCode, PLCode, searchcode);
                                        log.PlDesc = row[7].ToString();
                                        log.PrjDesc = row[6].ToString();
                                        log.PLCreated = true;
                                        uow.LogUploadPaymentLines.Add(log);
                                        uow.Commit();
                                    }
                                    else
                                    {

                                        pl.AddingDate = row[20] != null && !string.IsNullOrEmpty(row[20].ToString()) ? GetDateTime(row[20].ToString()) : (DateTime?)null;
                                        pl.Amount = row[12] != null ? Convert.ToDecimal(row[12]) : decimal.MinValue;
                                        pl.CreationDate = DateTime.Now;
                                        pl.Description = row[7].ToString();
                                        pl.IdProject = prj.idProgetto;
                                        pl.NavisionCode = row[3].ToString();
                                        pl.PaymentType = row[11].ToString();
                                        pl.PlanningAddDate = row[20] != null && !string.IsNullOrEmpty(row[20].ToString()) ? GetDateTime(row[20].ToString()) : (DateTime?)null;
                                        pl.PlanningInvoiceDate = row[18] != null && !string.IsNullOrEmpty(row[18].ToString()) ? GetDateTime(row[18].ToString()) : (DateTime?)null;
                                        pl.PlanningDDate = row[19] != null && !string.IsNullOrEmpty(row[19].ToString()) ? GetDateTime(row[19].ToString()) : (DateTime?)null;
                                        pl.Posted = row[17] != null && !string.IsNullOrEmpty(row[17].ToString())
                                            ? row[17].ToString() == "NO" ? false : true
                                            : false;
                                        pl.PostedAmount = row[12] != null ? Convert.ToDecimal(row[12]) : decimal.MinValue;
                                        pl.Progressive = row[4].ToString();
                                        pl.EDMSProgressive = searchcode;
                                        pl.ProjectManager = row[8].ToString();
                                        pl.RTI = row[15] != null && !string.IsNullOrEmpty(row[15].ToString())
                                            ? row[15].ToString() == "NO" ? false : true
                                            : false;
                                        pl.Reference = row[27].ToString();
                                        pl.Status = row[26].ToString();
                                        pl.Supplier = row[1].ToString();
                                        pl.Customer = row[30].ToString();

                                        results.Add(new ResultData()
                                        {
                                            codice = string.Format("{0} {1} {2} {3}", row[3].ToString(), row[4].ToString(), row[6].ToString(), row[7].ToString()),
                                            descrizione = string.Format("Paymentline created for: Code: {0},customCode: {1},Code: {2}", navcode, customPLCode, PLCode)
                                        });
                                        uow.PaymentLines.AddOrUpdate(pl);
                                        log.NavCode = navcode;
                                        log.Message =
                                            string.Format(
                                                "Paymentline created for: Code: {0},customCode: {1},Code: {2},searchcode={3}",
                                                navcode, customPLCode, PLCode, searchcode);
                                        log.PlDesc = row[7].ToString();
                                        log.PrjDesc = row[6].ToString();
                                        log.PLCreated = true;
                                        uow.LogUploadPaymentLines.Add(log);
                                        uow.Commit();
                                    }



                                }


                            }

                        }
                        uow.Commit();
                        DateTime dtime = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 0, 0, 0);
                        DateTime dtend = dtime.AddHours(23);

                        var prj_pllist =
                            uow.PaymentLines.Where(
                                pl => pl.CreationDate >= dtime && pl.CreationDate <= dtend && pl.IdProject.HasValue)
                                .GroupBy(pl => pl.IdProject)
                                .Select(g => new
                                {
                                    // Project = uow.Progetti.Include(p=>p.Paymentlines).Where(p=>p.idProgetto==g.Key),
                                    IdProject = g.Key,
                                    //   Plines = g.ToList()

                                }).ToList();
                        List<Progetto> Prjlist = new List<Progetto>();
                        foreach (var pr in prj_pllist)
                        {
                            Progetto p = uow.Progetti.Include(p1 => p1.Paymentlines)
                                .Where(p1 => p1.idProgetto == pr.IdProject).SingleOrDefault();
                            bool is_notposted = p.Paymentlines.All(p2 => p2.Posted == false);
                            bool isallposted = p.Paymentlines.All(p2 => p2.Posted);
                            if (isallposted)
                            {
                                foreach (TimeLine tl in p.TimeLines)
                                {

                                    tl.idStato = (int)StatusEnum.CLOSED;

                                    uow.TimeLines.AddOrUpdate(tl);

                                }
                                p.idStato = (int)StatusEnum.CLOSED;
                                p.Is_Closed = true;
                                uow.Progetti.AddOrUpdate(p);
                            }
                            //if (!is_notposted)
                            //{
                            //    foreach (TimeLine tl in p.TimeLines)
                            //    {

                            //        tl.idStato = (int)StatusEnum.CLOSED;
                            //        uow.TimeLines.AddOrUpdate(tl);

                            //    }
                            //    p.idStato = (int)StatusEnum.CLOSED;
                            //    uow.Progetti.AddOrUpdate(p);
                            //}
                            //else
                            //{
                            //    //foreach (TimeLine tl in p.TimeLines)
                            //    //{
                            //    //    tl.idStato = (int)StatusEnum.;
                            //    //    uow.TimeLines.AddOrUpdate(tl);

                            //    //}
                            //}


                        }

                        //foreach (var prjl in prj_pllist)
                        //{
                        //    Progetto pr = prjl.Project.SingleOrDefault();
                        //    bool is_completed = pr.Paymentlines.Any(p => p.Posted == false);
                        //    if (is_completed)
                        //    {
                        //        foreach (TimeLine tl in pr.TimeLines)
                        //        {
                        //            tl.idStato = (int)StatusEnum.PAYED;
                        //            uow.TimeLines.AddOrUpdate(tl);

                        //        }

                        //    }

                        //}
                        uow.Commit();
                    }
                    catch (Exception ex)
                    {
                        results.Add(new ResultData()
                        {
                            codice = navcode,
                            descrizione = ex.Message + " " + ex.StackTrace + " " + currentrow

                        });
                        Logger.Instance.Error($"{System.Web.HttpContext.Current.Request.Url} {ex.Message}");
                    }

                }
            }
            return Json(results);
        }

        public DataTable getDataTableFromExcel(HttpPostedFileBase file)
        {
            try
            {


                using (var excel = new ExcelPackage(file.InputStream))
                {
                    var tbl = new DataTable();

                    var ws = excel.Workbook.Worksheets.Where(w => w.Name == "REPORT").SingleOrDefault();//.Last();
                    var hasHeader = true;  // adjust accordingly
                    // add DataColumns to DataTable
                    //   foreach (var firstRowCell in ws.Cells[4, 4, 4, ws.Dimension.End.Column - 1])
                    foreach (var firstRowCell in ws.Cells[4, 1, 4, ws.Dimension.End.Column - 1])
                        tbl.Columns.Add(hasHeader ? firstRowCell.Text
                            : String.Format("Column {0}", firstRowCell.Start.Column));

                    // add DataRows to DataTable
                    int startRow = hasHeader ? 5 : 1;
                    //ws.Dimension.End.Row
                    for (int rowNum = startRow; rowNum <= ws.Dimension.End.Row; rowNum++)
                    {
                        var wsRow = ws.Cells[rowNum, 1, rowNum, ws.Dimension.End.Column - 1];
                        DataRow row = tbl.Rows.Add();
                        int ccount = 4;
                        foreach (var cell in wsRow)
                        {
                            try
                            {

                                row[cell.Start.Column - 1] = cell.Text;
                                // tbl.Rows.Add(row);
                            }
                            catch (Exception ex)
                            {
                                continue;
                            }
                        }
                    }

                    return tbl;

                }
            }
            catch (Exception ex)
            {

                Logger.Instance.Error($"{System.Web.HttpContext.Current.Request.Url} {ex.Message}");
                return null;
            }
        }

        public FileResult createxlsmassiveload(List<ResultData> resdata)
        {
            // List<LogUploadPaymentLine> list = uow.LogUploadPaymentLines.ToList();
            using (ExcelPackage pck = new ExcelPackage())
            {
                ExcelWorksheet ws = pck.Workbook.Worksheets.Add("Accounts");
                ws.Cells["A1"].LoadFromCollection(resdata, true);
                using (ExcelRange rng = ws.Cells["A1:K1"])
                {
                    rng.Style.Font.Bold = true;
                    rng.Style.Fill.PatternType = ExcelFillStyle.Solid; //Set Pattern for the background to Solid
                    rng.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(79, 129, 189)); //Set color to dark blue
                    rng.Style.Font.Color.SetColor(Color.White);

                }
                // Load your collection "accounts"


                Byte[] fileBytes = pck.GetAsByteArray();
                // Response.Clear();
                //Response.Buffer = true;

                string filename = string.Format("LogUpladPaymentLines_{0}.xls", DateTime.Now.ToShortDateString().Replace("/", "_"));
                base.Response.AddHeader("content-disposition", "attachment;filename=" + filename);
                base.Response.Charset = "";
                base.Response.ContentType = "application/vnd.ms-excel";
                StringWriter writer = new StringWriter();
                base.Response.BinaryWrite(fileBytes);
                base.Response.End();
                //foreach (var log in list)
                //{
                //    uow.LogUploadPaymentLines.Remove(log);


                //}
                // uow.Commit();
                return File(fileBytes, System.Net.Mime.MediaTypeNames.Application.Octet, filename);

                return null;
            }



        }

        public ActionResult PaymentLinesLog()
        {
            var logyears = uow.LogUploadPaymentLines.GroupBy(p => p.CreationDate.Year).Select(g => g.Key).ToList();
            var logmonths = uow.LogUploadPaymentLines.GroupBy(p => p.CreationDate.Month).Select(g => g.Key).ToList();
            var logdays = uow.LogUploadPaymentLines.GroupBy(p => p.CreationDate.Day).Select(g => g.Key).ToList();

            ViewBag.Years = new SelectList(logyears);
            //SelectList months = new SelectList();
            //ViewBag.Months = new SelectList(){};//new SelectList(logmonths);
            //ViewBag.Days = new SelectList(logdays);
            //var test1 = uow.LogUploadPaymentLines.GroupBy(p => p.CreationDate).Select(g => g.Key).ToList();
            //ViewBag.Dates = uow.LogUploadPaymentLines.GroupBy(p => p.).Select(g => g.Key).ToList();
            Models.PaymentLinesLogVM vm = new Models.PaymentLinesLogVM();
            if (Request.QueryString.AllKeys.Count() > 0)
            {

                DateTime dtstart = Convert.ToDateTime(Session["searchData"]);
                DateTime dtend = dtstart.AddHours(23);
                var test = uow.LogUploadPaymentLines.Where(l => l.CreationDate >= dtstart && l.CreationDate <= dtend).ToList();
                vm.LogUploadPaymentLines = test;

            }
            vm.toexcel = false;
            return View(vm);
        }

        public JsonResult getmonths(int year)
        {
            var result = uow.LogUploadPaymentLines.Where(x => x.CreationDate.Year == year).GroupBy(p => p.CreationDate.Month).Select(g => g.Key).ToList();
            List<SelectListItem> res = result.Select(x => new SelectListItem() { Text = x.ToString(), Value = x.ToString() }).ToList();
            return Json(res);
        }
        public JsonResult getdays(int year, int month)
        {
            var result = uow.LogUploadPaymentLines.Where(x => x.CreationDate.Year == year && x.CreationDate.Month == month).GroupBy(p => p.CreationDate.Day).Select(g => g.Key).ToList();
            List<SelectListItem> res = result.Select(x => new SelectListItem() { Text = x.ToString(), Value = x.ToString() }).ToList();
            return Json(res);
        }
        [HttpPost]
        public ActionResult PaymentLinesLog(string Day, string Month, string Year)
        {
            var logyears = uow.LogUploadPaymentLines.GroupBy(p => p.CreationDate.Year).Select(g => g.Key).ToList();
            var logmonths = uow.LogUploadPaymentLines.GroupBy(p => p.CreationDate.Month).Select(g => g.Key).ToList();
            var logdays = uow.LogUploadPaymentLines.GroupBy(p => p.CreationDate.Day).Select(g => g.Key).ToList();

            ViewBag.Years = new SelectList(logyears, Year);
            ViewBag.Months = new SelectList(logmonths, Month);
            ViewBag.Days = new SelectList(logdays, Day);
            Models.PaymentLinesLogVM vm = new Models.PaymentLinesLogVM();

            DateTime dtstart = new DateTime(Convert.ToInt32(Year), Convert.ToInt32(Month), Convert.ToInt32(Day));
            DateTime dtend = dtstart.AddHours(23);
            vm.searchdata = dtstart;
            Session["searchData"] = dtstart;
            vm.toexcel = Request.Form["toexcel"] != null ? Convert.ToBoolean(Request.Form["toexcel"]) : false;
            if (vm.toexcel)
            {
                string[] intestazioni = new string[]{
                    "Id",
                    "Creation Date",
                    "Navision Code",
                    "Project",
                    "Payment line Description",
                    "Message",
                    "Status",
                    "Client Manager"
                    
                };

                vm.toexcel = false;

                var List = uow.LogUploadPaymentLines.Where(l => l.CreationDate >= dtstart && l.CreationDate <= dtend).Select(x => new
                {
                    Id = x.idLogUploadPaymentLine,
                    CreationDate = x.CreationDate,
                    NavCode = x.NavCode,
                    PrjDesc = x.PrjDesc,
                    PlDesc = x.PlDesc,
                    Message = x.Message,
                    PLCreated = x.PLCreated,
                    ClientManager = x.ClientManager

                }).ToList();

                using (ExcelPackage pck = new ExcelPackage())
                {
                    ExcelWorksheet ws = pck.Workbook.Worksheets.Add("Payment Line Log");
                    ws.Cells["A1"].LoadFromCollection(List, true);
                    for (int c = 0; c < intestazioni.Length; c++)
                    {
                        ws.Cells[1, c + 1].Value = intestazioni[c];
                    }
                    using (ExcelRange rng = ws.Cells["A1:I1"])
                    {
                        rng.Style.Font.Bold = true;
                        rng.Style.Fill.PatternType = ExcelFillStyle.Solid;                      //Set Pattern for the background to Solid
                        rng.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(79, 129, 189));  //Set color to dark blue
                        rng.Style.Font.Color.SetColor(Color.White);
                        //   rng.Style.WrapText = true;
                        //     rng.IsRichText = true;

                    }
                    //ws.Column(2).Style.Numberformat.Format = "dd-mm-yyyy";
                    //Response.Clear();
                    //Response.Expires = -1;
                    //Response.Buffer = true;
                    //Response.ContentType = "application/ms-excel";
                    //string mmstr = "0" + dtstart.Month.ToString();
                    //Response.AddHeader("content-disposition", "attachment;  filename=PaymentLineLog_" + dtstart.ToShortDateString().Replace("/", "_") + ".xlsx");
                    //Response.AddHeader("content-length", pck.Stream.Length.ToString());
                    //Response.BinaryWrite(pck.GetAsByteArray());
                    //Response.Flush();
                    //Response.Close();
                    //return View(vm);
                    var stream = new MemoryStream();
                    pck.SaveAs(stream);

                    string fileName = "PaymentLineLog_" + dtstart.ToShortDateString().Replace("/", "_") + ".xlsx";
                    string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

                    stream.Position = 0;
                    return File(stream, contentType, fileName);
                   

                }
            }
            var test = uow.LogUploadPaymentLines.Where(l => l.CreationDate >= dtstart && l.CreationDate <= dtend).ToList();
            vm.LogUploadPaymentLines = test;

            return View(vm);
        }

        public ActionResult PaymentLogGrid(string Day, string Month, string Year)
        {
            Models.PaymentLinesLogVM vm = new Models.PaymentLinesLogVM();
            DateTime dtstart = new DateTime(Convert.ToInt32(Year), Convert.ToInt32(Month), Convert.ToInt32(Day));
            DateTime dtend = dtstart.AddHours(23);
            var test = uow.LogUploadPaymentLines.Where(l => l.CreationDate >= dtstart && l.CreationDate <= dtend).ToList();
            vm.LogUploadPaymentLines = test;
            return PartialView(vm);
        }
        [HttpPost]
        public ActionResult LogToExcel()
        {
            string[] intestazioni = new string[]{
                    "Navision Code",
                    "Project",
                    "Payment line Description",
                    "Message",
                    "Status"
                    
                    
                };



            DateTime dtstart = Convert.ToDateTime(Session["searchData"]);
            DateTime dtend = dtstart.AddHours(23);
            var List = uow.LogUploadPaymentLines.Where(l => l.CreationDate >= dtstart && l.CreationDate <= dtend).ToList();

            using (ExcelPackage pck = new ExcelPackage())
            {
                ExcelWorksheet ws = pck.Workbook.Worksheets.Add("Payment Line Log");
                ws.Cells["A1"].LoadFromCollection(List, true);
                for (int c = 0; c < intestazioni.Length; c++)
                {
                    ws.Cells[1, c + 1].Value = intestazioni[c];
                }
                using (ExcelRange rng = ws.Cells["A1:E1"])
                {
                    rng.Style.Font.Bold = true;
                    rng.Style.Fill.PatternType = ExcelFillStyle.Solid;                      //Set Pattern for the background to Solid
                    rng.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(79, 129, 189));  //Set color to dark blue
                    rng.Style.Font.Color.SetColor(Color.White);
                    //   rng.Style.WrapText = true;
                    //     rng.IsRichText = true;

                }
                //Response.Clear();
                //Response.Expires = -1;
                //Response.Buffer = true;
                //Response.ContentType = "application/ms-excel";
                //string mmstr = "0" + dtstart.Month.ToString();
                //Response.AddHeader("content-disposition", "attachment;  filename=PaymentLineLog_" + dtstart.ToShortDateString().Replace("/", "_") + ".xlsx");
                //Response.AddHeader("content-length", pck.Stream.Length.ToString());
                //Response.BinaryWrite(pck.GetAsByteArray());
                //Response.Flush();
                //Response.Close();
                string mmstr = "0" + DateTime.Now.Month.ToString();
                var stream = new MemoryStream();
                pck.SaveAs(stream);

                string fileName = "PaymentLineLog_" + dtstart.ToShortDateString().Replace("/", "_") + ".xlsx";
                string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

                stream.Position = 0;
                return File(stream, contentType, fileName);
            }
            return RedirectToAction("PaymentLinesLog", new { month = dtstart.Month, year = dtstart.Year });
        }

        public DateTime GetDateTime(string input)
        {
            CultureInfo ci = new CultureInfo("it-IT");
            DateTime result = new DateTime();
            if (!DateTime.TryParse(input, out result))
            {
                result = Convert.ToDateTime(new DateTime(Convert.ToInt32(input.Split('/')[2]), Convert.ToInt32(input.Split('/')[1]), Convert.ToInt32(input.Split('/')[0])), ci);
                //if (input.Split('/').Count() > 0 && input.Split('/')[2].Length == 4)
                //{
                //    result = new DateTime(Convert.ToInt32(input.Split('/')[2]), Convert.ToInt32(input.Split('/')[1]),
                //        Convert.ToInt32(input.Split('/')[0]));
                //}
                //else
                //{
                //    result = new DateTime(Convert.ToInt32(input.Split('/')[2]), Convert.ToInt32(input.Split('/')[0]),Convert.ToInt32(input.Split('/')[1]));
                //}
            }
            else
            {
                result = Convert.ToDateTime(input, ci);
            }
            return result;
        }


        public ActionResult ProjectFinancialReport()
        {

            List<FinancialReportDTO> result = new List<FinancialReportDTO>();
            
            //var prjs = uow.Progetti.Include(p => p.TimeLines)
            //        .Where(p => p.IsActive && p.CreationDate != null && p.CreationDate.Value.Year > 2016).ToList();
            DateTime dt = new DateTime(2016,5,30);
            var financials = uow.Progetti.Include(p => p.TimeLines).Include(p => p.Paymentlines)
                    .Where(p => p.IsActive && p.CreationDate != null && p.CreationDate>dt).ToList().Select(pr => new FinancialReportDTO()
                    {
                        Amount = pr.Paymentlines.Sum(pl => pl.Amount),
                        NavCode = pr.WO_Number,
                        Customer = pr.Cliente.DescrizioneCliente,
                        prjcreationdate=pr.CreationDate,
                        Title = pr.Titolo,
                        Idprj = pr.idProgetto,
                        Services = pr.TimeLines.Where(t => t.Laboratorio.IdService > 0).GroupBy(x => x.Laboratorio.Service).Select(x => x.Key).ToList().Select(s => new Service()
                        {
                            ServiceAmount = 0,
                            ServiceDescription = s.Description

                        }).ToList(),
                        User = pr.UserCreation!=null? pr.UserCreation.Cognome + " " + pr.UserCreation.Nome:"",
                        Status = pr.idStato.HasValue? ((StatusEnum)pr.idStato).ToString() : "" //pr.Paymentlines.All(pl => pl.Posted) ? "CLOSED" : pr.Paymentlines.Where(pl => pl.Posted).Count() != pr.Paymentlines.Count() ? "Open" : "OPEN"
                        
                    }).ToList();

            KPIInfoSoapClient kpiInfo = new KPIInfoSoapClient();
            ArrayOfString ids = new ArrayOfString();
            foreach (var item in financials.GroupBy(f=>f.Idprj))
            {
                ids.Add(item.Key.ToString());
            }
         
            var kpiInforesult = kpiInfo.GetKPIInfo(ids);
            foreach (var item in financials)
            {
                item.EDMSCost = kpiInforesult.Where(k => k.IdScheduler == item.Idprj).Sum(k=>k.DubberAmount) != null ? kpiInforesult.Where(k => k.IdScheduler == item.Idprj).Sum(k=>k.DubberAmount):0;
                item.EDMSCost += item.EDMSCost != null ? item.EDMSCost.Value*0.245M : 0;
            }
            //            foreach (Progetto p in uow.Progetti.Include(p => p.TimeLines).Where(p => p.IsActive && p.TimeLines.Any(x => x.StartDate.Year > 2016)).ToList())
            //foreach (Progetto p in prjs)
            //{
            //    FinancialReportDTO f = new FinancialReportDTO();

            //    f.NavCode = p.WO_Number;
            //    f.Customer = p.Cliente.DescrizioneCliente;
            //    f.Title = p.Titolo;
            //    f.Idprj = p.idProgetto;
            //    var services =
            //        p.TimeLines.Where(t => t.Laboratorio.IdService > 0)
            //            .GroupBy(x => x.Laboratorio.Service)
            //            .Select(x => x.Key)
            //            .ToList();
            //    f.Services = new List<Service>();
            //    foreach (var s in services)
            //    {
            //        f.Services.Add(new Service() { ServiceAmount = 0, ServiceDescription = s.Description });

            //    }
            //    f.Amount = uow.PaymentLines.Where(pl => pl.IdProject == p.idProgetto).Count() > 0 ? uow.PaymentLines.Where(pl => pl.IdProject == p.idProgetto).Sum(pl => pl.Amount) : 0;
            //    f.Status = uow.PaymentLines.All(pl => pl.IdProject == p.idProgetto && pl.Posted) ? "Closed" 
            //        : uow.PaymentLines.Where(pl => pl.IdProject == p.idProgetto && pl.Posted).Count() != uow.PaymentLines.Where(pl => pl.IdProject == p.idProgetto).Count() ? "Open" : "";

            //    //f.Status = p.TimeLines.Select(t=>t.idStato).Any()
            //    result.Add(f);
            //}
            var uuu = financials.Where(f => f.EDMSCost != null).ToList();

            return View(financials);
        }

        public ActionResult PLListAll()
        {
            CultureInfo ci = new CultureInfo("it-IT");
            var wos = uow.PaymentLines.ToList();



            var response = wos.Select(x => new PLListModel()
            {
                Posted = Convert.ToBoolean(x.Posted),
                PDD = x.PlanningDDate.HasValue ? Convert.ToDateTime(x.PlanningDDate.Value, ci) : DateTime.MinValue,
                ADD = x.PlanningAddDate.HasValue ? Convert.ToDateTime(x.PlanningAddDate.Value, ci) : DateTime.MinValue,
                RTI = Convert.ToBoolean(x.RTI),
                Amount = x.Amount,
                PostedAmount = x.PostedAmount,
                PrjDescription = x.Description


            }).ToList();
            return View(response.ToList());
        }

        public ActionResult PLList(int idProgetto)
        {
            CultureInfo ci = new CultureInfo("it-IT");
            var wos = uow.PaymentLines.Where(pl => pl.IdProject == idProgetto).ToList();



            var response = wos.Select(x => new PLListModel()
            {
                Posted = Convert.ToBoolean(x.Posted),
                PDD = x.PlanningDDate.HasValue ? Convert.ToDateTime(x.PlanningDDate.Value, ci) : DateTime.MinValue,
                ADD = x.PlanningAddDate.HasValue ? Convert.ToDateTime(x.PlanningAddDate.Value, ci) : DateTime.MinValue,
                RTI = Convert.ToBoolean(x.RTI),
                Amount = x.Amount,
                PrjDescription = x.Description

            }).ToList();
            return View(response.ToList());
        }


        [AcceptVerbs(HttpVerbs.Post)]
        public FileResult FinancialReportXLS()
        {
            List<FinancialReportDTO> result = new List<FinancialReportDTO>();

            foreach (Progetto p in uow.Progetti.Include(p => p.TimeLines).Where(p => p.IsActive && !p.Titolo.Contains("FERIE") && p.TimeLines.Any(x => x.StartDate.Year > 2016)).ToList())
            {
                FinancialReportDTO f = new FinancialReportDTO();
                f.Idprj = p.idProgetto;
                f.NavCode = p.WO_Number;
                f.Customer = p.Cliente.DescrizioneCliente;
                f.Title = p.Titolo;
                f.PLCode = p.PaymentLineCode;
                var services =
                    p.TimeLines.Where(t => t.Laboratorio.IdService > 0)
                        .GroupBy(x => x.Laboratorio.Service)
                        .Select(x => x.Key)
                        .ToList();
                f.Services = new List<Service>();
                foreach (var s in services)
                {
                    f.Services.Add(new Service() { ServiceAmount = 0, ServiceDescription = s.Description });
                    //if (s.HasValue)
                    //{
                    //    f.Services.Add(new Service() { ServiceAmount = 0, ServiceDescription = ((ServiceEnum)s.Value).ToString() });

                    //}
                }
                f.Amount = uow.PaymentLines.Where(pl => pl.IdProject == p.idProgetto).Count() > 0 ? uow.PaymentLines.Where(pl => pl.IdProject == p.idProgetto).Sum(pl => pl.Amount) : 0;
                f.PostedAmount = uow.PaymentLines.Where(pl => pl.IdProject == p.idProgetto && pl.Posted).Count() > 0 ? uow.PaymentLines.Where(pl => pl.IdProject == p.idProgetto && pl.Posted).Sum(pl => pl.Amount) : 0;
                f.BilledAmount = uow.PaymentLines.Where(pl => pl.IdProject == p.idProgetto && pl.RTI).Count() > 0 ? uow.PaymentLines.Where(pl => pl.IdProject == p.idProgetto && pl.RTI).Sum(pl => pl.Amount) : 0;

                int nofplines = uow.PaymentLines.Where(pl => pl.IdProject == p.idProgetto).Count();
                int norti = uow.PaymentLines.Where(pl => pl.IdProject == p.idProgetto && pl.RTI).Count();
                int noposted = uow.PaymentLines.Where(pl => pl.IdProject == p.idProgetto && pl.Posted).Count();
                f.Status = string.Empty;
                f.Status = nofplines > 0 ? norti == noposted ? "RECONCILED" : string.Empty : string.Empty;
                if (norti + noposted == nofplines)
                {

                }
                f.InternalCustomer =
                    uow.PaymentLines.Where(pl => pl.IdProject == p.idProgetto)
                        .Select(pl => pl.Customer)
                        .SingleOrDefault();
                f.InternalSupplier =
                    uow.PaymentLines.Where(pl => pl.IdProject == p.idProgetto)
                        .Select(pl => pl.Supplier)
                        .SingleOrDefault();
                result.Add(f);
            }
            string[] intestazioni = new string[]{
                    "#IDPrj",
                    "Navision Code",
                    "Customer",
                    "Project",
                    "PL_Code",
                    "Services",
                    "Amount",
                    "RTI Amount",
                    "Posted Amount",
                    "Status",
                     "Internal Supplier",
                     "Internal Customer"
                };

            string temp = Guid.NewGuid().ToString();
            ;
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "FinanceReport" + temp + ".xlsx");
            var tempfile = new FileInfo(path);
            using (ExcelPackage pck = new ExcelPackage(tempfile))
            {
                ExcelWorksheet ws = pck.Workbook.Worksheets.Add("Finance Report");
                ws.Cells["A1"].LoadFromCollection(result, true);
                for (int c = 0; c < intestazioni.Length; c++)
                {
                    ws.Cells[1, c + 1].Value = intestazioni[c];
                }
                using (ExcelRange rng = ws.Cells["A1:K1"])
                {
                    rng.Style.Font.Bold = true;
                    rng.Style.Fill.PatternType = ExcelFillStyle.Solid;                      //Set Pattern for the background to Solid
                    rng.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(79, 129, 189));  //Set color to dark blue
                    rng.Style.Font.Color.SetColor(Color.White);
                    //   rng.Style.WrapText = true;
                    //     rng.IsRichText = true;

                }



                pck.Save();

                //Response.Clear();
                //Response.Expires = -1;
                //Response.Buffer = true;
                // Response.ContentType = "application/ms-excel";

                //Response.AddHeader("content-disposition", "attachment;  filename=FinanceReport.xls");
                //Response.BinaryWrite(pck.GetAsByteArray());
                //Response.Flush();
                //Response.Close();
                //   byte[] fileBytes = pck.GetAsByteArray();
                // return File(pck.GetAsByteArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Report.xlsx");
            }

            using (ExcelPackage pck = new ExcelPackage(tempfile))
            {
                ExcelWorksheet wks = pck.Workbook.Worksheets["Finance Report"];// pck.Workbook.Worksheets.Add("Finance Report");

                var lastRow = wks.Dimension.End.Row;
                bool odd = true;
                for (int i = 2; i <= lastRow; i++)
                {
                    int idprj = Convert.ToInt32(wks.Cells[i, 1].Text);
                    Progetto progetto =
                        uow.Progetti.Where(p => p.idProgetto == idprj).SingleOrDefault();

                    var services = progetto.TimeLines.Where(t => t.Laboratorio.IdService > 0)
                        .GroupBy(x => x.Laboratorio.Service)
                        .Select(x => x.Key)
                        .ToList();
                    int start = i;
                    if (services.Count > 1)
                    {
                        bool primo = true;
                        foreach (var s in services)
                        {
                            if (primo)
                            {
                                wks.Cells[i, 6].Value = s.Description;
                                primo = false;
                            }
                            else
                            {
                                wks.InsertRow(start + 1, 1);

                                wks.Cells[start + 1, 6].Value = s.Description;
                                start++;
                                lastRow++;
                            }



                        }
                        int conta = 1;
                        int coli = i;
                        int colf = 0;
                        for (conta = 1; conta <= 12; conta++)
                        {
                            using (ExcelRange rng = wks.Cells[i, conta, start, conta])
                            {
                                bool merge = rng.Merge;


                            }

                            conta++;
                            colf = conta;
                        }

                        i = start;
                    }
                    else if (services.Count == 1)
                    {
                        wks.Cells[i, 6].Value = services.First().Description;
                    }
                    else if (services.Count == 0)
                    {
                        wks.Cells[i, 6].Value = String.Empty;
                    }
                }
                int contaodd = 1;
                int appoi = 2;
                for (int i = 2; i <= lastRow; i++)
                {
                    contaodd++;
                    appoi = i;
                    //if (i > 2 && i < lastRow - 1)
                    //{
                    //    bool fine = false;
                    //    while (!fine)
                    //    {
                    //        if (string.IsNullOrEmpty(wks.Cells[appoi + 1, 1, appoi + 1, 1].Text))
                    //        {
                    //            appoi = appoi + 1;
                    //        }
                    //        else
                    //        {
                    //            fine = true;
                    //        }

                    //        using (ExcelRange rng = wks.Cells[i, 1, appoi, 7])
                    //        {
                    //            rng.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    //            rng.Style.Fill.BackgroundColor.SetColor(contaodd % 2 == 0 ? Color.LightGray : Color.White);

                    //        }
                    //    }
                    //}
                    //else
                    //{
                    //    using (ExcelRange rng = wks.Cells[i, 1, i, 7])
                    //    {
                    //        rng.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    //        rng.Style.Fill.BackgroundColor.SetColor(contaodd % 2 == 0 ? Color.LightGray : Color.White);

                    //    }

                    //}
                    bool fine = false;
                    while (!fine)
                    {
                        if (string.IsNullOrEmpty(wks.Cells[appoi + 1, 1, appoi + 1, 1].Text))
                        {
                            appoi = appoi + 1;
                            if (appoi >= lastRow)
                            {
                                fine = true;
                            }
                        }
                        else
                        {
                            fine = true;
                        }


                    }
                    using (ExcelRange rng = wks.Cells[i, 1, appoi, 12])
                    {
                        rng.Style.Fill.PatternType = ExcelFillStyle.Solid;
                        rng.Style.Fill.BackgroundColor.SetColor(contaodd % 2 == 0 ? Color.LightGray : Color.White);

                    }
                    i = fine ? appoi : i++;
                    //i++;
                }
                wks.DeleteColumn(1);
                using (ExcelRange rng = wks.Cells["A1:K1"])
                {
                    rng.Style.Font.Bold = true;
                    rng.Style.Fill.PatternType = ExcelFillStyle.Solid;                      //Set Pattern for the background to Solid
                    rng.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(79, 129, 189));  //Set color to dark blue
                    rng.Style.Font.Color.SetColor(Color.White);


                }
                //Response.Clear();
                //Response.Expires = -1;
                //Response.Buffer = true;
                //Response.ContentType = "application/ms-excel";

                //Response.AddHeader("content-disposition", "attachment;  filename=FinanceReport.xlsx");
                //Response.AddHeader("content-length", pck.Stream.Length.ToString());
                //Response.BinaryWrite(pck.GetAsByteArray());
                //Response.Flush();
                //Response.Close();
                //byte[] fileBytes = pck.GetAsByteArray();
                //return File(pck.GetAsByteArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Report.xlsx");


                string mmstr = "0" + DateTime.Now.Month.ToString();
                var stream = new MemoryStream();
                pck.SaveAs(stream);

                string fileName = "Report.xlsx";
                string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

                stream.Position = 0;
                return File(stream, contentType, fileName);
            }

        }





        public void PopulateTreeView(string directoryValue, Location location, int idlocation)
        {
            string[] directoryArray = Directory.GetDirectories(directoryValue);
            try
            {
                if (directoryArray.Length != 0)
                {

                    foreach (string directory in directoryArray)
                    {
                        //idlocation += 1;
                        if (idlocation > 1)
                        {
                            var test = location.children.SelectMany(a => a.children)
                                .SelectMany(b => b.children);
                            var test1 =
                                test.Where(x => x.text == directoryValue.Substring(2, directory.LastIndexOf('\\')));
                        }
                        Location loc = location;
                        //location.children.Where(x=>x.text)
                        //location.children.SelectMany(a => a.children)
                        //    .SelectMany(b => b.children)
                        //    .FirstOrDefault(c => c.text == directoryValue.Substring(2, directory.LastIndexOf('\\')));
                        idlocation = idlocation + 1;

                        location.children.Add(new Location()
                        {
                            id = idlocation,
                            text = directory.Substring(directory.LastIndexOf('\\') + 1, directory.Length - directory.LastIndexOf('\\') - 1),
                            @checked = false,
                            population = null,
                            flagUrl = string.Empty,
                            children = new List<Location>()
                        });
                        PopulateTreeView(directory, location, idlocation);

                    }
                }
            }
            catch (Exception ex)
            {


            }
        }
        public JsonResult GetLocation()
        {
            Location location = new Location();
            TreeView tv = new TreeView();
            string path = @"\\itrp-fs-01\public\depa\";

            location.id = 1;
            location.@checked = false;
            location.text = path;
            location.children = new List<Location>();
            //     PopulateTreeView(path,location,1);
            return Json(JsonConvert.SerializeObject(location));
        }

        public ActionResult readPO()
        {

            return View();
        }

        [HttpPost]
        public JsonResult proceedreadPO()
        {
            List<ResultPO> resultList = new List<ResultPO>();
            DateTime from = new DateTime(2017, 1, 1);
            ITextExtractionStrategy its = new LocationTextExtractionStrategy();
            //HttpPostedFileBase file = Request.Files[0];
            string folder = @"\\itrp-fs-01\public\depa\testPL\PO FATTURATI";
            string[] files = Directory.GetFiles(folder, "*.pdf", SearchOption.AllDirectories);
            foreach (string file in files)
            {
                if (System.IO.File.GetLastWriteTime(file) < from)
                {
                    continue;
                }
                ResultPO result = new ResultPO();
                using (PdfReader reader = new PdfReader(file))
                {
                    StringBuilder text = new StringBuilder();
                    for (int i = 1; i < reader.NumberOfPages; i++)
                    {
                        string Pg = PdfTextExtractor.GetTextFromPage(reader, i, its);
                        string test =
                            Encoding.UTF8.GetString(Encoding.Convert(Encoding.Default, Encoding.UTF8,
                                Encoding.UTF8.GetBytes(Pg)));
                        string[] lines = Pg.Split('\n');
                        bool nextisponumber = false;
                        bool nextisamount = false;
                        foreach (var line in lines)
                        {
                            if (line.ToUpper().Contains("PO NUMBER: "))
                            {
                                nextisponumber = line.ToUpper().Contains("PO NUMBER: ");// line.ToUpper().Trim() == "PO NUMBER:";
                                continue;
                            }

                            if (nextisponumber)
                            {
                                result.PONumber = line.Split(' ').Count() == 0 ? line : line.Split(' ')[0];
                                nextisponumber = false;
                            }
                            if (line.ToUpper().Contains("AMOUNT"))
                            {
                                result.Amount = line.Split(new string[] { "EUR" }, StringSplitOptions.None)[line.Split(new string[] { "EUR" }, StringSplitOptions.None).Count() - 1].Trim();
                                result.Amount = result.Amount.Split(' ')[0];
                                continue;
                            }


                        }
                    }

                    resultList.Add(result);


                }
            }
            string[] msgs = Directory.GetFiles(folder, "*.msg", SearchOption.AllDirectories);

            foreach (var msg in msgs)
            {
                Stream messageStream = System.IO.File.Open(msg, FileMode.Open, FileAccess.Read);
                OutlookStorage.Message message = new OutlookStorage.Message(messageStream);

                string POsbj, POmsg;

                if (message.BodyText.Contains("has been converted into a Purchase Order"))
                {
                    string[] appo = message.BodyText.Split(new string[] { "has been converted into a Purchase Order," }, StringSplitOptions.None);

                    long retval;
                    string val = appo[appo.Length - 1].Substring(1, appo[appo.Length - 1].IndexOf(".") - 1);
                    var parsed = long.TryParse(val, NumberStyles.Number, null, out retval);
                    // if(int.TryParse(val,NumberStyles.Number,CultureInfo.CurrentCulture.NumberFormat,out retval))
                    if (parsed)
                    {

                        decimal retamount;
                        if (
                            decimal.TryParse(
                                appo[appo.Length - 1].Replace(Environment.NewLine, "").Split(' ')[
                                    appo[appo.Length - 1].Split(' ').Length - 2], NumberStyles.Currency, CultureInfo.CurrentCulture.NumberFormat, out retamount))
                        {
                            ResultPO resultPo = new ResultPO();
                            resultPo.Amount =
                                appo[appo.Length - 1].Replace(Environment.NewLine, "").Split(' ')[
                                    appo[appo.Length - 1].Split(' ').Length - 2];
                            resultPo.PONumber = val;
                            resultList.Add(resultPo);
                        }
                        //foreach (var item in appo[appo.Length - 1].Split(' '))
                        //{
                        //    if (decimal.TryParse(item, out retamount))
                        //    {
                        //        ResultPO resultPo = new ResultPO();
                        //        resultPo.Amount = retamount.ToString();
                        //        resultPo.PONumber = val;
                        //        resultList.Add(resultPo);
                        //    }
                        //}
                    }

                }

            }

            foreach (ResultPO p in resultList)
            {
                try
                {
                    if (uow.PurchaseOrders.Any(x => x.PONumber == p.PONumber))
                    {
                        continue;
                    }
                    PurchaseOrder po = new PurchaseOrder();
                    po.Amount = Convert.ToDecimal(p.Amount);
                    po.PONumber = p.PONumber;
                    List<PaymentLine> plines = uow.PaymentLines.Where(pl => pl.Reference == p.PONumber).ToList();
                    List<Progetto> prjs = new List<Progetto>();
                    if (plines.Any())
                    {
                        int idprj = plines.First().IdProject.Value;
                        prjs =
                            uow.Progetti.Where(pj => pj.idProgetto == idprj).ToList();
                    }

                    po.PurchaseOrderType = 2;


                    po.Projects = prjs;
                    po.Active = true;
                    po.IdCustomer = prjs.Count > 0 ? prjs.First().idClient : (int?)null;
                    po.IdPOStatus = 1;
                    po.PaymentTermsDay = 30;
                    po.IncludeVAT = true;
                    uow.PurchaseOrders.Add(po);
                    uow.Commit();
                }
                catch (Exception ex)
                {

                    Logger.Instance.Error($"{System.Web.HttpContext.Current.Request.Url} {ex.Message}");
                }


            }

            return Json(resultList);
        }
    }

    public class ResultPO
    {
        public string PONumber { get; set; }

        public string Amount { get; set; }
    }

    public class FinancialReportDTO
    {
        public int Idprj { get; set; }
        public string NavCode { get; set; }
        public string Customer { get; set; }

        public string Title { get; set; }
        public string User { get; set; }

        public string PLCode { get; set; }

        public DateTime? prjcreationdate { get; set; }
        public List<Service> Services { get; set; }

        public decimal? EDMSCost { get; set; }
        public decimal? Amount { get; set; }
        public decimal? PostedAmount { get; set; }
        public decimal? BilledAmount { get; set; }
        public string Status { get; set; }
        public bool StatusBool { get; set; }


        public string InternalSupplier { get; set; }
        public string InternalCustomer { get; set; }
    }

    public class Service
    {
        public string ServiceDescription { get; set; }

        public decimal? ServiceAmount { get; set; }


    }
    public class DTObj
    {
        public string Day { get; set; }
        public string Month { get; set; }
        public string Year { get; set; }
    }

    public class ResultData
    {
        public string codice { get; set; }
        public string descrizione { get; set; }
    }

    public class PLListModel
    {
        public DateTime UPloadDate { get; set; }
        public decimal Amount { get; set; }

        public bool Posted { get; set; }
        public bool RTI { get; set; }

        public DateTime PDD { get; set; }
        public DateTime ADD { get; set; }
        public string PrjDescription { get; set; }

        public decimal PostedAmount { get; set; }
    }

    public class Location
    {
        public int id { get; set; }

        public string text { get; set; }

        public long? population { get; set; }

        public string flagUrl { get; set; }

        public bool @checked { get; set; }

        public virtual List<Location> children { get; set; }
    }
}
