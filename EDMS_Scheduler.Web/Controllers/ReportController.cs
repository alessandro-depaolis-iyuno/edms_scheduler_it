using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.UI;
using System.Web.UI.WebControls;
using Binbin.Linq;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;
using Web.Filters;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Data;
using EDMS_Scheduler.Web;
using EDMS_Scheduler.Web.Models;
using Web.KPIInfo;
using System.Data.SqlClient;
using WebMatrix.Data;
using OfficeOpenXml.FormulaParsing.Excel.Functions.DateTime;
using System.ComponentModel.DataAnnotations;
using EDMS_Scheduler.Web.Infrastructure;
using System.Configuration;


namespace EDMS_Scheduler.Web.Controllers
{
    [Authorize]
    [InitializeSimpleMembership]
    [Authorize(Roles = "SuperUser,Administrator,Transfer")]
    public class ReportController : Controller
    {
        private IEDMSUnitOfWork uow;

        public ReportController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
        }

        public ActionResult Upl(int id)
        {
            return View();
        }
        public ActionResult UploadPaymentLinesView()
        {
            return View();
        }

        [HttpPost]
        public ActionResult Upl()
        {
            List<PaymentLinesViewModel> pls = new List<PaymentLinesViewModel>();
            foreach (string item in Request.Files)
            {
                HttpPostedFileBase file = Request.Files[item] as HttpPostedFileBase;
                DataTable dt = getDataTableFromExcel(file);

                string fileName = file.FileName;

                var test = dt.AsEnumerable().Select(x => new
                {
                    Codice = x.Field<string>("Project No."),
                    PaymentLine = x.Field<string>("Code")
                });


                foreach (var elem in test)
                {

                    var line =
                        dt.AsEnumerable()
                            .Where(
                                x =>
                                    x.Field<string>("Project No.") == elem.Codice &&
                                    x.Field<string>("Code") == elem.PaymentLine);


                    PaymentLine pl = new PaymentLine();

                    Progetto prj = uow.Progetti.Where(x => x.WO_Number.Trim() == elem.Codice.Trim()).FirstOrDefault();
                    pl.IdProject = prj != null ? prj.idProgetto : 0;
                    pl.Progressive = elem.PaymentLine;
                    PaymentLinesViewModel plvm = new PaymentLinesViewModel();
                    var amt = elem.Codice != null
                        ? dt.AsEnumerable()
                            .Where(
                                x =>
                                    x.Field<string>("Project No.") == elem.Codice &&
                                    x.Field<string>("Code") == elem.PaymentLine)
                            .Select(x => x.Field<string>("Amount"))
                            .FirstOrDefault()
                        : "0";
                    //if(decimal.TryParse())
                    decimal decimale = 0;
                    plvm.Amount = decimal.TryParse(amt, out decimale) ? Convert.ToDecimal(amt) : 0;
                    plvm.Progressive = elem.PaymentLine;
                    plvm.IdProject = pl.IdProject;
                    plvm.Titolo = prj != null ? prj.Titolo : "N/A";
                    if (pl.IdProject > 0)
                    {
                        plvm.NavisionCode = prj.WO_Number;

                        pls.Add(plvm);

                    }
                    // pl.Progetto = prjs.Count > 0 ? prjs.First() : null;
                    //pls.Add(pl);
                }
            }
            return Json(pls);
        }
        [HttpPost]
        public ActionResult UploadPaymentLines()
        {
            List<PaymentLine> pls = new List<PaymentLine>();
            foreach (string item in Request.Files)
            {
                HttpPostedFileBase file = Request.Files[item] as HttpPostedFileBase;
                DataTable dt = getDataTableFromExcel(file);

                string fileName = file.FileName;

                var test = dt.AsEnumerable().Select(x => new
                {
                    Codice = x.Field<string>("Project No."),
                    PaymentLine = x.Field<string>("Code")
                });


                foreach (var elem in test)
                {

                    var line =
                        dt.AsEnumerable()
                            .Where(
                                x =>
                                    x.Field<string>("Project No.") == elem.Codice &&
                                    x.Field<string>("Code") == elem.PaymentLine);


                    PaymentLine pl = new PaymentLine();

                    var prjs = uow.Progetti.Where(x => x.WO_Number.Trim() == elem.Codice.Trim()).ToList();
                    pl.IdProject = prjs.Count > 0 ? prjs.First().idProgetto : 0;
                    pl.Progetto = prjs.Count > 0 ? prjs.First() : null;
                    pls.Add(pl);
                }
            }
            return RedirectToAction("Upl", pls);
        }

        public DataTable getDataTableFromExcel(HttpPostedFileBase thefile)
        {
            using (var excel = new ExcelPackage(thefile.InputStream))
            {
                var tbl = new DataTable();

                var ws = excel.Workbook.Worksheets.First();
                var hasHeader = true;  // adjust accordingly
                // add DataColumns to DataTable
                foreach (var firstRowCell in ws.Cells[1, 1, 1, ws.Dimension.End.Column])
                    tbl.Columns.Add(hasHeader ? firstRowCell.Text
                        : String.Format("Column {0}", firstRowCell.Start.Column));

                // add DataRows to DataTable
                int startRow = hasHeader ? 2 : 1;
                for (int rowNum = startRow; rowNum <= ws.Dimension.End.Row; rowNum++)
                {
                    var wsRow = ws.Cells[rowNum, 1, rowNum, ws.Dimension.End.Column];
                    DataRow row = tbl.NewRow();
                    foreach (var cell in wsRow)
                        row[cell.Start.Column - 1] = cell.Text.Trim() == "-" ? "0" : cell.Text;
                    tbl.Rows.Add(row);
                }
                return tbl;
            }
        }
        //
        // GET: /Report/

        public ActionResult KPIList()
        {
            DateTime startDateTime = Request.QueryString["startdate"] != null
                ? Convert.ToDateTime(Request.QueryString["startdate"]) //.AddMonths(1)
                : DateTime.Now;
            ViewBag.Month = startDateTime.ToString("MMM", CultureInfo.InvariantCulture);
            ;
            KPIInfoSoapClient kpiInfo = new KPIInfoSoapClient();
            var ids =
                uow.TimeLines.Where(
                    t => t.StartDate.Month == startDateTime.Month && t.StartDate.Year == startDateTime.Year)
                    .Include(t => t.Progetto)
                    .OrderBy(t => t.Progetto.Titolo)
                    .Select(t => t.idProgetto.ToString())
                    .ToList();
            List<string> request = ids.GroupBy(x => x).Select(x => x.Key).ToList();
            ArrayOfString rqq = new ArrayOfString();


            foreach (string str in request)
            {
                rqq.Add(str);
            }

            var kpiInforesult = kpiInfo.GetKPIInfo(rqq);
            List<KPIViewModel> result = new List<KPIViewModel>();
            foreach (var k in kpiInforesult)
            {
                KPIViewModel m = new KPIViewModel();
                var prj = uow.Progetti.Where(x => x.idProgetto == k.IdScheduler).SingleOrDefault();
                m.PrjNumber = prj.WO_Number;
                m.PrjTitle = prj.Titolo;
                m.StartDate =
                    uow.TimeLines.Where(t => t.idProgetto == prj.idProgetto)
                        .OrderByDescending(t => t.StartDate)
                        .Select(t => t.StartDate)
                        .Take(1)
                        .FirstOrDefault();
                m.EndDate =
                    uow.TimeLines.Where(t => t.idProgetto == prj.idProgetto)
                        .OrderByDescending(t => t.EndDate)
                        .Select(t => t.EndDate)
                        .Take(1)
                        .FirstOrDefault();
                m.Customer = prj.Cliente.DescrizioneCliente;
                m.DubberAmount = Math.Round(k.DubberAmount, 2, MidpointRounding.AwayFromZero);
                m.DubberEnpalsAmount = Math.Round(k.DubberEnpalsAmount, 2, MidpointRounding.AwayFromZero);
                m.IdPrj = prj.idProgetto;
                m.BookedServicesAmount = prj.ProjectActivities.Sum(x => x.NumberOfActivities * x.UnitCost);
                m.hasunconfirmed =
                    uow.TimeLines.Any(x => x.idProgetto == k.IdScheduler && x.Stato.Descrizione == "UNCONFIRMED");
                result.Add(m);
            }
            //result.OrderBy(x => x.PrjTitle);
            GridViewModelKPI kpis = new GridViewModelKPI();

            kpis.prjList = result.OrderBy(x => x.PrjTitle);
            kpis.startdate = string.Format("{0}/{1}", startDateTime.Month.ToString(), startDateTime.Year.ToString());
            kpis.enddate = string.Format("{0}/{1}", startDateTime.Month.ToString(), startDateTime.Year.ToString());
            if (Request.QueryString["startdate"] != null)
            {
                ViewBag.StartDate =
                    Convert.ToDateTime(Request.QueryString["startdate"]).AddMonths(1).ToShortDateString();

            }
            else
            {
                ViewBag.StartDate = string.Empty;
            }

            return View(kpis);
        }

        public ActionResult Index()
        {
            var filter = Request.QueryString["grid-filter"];
            TempData.Clear();
            TempData.Add("filter", filter);
            DateTime startDateTime = Request.QueryString["startdate"] != null
                ? Convert.ToDateTime(Request.QueryString["startdate"]).AddMonths(1)
                : DateTime.Now;
            ViewBag.Month = startDateTime.ToString("MMM", CultureInfo.InvariantCulture);
            ;
            KPIInfoSoapClient kpiInfo = new KPIInfoSoapClient();
            var ids =
                uow.TimeLines.Where(
                    t => t.StartDate.Month == startDateTime.Month && t.StartDate.Year == startDateTime.Year)
                    .Include(t => t.Progetto)
                    .OrderBy(t => t.Progetto.Titolo)
                    .Select(t => t.idProgetto.ToString())
                    .ToList();
            List<string> request = ids.GroupBy(x => x).Select(x => x.Key).ToList();
            ArrayOfString rqq = new ArrayOfString();


            foreach (string str in request)
            {
                rqq.Add(str);
            }

            var kpiInforesult = kpiInfo.GetKPIInfo(rqq);
            List<KPIViewModel> result = new List<KPIViewModel>();
            foreach (var k in kpiInforesult)
            {
                KPIViewModel m = new KPIViewModel();
                var prj = uow.Progetti.Where(x => x.idProgetto == k.IdScheduler).SingleOrDefault();
                m.PrjNumber = prj.WO_Number;
                m.PrjTitle = prj.Titolo;
                m.StartDate =
                    uow.TimeLines.Where(t => t.idProgetto == prj.idProgetto)
                        .OrderByDescending(t => t.StartDate)
                        .Select(t => t.StartDate)
                        .Take(1)
                        .FirstOrDefault();
                m.EndDate =
                    uow.TimeLines.Where(t => t.idProgetto == prj.idProgetto)
                        .OrderByDescending(t => t.EndDate)
                        .Select(t => t.EndDate)
                        .Take(1)
                        .FirstOrDefault();
                m.Customer = prj.Cliente.DescrizioneCliente;
                m.DubberAmount = Math.Round(k.DubberAmount, 2, MidpointRounding.AwayFromZero);
                m.DubberEnpalsAmount = Math.Round(k.DubberEnpalsAmount, 2, MidpointRounding.AwayFromZero);
                m.IdPrj = prj.idProgetto;
                m.BookedServicesAmount = prj.ProjectActivities.Sum(x => x.NumberOfActivities * x.UnitCost);
                m.hasunconfirmed =
                    uow.TimeLines.Any(x => x.idProgetto == k.IdScheduler && x.Stato.Descrizione == "UNCONFIRMED");
                result.Add(m);
            }
            //result.OrderBy(x => x.PrjTitle);
            GridViewModelKPI kpis = new GridViewModelKPI();
            kpis.prjList = result.OrderBy(x => x.PrjTitle);
            if (Request.QueryString["startdate"] != null)
            {
                ViewBag.StartDate =
                    Convert.ToDateTime(Request.QueryString["startdate"]).AddMonths(1).ToShortDateString();
            }
            else
            {
                ViewBag.StartDate = string.Empty;
            }

            return View(kpis);
        }

        [HttpPost]
        public ActionResult Index2()
        {

            KPIInfoSoapClient kpiInfo = new KPIInfoSoapClient();
            var ids =
                uow.TimeLines.Where(
                    t => t.StartDate.Month == DateTime.Now.Month && t.StartDate.Year == DateTime.Now.Year)
                    .Select(t => t.idProgetto.ToString())
                    .ToList();
            List<string> request = ids.GroupBy(x => x).Select(x => x.Key).ToList();
            ArrayOfString rqq = new ArrayOfString();


            foreach (string str in request)
            {
                rqq.Add(str);
            }

            var kpiInforesult = kpiInfo.GetKPIInfo(rqq);
            List<KPIViewModel> result = new List<KPIViewModel>();
            foreach (var k in kpiInforesult)
            {
                KPIViewModel m = new KPIViewModel();
                var prj = uow.Progetti.Where(x => x.idProgetto == k.IdScheduler).SingleOrDefault();
                m.StartDate =
                    uow.TimeLines.Where(t => t.idProgetto == prj.idProgetto)
                        .OrderByDescending(t => t.StartDate)
                        .Select(t => t.StartDate)
                        .Take(1)
                        .FirstOrDefault();
                m.EndDate =
                    uow.TimeLines.Where(t => t.idProgetto == prj.idProgetto)
                        .OrderByDescending(t => t.EndDate)
                        .Select(t => t.EndDate)
                        .Take(1)
                        .FirstOrDefault();
                m.PrjNumber = prj.WO_Number;
                m.PrjTitle = prj.Titolo;
                m.Customer = prj.Cliente.DescrizioneCliente;
                m.DubberAmount = Math.Round(k.DubberAmount, 2, MidpointRounding.AwayFromZero);
                m.DubberEnpalsAmount = Math.Round(k.DubberEnpalsAmount, 2, MidpointRounding.AwayFromZero);

                m.BookedServicesAmount = prj.ProjectActivities.Sum(x => x.NumberOfActivities * x.UnitCost);
                result.Add(m);
            }
            GridViewModelKPI kpis = new GridViewModelKPI();
            kpis.prjList = result;
            if (Request.QueryString["startdate"] != null)
            {
                ViewBag.StartDate = Convert.ToDateTime(Request.QueryString["startdate"]).AddMonths(1);
            }
            else
            {
                ViewBag.StartDate = string.Empty;
            }

            return View(kpis);
        }

        //
        // GET: /Report/Details/5

        public ActionResult Details(int id)
        {
            return View();
        }

        //
        // GET: /Report/Create

        public ActionResult Create()
        {
            return View();
        }

        //
        // POST: /Report/Create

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
        // GET: /Report/Edit/5

        public ActionResult Edit(int id)
        {
            return View();
        }

        //
        // POST: /Report/Edit/5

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
        // GET: /Report/Delete/5

        public ActionResult Delete(int id)
        {
            return View();
        }

        //
        // POST: /Report/Delete/5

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



        public ActionResult GridToXls()
        {
            try
            {
                DateTime startDateTime = Request.QueryString["startdate"] != null
                    ? Convert.ToDateTime(Request.QueryString["startdate"]).AddMonths(1)
                    : DateTime.Now;
                ViewBag.Month = startDateTime.ToString("MMM", CultureInfo.InvariantCulture);
                ;
                KPIInfoSoapClient kpiInfo = new KPIInfoSoapClient();
                var ids =
                    uow.TimeLines.Where(
                        t => t.StartDate.Month == startDateTime.Month && t.StartDate.Year == startDateTime.Year)
                        .Include(t => t.Progetto)
                        .OrderBy(t => t.Progetto.Titolo)
                        .Select(t => t.idProgetto.ToString())
                        .ToList();
                List<string> request = ids.GroupBy(x => x).Select(x => x.Key).ToList();
                ArrayOfString rqq = new ArrayOfString();


                foreach (string str in request)
                {
                    rqq.Add(str);
                }

                var kpiInforesult = kpiInfo.GetKPIInfo(rqq);
                List<KPIViewModel> result = new List<KPIViewModel>();
                foreach (var k in kpiInforesult)
                {
                    KPIViewModel m = new KPIViewModel();
                    var prj = uow.Progetti.Where(x => x.idProgetto == k.IdScheduler).SingleOrDefault();
                    m.PrjNumber = prj.WO_Number;
                    m.PrjTitle = prj.Titolo;
                    m.StartDate =
                        uow.TimeLines.Where(t => t.idProgetto == prj.idProgetto)
                            .OrderByDescending(t => t.StartDate)
                            .Select(t => t.StartDate)
                            .Take(1)
                            .FirstOrDefault();
                    m.EndDate =
                        uow.TimeLines.Where(t => t.idProgetto == prj.idProgetto)
                            .OrderByDescending(t => t.EndDate)
                            .Select(t => t.EndDate)
                            .Take(1)
                            .FirstOrDefault();
                    m.Customer = prj.Cliente.DescrizioneCliente;
                    m.DubberAmount = Math.Round(k.DubberAmount, 2, MidpointRounding.AwayFromZero);
                    m.DubberEnpalsAmount = Math.Round(k.DubberEnpalsAmount, 2, MidpointRounding.AwayFromZero);
                    m.IdPrj = prj.idProgetto;
                    m.BookedServicesAmount = prj.ProjectActivities.Sum(x => x.NumberOfActivities * x.UnitCost);
                    m.hasunconfirmed =
                        uow.TimeLines.Any(x => x.idProgetto == k.IdScheduler && x.Stato.Descrizione == "UNCONFIRMED");
                    result.Add(m);
                }
                using (ExcelPackage pck = new ExcelPackage())
                {
                    ExcelWorksheet ws = pck.Workbook.Worksheets.Add("Accounts");
                    ws.Cells["A1"].LoadFromCollection(result, true);
                    using (ExcelRange rng = ws.Cells["A1:K1"])
                    {
                        rng.Style.Font.Bold = true;
                        rng.Style.Fill.PatternType = ExcelFillStyle.Solid; //Set Pattern for the background to Solid
                        rng.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(79, 129, 189)); //Set color to dark blue
                        rng.Style.Font.Color.SetColor(Color.White);

                    }
                    // Load your collection "accounts"
                    using (ExcelRange col = ws.Cells[2, 7, 2 + result.Count, 9])
                    {
                        col.Style.Numberformat.Format = "€ #,##0.00";
                        col.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
                    }
                    using (ExcelRange col = ws.Cells[2, 1, 2 + result.Count, 3])
                    {
                        col.Style.Numberformat.Format = "dd/mm/yyyy";
                        col.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
                    }
                    Byte[] fileBytes = pck.GetAsByteArray();
                    Response.Clear();
                    Response.Buffer = true;

                    string fileName = string.Format("KPI_{0}_{1}.xls", startDateTime.Month.ToString(),
                        startDateTime.Year.ToString());
                    //base.Response.AddHeader("content-disposition", "attachment;filename=" + filename);
                    //base.Response.Charset = "";
                    //base.Response.ContentType = "application/vnd.ms-excel";
                    //StringWriter writer = new StringWriter();
                    //base.Response.BinaryWrite(fileBytes);
                    //base.Response.End();
                    string mmstr = "0" + DateTime.Now.Month.ToString();
                    var stream = new MemoryStream();
                    pck.SaveAs(stream);


                    string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

                    stream.Position = 0;
                    return File(stream, contentType, fileName);
                    // return base.RedirectToAction("Index");
                }
            }
            catch (Exception exception)
            {
                Logger.Instance.Error($"{this.Url} {exception.Message}");
                
            }
            return base.RedirectToAction("Index");

        }





        public ActionResult KPIOnlyStudio() { return View(); }
        // Helper method to convert column number to Excel column letter
        private string GetExcelColumnName(int columnNumber)
        {
            string columnName = "";
            while (columnNumber > 0)
            {
                int modulo = (columnNumber - 1) % 26;
                columnName = Convert.ToChar('A' + modulo) + columnName;
                columnNumber = (columnNumber - modulo) / 26;
            }
            return columnName;
        }
        [HttpPost]
        public FileResult GenerateExcel(DateTime startDate, DateTime endDate)
        {
            //    var query = @"SELECT 
            //    osch.Description as Office,
            //    s.Description AS Service,
            //    l.Descrizione AS Studio,
            //    CONVERT(date, t.StartDate) AS Data,
            //    COUNT(DISTINCT t.idTimeline) AS Sessioni,
            //    SUM(DATEDIFF(MINUTE, t.StartDate, t.EndDate)) AS TotaleMinuti,
            //    CONVERT(VARCHAR(5), 
            //        SUM(DATEDIFF(SECOND, t.StartDate, t.EndDate)) / 60 / 60
            //    ) + ':' + 
            //    RIGHT('0' + CONVERT(VARCHAR(2), 
            //        SUM(DATEDIFF(SECOND, t.StartDate, t.EndDate)) / 60 % 60
            //    ), 2) AS TotaleOre
            //FROM EDMS_SCHEDULER.dbo.Timelines AS t 
            //INNER JOIN EDMS_SCHEDULER.dbo.Laboratori AS l 
            //    ON l.idLaboratorio = t.idLaboratorio
            //INNER JOIN EDMS_SCHEDULER.dbo.Services AS s 
            //    ON s.IdService = l.IdService 
            //INNER JOIN EDMS_SCHEDULER.dbo.Offices AS osch 
            //    ON osch.IdOffice = l.IdOffice
            //INNER JOIN EDMS_SCHEDULER.dbo.Progetti AS p 
            //    ON p.idProgetto = t.idProgetto
            //WHERE t.Deleted = 0 
            //    AND t.StartDate BETWEEN @startDate AND @endDate
            //    AND p.titolo NOT LIKE '%ferie%' 
            //    AND p.titolo NOT LIKE '%assenza%'
            //GROUP BY 
            //    osch.Description,
            //    s.Description,
            //    l.Descrizione,
            //    CONVERT(date, t.StartDate)
            //ORDER BY 
            //    osch.Description,
            //    s.Description,
            //    l.Descrizione,
            //    CONVERT(date, t.StartDate)";
            var env = ConfigurationSettings.AppSettings["UAT"].ToUpper() == "TRUE" ? "_STAGE" : "";
            var query = @$"SELECT 
    osch.Description as Office,
    s.Description AS Service,
    l.Descrizione AS Studio,
    CONVERT(date, t.StartDate) AS Data,
    COUNT(DISTINCT t.idTimeline) AS Sessioni,
    SUM(DATEDIFF(MINUTE, t.StartDate, t.EndDate)) AS TotaleMinuti,
    CONVERT(TIME(0), 
        DATEADD(SECOND, 
            SUM(DATEDIFF(SECOND, t.StartDate, t.EndDate)), 
            '00:00:00'
        )
    ) AS TotaleOre
FROM EDMS_SCHEDULER{env}.dbo.Timelines AS t 
INNER JOIN EDMS_SCHEDULER{env}.dbo.Laboratori AS l 
    ON l.idLaboratorio = t.idLaboratorio
INNER JOIN EDMS_SCHEDULER{env}.dbo.Services AS s 
    ON s.IdService = l.IdService 
INNER JOIN EDMS_SCHEDULER{env}.dbo.Offices AS osch 
    ON osch.IdOffice = l.IdOffice
INNER JOIN EDMS_SCHEDULER{env}.dbo.Progetti AS p 
    ON p.idProgetto = t.idProgetto

WHERE t.Deleted = 0 
    AND t.StartDate BETWEEN @startDate AND @endDate
    AND p.titolo NOT LIKE '%ferie%' 
    AND p.titolo NOT LIKE '%assenza%'
GROUP BY 
    osch.Description,
    s.Description,
    l.Descrizione,
    CONVERT(date, t.StartDate)";


            List<DynamicRecordsqlquery> result = new List<DynamicRecordsqlquery>();

            using (EDMSDbContext context = new EDMSDbContext())
            {
                using (var command = context.Database.Connection.CreateCommand())
                {
                    context.Database.Connection.Open();
                    command.CommandText = query;
                    command.Parameters.Add(new SqlParameter("@startDate", startDate));
                    command.Parameters.Add(new SqlParameter("@endDate", endDate));

                    using (var reader = command.ExecuteReader())
                    {
                        // Get column schema
                        var columns = new Dictionary<string, Type>();
                        for (int i = 0; i < reader.FieldCount; i++)
                        {
                            columns.Add(reader.GetName(i), reader.GetFieldType(i));
                        }

                        // Read data
                        while (reader.Read())
                        {
                            var record = new DynamicRecordsqlquery();
                            foreach (var column in columns)
                            {
                                record[column.Key] = reader[column.Key] == DBNull.Value ? null : reader[column.Key];
                            }
                            result.Add(record);
                        }
                    }
                }
            }
            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("Studio Hours");

                // Get column names from the first record
                var columnNames = result.FirstOrDefault()?.GetProperties().Keys.ToList() ?? new List<string>();

                // Headers
                for (int i = 0; i < columnNames.Count; i++)
                {
                    worksheet.Cells[1, i + 1].Value = columnNames[i];
                }

                // Style headers
                var headerRange = worksheet.Cells[1, 1, 1, columnNames.Count];
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
                headerRange.Style.Fill.BackgroundColor.SetColor(Color.LightGray);

                // Populate data
                int row = 2;
                foreach (var record in result)
                {
                    int col = 1;
                    foreach (var property in record.GetProperties())
                    {
                        worksheet.Cells[row, col].Value = property.Value;
                        col++;
                    }
                    row++;
                }

                // Auto-fit columns
                worksheet.Cells.AutoFitColumns();

                // Add borders
                var dataRange = worksheet.Cells[1, 1, row - 1, columnNames.Count];
                dataRange.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                dataRange.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                dataRange.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                dataRange.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;

                // Format specific columns
                var dataColumnIndex = columnNames.IndexOf("Data") + 1;
                if (dataColumnIndex > 0)
                {
                    worksheet.Column(dataColumnIndex).Style.Numberformat.Format = "dd/MM/yyyy";
                }

                // Format TotaleOre column with time format
                var totalOreColumnIndex = columnNames.IndexOf("TotaleOre") + 1;
                if (totalOreColumnIndex > 0)
                {
                    worksheet.Column(totalOreColumnIndex).Style.Numberformat.Format = "[h]:mm:ss";
                }

                // Add sum formula for TotaleMinuti and TotaleOre
                if (row > 2)  // If we have data
                {
                    var totalMinutiColumnIndex = columnNames.IndexOf("TotaleMinuti") + 1;
                    var totalRow = row;

                    if (totalMinutiColumnIndex > 0)
                    {
                        worksheet.Cells[totalRow, totalMinutiColumnIndex].Formula =
                            $"SUM({GetExcelColumnName(totalMinutiColumnIndex)}2:{GetExcelColumnName(totalMinutiColumnIndex)}{row - 1})";
                    }

                    if (totalOreColumnIndex > 0)
                    {
                        // Convert minutes to time format
                        worksheet.Cells[totalRow, totalOreColumnIndex].Formula =
                            $"TEXT({GetExcelColumnName(totalMinutiColumnIndex)}{totalRow}/1440,\"[h]:mm:ss\")";
                    }

                    // Style the totals row
                    var totalsRange = worksheet.Cells[totalRow, 1, totalRow, columnNames.Count];
                    totalsRange.Style.Font.Bold = true;
                    totalsRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    totalsRange.Style.Fill.BackgroundColor.SetColor(Color.LightYellow);

                    // Add "Totals" text
                    worksheet.Cells[totalRow, 1].Value = "Totals";
                }

                var fileBytes = package.GetAsByteArray();
                return File(
                    fileBytes,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"StudioHours_{startDate:yyyyMMdd}_{endDate:yyyyMMdd}.xlsx"
                );
            }
            //using (var package = new ExcelPackage())
            //{
            //    var worksheet = package.Workbook.Worksheets.Add("Studio Hours");

            //    // Get column names from the first record
            //    var columnNames = result.FirstOrDefault()?.GetProperties().Keys.ToList() ?? new List<string>();

            //    // Headers
            //    for (int i = 0; i < columnNames.Count; i++)
            //    {
            //        worksheet.Cells[1, i + 1].Value = columnNames[i];
            //    }

            //    // Style headers
            //    var headerRange = worksheet.Cells[1, 1, 1, columnNames.Count];
            //    headerRange.Style.Font.Bold = true;
            //    headerRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
            //    headerRange.Style.Fill.BackgroundColor.SetColor(Color.LightGray);

            //    // Populate data
            //    int row = 2;
            //    foreach (var record in result)
            //    {
            //        int col = 1;
            //        foreach (var property in record.GetProperties())
            //        {
            //            worksheet.Cells[row, col].Value = property.Value;
            //            col++;
            //        }
            //        row++;
            //    }

            //    // Auto-fit columns
            //    worksheet.Cells.AutoFitColumns();

            //    // Add borders
            //    var dataRange = worksheet.Cells[1, 1, row - 1, columnNames.Count];
            //    dataRange.Style.Border.Top.Style = ExcelBorderStyle.Thin;
            //    dataRange.Style.Border.Left.Style = ExcelBorderStyle.Thin;
            //    dataRange.Style.Border.Right.Style = ExcelBorderStyle.Thin;
            //    dataRange.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;

            //    // Format date column (assuming 'Data' is still the 4th column)
            //    var dataColumnIndex = columnNames.IndexOf("Data") + 1;
            //    if (dataColumnIndex > 0)
            //    {
            //        worksheet.Column(dataColumnIndex).Style.Numberformat.Format = "dd/MM/yyyy";
            //    }

            //    var fileBytes = package.GetAsByteArray();
            //    return File(
            //        fileBytes,
            //        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            //        $" StudioHours_{startDate:yyyyMMdd}_{endDate:yyyyMMdd}.xlsx"
            //    );
            //}
        }
        private List<SelectListItem> GetUffici()
        {
            var uffici = uow.Offices.OrderBy(x => x.Description).Select(x => new SelectListItem
            {
                Value = x.IdOffice.ToString(),
                Text = x.Description
            }).ToList();



            return uffici;
        }
        public ActionResult ReportTurniReali()
        {
            // Inizializza il modello con i valori predefiniti
            var model = new ReportTurniParametri
            {
                DataInizio = DateTime.Today,
                DataFine = DateTime.Today.AddDays(7)
            };

            // Ottieni la lista degli uffici per il dropdown
            ViewBag.Uffici = GetUffici();

            return View(model);
        }
        [HttpPost]
        public ActionResult GeneraReportTurni(ReportTurniParametri model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Uffici = GetUffici();
                return View("ReportTurni", model);
            }
            model.DataInizio = model.DataInizio.Date;
            model.DataFine = model.DataFine.Date;
            // Ottieni i dati dalla query (ora restituisce DynamicRecordsqlquery)
            var dati = OttieniDatiReport(model.DataInizio, model.DataFine, model.IdUfficio);

            // Genera il file Excel
            var fileBytes = GeneraExcelReport(dati, model.DataInizio, model.DataFine);

            // Restituisci il file Excel
            return File(
                fileBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Report_Turni_{model.DataInizio:yyyyMMdd}_{model.DataFine:yyyyMMdd}.xlsx"
            );
        }
        private List<DynamicRecordsqlquery> OttieniDatiReport(DateTime dataInizio, DateTime dataFine, int idUfficio)
        {
            var env = ConfigurationSettings.AppSettings["UAT"].ToUpper() == "TRUE" ? "_STAGE" : "";
            //          var query = @$"SELECT 
            //      osch.Description as Office,
            //      s.Description AS Service,
            //      l.Descrizione AS Studio,
            //      CONVERT(date, t.StartDate) AS Data,
            //CONVERT(time, t.StartDate) AS [From],
            //CONVERT(time, t.EndDate) AS [To],
            //      t.Director as Director,
            //r.Cognome + ' ' + r.Nome as Resource,
            //      p.Titolo
            //  FROM EDMS_SCHEDULER{env}.dbo.Timelines AS t 
            //  INNER JOIN EDMS_SCHEDULER{env}.dbo.Laboratori AS l 
            //      ON l.idLaboratorio = t.idLaboratorio
            //  INNER JOIN EDMS_SCHEDULER{env}.dbo.Services AS s 
            //      ON s.IdService = l.IdService 
            //  INNER JOIN EDMS_SCHEDULER{env}.dbo.Offices AS osch 
            //      ON osch.IdOffice = l.IdOffice
            //  INNER JOIN EDMS_SCHEDULER{env}.dbo.Progetti AS p 
            //      ON p.idProgetto = t.idProgetto
            //Inner join EDMS_SCHEDULER{env}.dbo.Risorse r on r.idRisorsa=t.idRisorsa
            //  WHERE t.Deleted = 0 
            //      AND CONVERT(date, t.StartDate) BETWEEN @startDate AND @endDate
            //      AND p.titolo NOT LIKE '%ferie%' 
            //      AND p.titolo NOT LIKE '%assenza%'
            //      AND s.Description LIKE '%ADR%'
            //      AND osch.IdOffice = @idUfficio
            //   GROUP BY 
            //      osch.Description,
            //      s.Description,
            //      l.Descrizione,
            //      CONVERT(date, t.StartDate),
            //      CONVERT(time, t.StartDate),
            //CONVERT(time, t.EndDate),
            //t.Director,
            //r.Cognome + ' ' + r.Nome,
            //      p.titolo
            //  ORDER BY 
            //      CONVERT(date, t.StartDate),
            // CONVERT(time, t.StartDate),
            //      s.Description,
            //      l.Descrizione";
            var query = $@"SELECT 
    osch.Description as Office,
    s.Description AS Service,
    l.Descrizione AS Studio,  -- Nome dello studio/sala
    CONVERT(date, t.StartDate) AS Data,
    CONVERT(time, t.StartDate) AS [From],
    CONVERT(time, t.EndDate) AS [To],
    t.Director as Director,
    r.Cognome + ' ' + r.Nome as Resource,  -- Nome del fonico/risorsa
    p.Titolo,
p.displayname as SecurityTitle,
    -- Aggiungiamo campi per debug/verifica
    l.idLaboratorio as StudioId,
    t.idRisorsa as ResourceId,
c.DescrizioneCliente as Client
FROM EDMS_SCHEDULER{env}.dbo.Timelines AS t 
INNER JOIN EDMS_SCHEDULER{env}.dbo.Laboratori AS l 
    ON l.idLaboratorio = t.idLaboratorio
INNER JOIN EDMS_SCHEDULER{env}.dbo.Services AS s 
    ON s.IdService = l.IdService 
INNER JOIN EDMS_SCHEDULER{env}.dbo.Offices AS osch 
    ON osch.IdOffice = l.IdOffice
INNER JOIN EDMS_SCHEDULER{env}.dbo.Progetti AS p 
    ON p.idProgetto = t.idProgetto
INNER JOIN EDMS_SCHEDULER{env}.dbo.Clients AS c
    ON p.idClient = c.idClient
INNER JOIN EDMS_SCHEDULER{env}.dbo.Risorse r 
    ON r.idRisorsa = t.idRisorsa
WHERE t.Deleted = 0 
    AND CONVERT(date, t.StartDate) BETWEEN @startDate AND @endDate
    AND p.titolo NOT LIKE '%ferie%' 
    AND p.titolo NOT LIKE '%assenza%'
    AND osch.IdOffice = @idUfficio
    -- Escludiamo eventuali record con studio/risorsa null
    AND l.Descrizione IS NOT NULL
    AND s.Description = 'ADR'
    AND r.Cognome IS NOT NULL
ORDER BY 
    CONVERT(date, t.StartDate),
    l.Descrizione,  -- Prima ordina per studio
    CONVERT(time, t.StartDate)  -- Poi per orario";
            List<DynamicRecordsqlquery> result = new List<DynamicRecordsqlquery>();

            using (EDMSDbContext context = new EDMSDbContext())
            {
                using (var command = context.Database.Connection.CreateCommand())
                {
                    context.Database.Connection.Open();
                    command.CommandText = query;
                    command.Parameters.Add(new SqlParameter("@startDate", dataInizio.Date));
                    command.Parameters.Add(new SqlParameter("@endDate", dataFine.Date));
                    command.Parameters.Add(new SqlParameter("@idUfficio", idUfficio));

                    using (var reader = command.ExecuteReader())
                    {
                        // Get column schema
                        var columns = new Dictionary<string, Type>();
                        for (int i = 0; i < reader.FieldCount; i++)
                        {
                            columns.Add(reader.GetName(i), reader.GetFieldType(i));
                        }

                        // Read data
                        while (reader.Read())
                        {
                            var record = new DynamicRecordsqlquery();
                            foreach (var column in columns)
                            {
                                record[column.Key] = reader[column.Key] == DBNull.Value ? null : reader[column.Key];
                            }
                            result.Add(record);
                        }
                    }
                }
            }

            return result; // Cambiato da risultati a result
        }
        private byte[] GeneraExcelReport(List<DynamicRecordsqlquery> dati, DateTime dataInizio, DateTime dataFine)
        {
            using (var package = new ExcelPackage())
            {
                // Raggruppa i dati per data
                var datiPerData = dati.GroupBy(d => Convert.ToDateTime(d["Data"]).Date)
                                     .OrderBy(g => g.Key);

                // Per ogni data, crea un foglio Excel
                foreach (var gruppoData in datiPerData)
                {
                    var data = gruppoData.Key;
                    var nomeFoglio = data.ToString("dd-MM-yyyy");
                    var datiGiorno = gruppoData.ToList();

                    // Crea un nuovo foglio
                    var worksheet = package.Workbook.Worksheets.Add(nomeFoglio);

                    // INTESTAZIONE (riga 1) - ora con 9 colonne
                    worksheet.Cells[1, 1].Value = "Sala";
                    worksheet.Cells[1, 2].Value = "Turno";
                    worksheet.Cells[1, 3].Value = "Titolo Progetto";
                    worksheet.Cells[1, 4].Value = "Security Title";
                    worksheet.Cells[1, 5].Value = "Client";
                    worksheet.Cells[1, 6].Value = "Direttore";
                    worksheet.Cells[1, 7].Value = "Fonico";
                    worksheet.Cells[1, 8].Value = "Inizio";
                    worksheet.Cells[1, 9].Value = "Fine";

                    // Formattazione dell'intestazione (ora 9 colonne)
                    using (var range = worksheet.Cells[1, 1, 1, 9])
                    {
                        range.Style.Font.Bold = true;
                        range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                        range.Style.Fill.BackgroundColor.SetColor(Color.LightBlue);
                        range.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                        range.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                        range.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                        range.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                        range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    }

                    // Raggruppa i dati per Studio (Sala)
                    var datiPerStudio = datiGiorno.GroupBy(d => d["Studio"]?.ToString() ?? "Sconosciuto")
                        .OrderBy(g =>
                        {
                            var studio = g.Key;

                            // Estrae il numero dal nome dello studio (es. "Adr 5" -> 5)
                            var parts = studio.Split(' ');
                            if (parts.Length >= 2 && int.TryParse(parts[parts.Length - 1], out int numero))
                            {
                                // Ordina prima per la parte testuale, poi per il numero
                                return $"{string.Join(" ", parts.Take(parts.Length - 1))} {numero:D3}";
                            }

                            // Se non riesce a estrarre il numero, usa l'ordinamento normale
                            return studio;
                        });

                    int rigaCorrente = 2;

                    foreach (var gruppoStudio in datiPerStudio)
                    {
                        var nomeStudio = gruppoStudio.Key;

                        // Ordina i dati dello studio per orario di inizio
                        var datiStudio = gruppoStudio.OrderBy(d =>
                        {
                            var fromTimeStr = d["From"]?.ToString();
                            if (string.IsNullOrEmpty(fromTimeStr)) return TimeSpan.Zero;

                            // Prova a parsare l'orario, gestendo diversi formati
                            if (TimeSpan.TryParse(fromTimeStr, out TimeSpan result))
                                return result;

                            // Se il parsing fallisce, prova a estrarre solo HH:MM
                            if (fromTimeStr.Length >= 5)
                            {
                                var timeOnly = fromTimeStr.Substring(0, 5);
                                if (TimeSpan.TryParse(timeOnly, out TimeSpan result2))
                                    return result2;
                            }

                            return TimeSpan.Zero;
                        }).ToList();

                        // Definisci il numero di righe per ogni sala (come nel template)
                        int righePerSala = Math.Max(5, datiStudio.Count); // Minimo 5 righe come nel template

                        // Colonna A: Sala (merge verticale per tutte le righe di questa sala)
                        worksheet.Cells[rigaCorrente, 1].Value = nomeStudio;
                        worksheet.Cells[rigaCorrente, 1, rigaCorrente + righePerSala - 1, 1].Merge = true;
                        worksheet.Cells[rigaCorrente, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                        worksheet.Cells[rigaCorrente, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                        worksheet.Cells[rigaCorrente, 1].Style.Font.Bold = true;

                        // Per ogni riga di questa sala
                        for (int i = 0; i < righePerSala; i++)
                        {
                            if (i < datiStudio.Count)
                            {
                                var dato = datiStudio[i];

                                // Colonna B: Turno (From - To)
                                var fromTime = dato["From"]?.ToString();
                                var toTime = dato["To"]?.ToString();

                                if (!string.IsNullOrEmpty(fromTime) && !string.IsNullOrEmpty(toTime))
                                {
                                    // Gestisce diversi formati di orario (HH:MM:SS o HH:MM)
                                    fromTime = FormatTime(fromTime);
                                    toTime = FormatTime(toTime);
                                    worksheet.Cells[rigaCorrente, 2].Value = $"{fromTime} - {toTime}";
                                }
                                else
                                {
                                    worksheet.Cells[rigaCorrente, 2].Value = "-";
                                }

                                // Colonna C: Titolo Progetto
                                worksheet.Cells[rigaCorrente, 3].Value = dato["Titolo"]?.ToString() ?? "-";

                                // Colonna D: Security Title
                                worksheet.Cells[rigaCorrente, 4].Value = dato["SecurityTitle"]?.ToString() ?? "-";

                                // Colonna E: Client
                                worksheet.Cells[rigaCorrente, 5].Value = dato["Client"]?.ToString() ?? "-";

                                // Colonna F: Direttore
                                worksheet.Cells[rigaCorrente, 6].Value = dato["Director"]?.ToString() ?? "-";

                                // Colonna G: Fonico
                                worksheet.Cells[rigaCorrente, 7].Value = dato["Resource"]?.ToString() ?? "-";
                            }
                            else
                            {
                                // Se non ci sono abbastanza dati, lascia le celle vuote con "-"
                                worksheet.Cells[rigaCorrente, 2].Value = "-";
                                worksheet.Cells[rigaCorrente, 3].Value = "-";
                                worksheet.Cells[rigaCorrente, 4].Value = "-";
                                worksheet.Cells[rigaCorrente, 5].Value = "-";
                                worksheet.Cells[rigaCorrente, 6].Value = "-";
                                worksheet.Cells[rigaCorrente, 7].Value = "-";
                            }

                            // Colonna H e I: Inizio e Fine - sempre vuote (da riempire a mano)
                            worksheet.Cells[rigaCorrente, 8].Value = "-";
                            worksheet.Cells[rigaCorrente, 9].Value = "-";

                            // Applica bordi a tutte le celle della riga (ora 9 colonne)
                            using (var range = worksheet.Cells[rigaCorrente, 1, rigaCorrente, 9])
                            {
                                range.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                                range.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                                range.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                                range.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                            }

                            rigaCorrente++;
                        }
                    }

                    // Se non ci sono dati, crea comunque una struttura base (6 sale con 5 righe ciascuna)
                    if (!dati.Any())
                    {
                        for (int sala = 1; sala <= 6; sala++)
                        {
                            var nomeSalaDefault = $"Sala {sala}";

                            // Colonna A: Sala (merge verticale)
                            worksheet.Cells[rigaCorrente, 1].Value = nomeSalaDefault;
                            worksheet.Cells[rigaCorrente, 1, rigaCorrente + 4, 1].Merge = true;
                            worksheet.Cells[rigaCorrente, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                            worksheet.Cells[rigaCorrente, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                            worksheet.Cells[rigaCorrente, 1].Style.Font.Bold = true;

                            // 5 righe per ogni sala
                            for (int riga = 0; riga < 5; riga++)
                            {
                                worksheet.Cells[rigaCorrente, 2].Value = "-";
                                worksheet.Cells[rigaCorrente, 3].Value = "-";
                                worksheet.Cells[rigaCorrente, 4].Value = "-";
                                worksheet.Cells[rigaCorrente, 5].Value = "-";
                                worksheet.Cells[rigaCorrente, 6].Value = "-";
                                worksheet.Cells[rigaCorrente, 7].Value = "-";
                                worksheet.Cells[rigaCorrente, 8].Value = "-";
                                worksheet.Cells[rigaCorrente, 9].Value = "-";

                                // Applica bordi (ora 9 colonne)
                                using (var range = worksheet.Cells[rigaCorrente, 1, rigaCorrente, 9])
                                {
                                    range.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                                    range.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                                    range.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                                    range.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                                }

                                rigaCorrente++;
                            }
                        }
                    }

                    // IMPOSTAZIONI DELLE COLONNE (ora 9 colonne totali)
                    worksheet.Column(1).Width = 20; // Sala
                    worksheet.Column(2).Width = 18; // Turno (From-To)
                    worksheet.Column(3).Width = 25; // Titolo Progetto
                    worksheet.Column(4).Width = 25; // Security Title
                    worksheet.Column(5).Width = 20; // Client
                    worksheet.Column(6).Width = 20; // Direttore
                    worksheet.Column(7).Width = 25; // Fonico/Resource
                    worksheet.Column(8).Width = 12; // Inizio
                    worksheet.Column(9).Width = 12; // Fine
                }

                // Se non ci sono dati per nessuna data, crea comunque un foglio
                if (!datiPerData.Any())
                {
                    var worksheet = package.Workbook.Worksheets.Add("Nessun Dato");
                    worksheet.Cells[1, 1].Value = $"Nessun dato trovato per il periodo {dataInizio:dd/MM/yyyy} - {dataFine:dd/MM/yyyy}";
                    worksheet.Cells[1, 1].Style.Font.Bold = true;
                    worksheet.Cells[1, 1].Style.Font.Size = 14;
                    worksheet.Column(1).Width = 50;
                }

                return package.GetAsByteArray();
            }
        }
        private byte[] OLD2_GeneraExcelReport(List<DynamicRecordsqlquery> dati, DateTime dataInizio, DateTime dataFine)
        {
            using (var package = new ExcelPackage())
            {
                // Raggruppa i dati per data
                var datiPerData = dati.GroupBy(d => Convert.ToDateTime(d["Data"]).Date)
                                     .OrderBy(g => g.Key);

                // Per ogni data, crea un foglio Excel
                foreach (var gruppoData in datiPerData)
                {
                    var data = gruppoData.Key;
                    var nomeFoglio = data.ToString("dd-MM-yyyy");
                    var datiGiorno = gruppoData.ToList();

                    // Crea un nuovo foglio
                    var worksheet = package.Workbook.Worksheets.Add(nomeFoglio);

                    // INTESTAZIONE (riga 1) - ora con 8 colonne
                    worksheet.Cells[1, 1].Value = "Sala";
                    worksheet.Cells[1, 2].Value = "Turno";
                    worksheet.Cells[1, 3].Value = "Titolo Progetto";
                    worksheet.Cells[1, 4].Value = "Security Title";
                    worksheet.Cells[1, 4].Value = "Client";
                    worksheet.Cells[1, 5].Value = "Direttore";
                    worksheet.Cells[1, 6].Value = "Fonico";
                    worksheet.Cells[1, 7].Value = "Inizio";
                    worksheet.Cells[1, 8].Value = "Fine";

                    // Formattazione dell'intestazione (ora 8 colonne)
                    using (var range = worksheet.Cells[1, 1, 1, 8])
                    {
                        range.Style.Font.Bold = true;
                        range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                        range.Style.Fill.BackgroundColor.SetColor(Color.LightBlue);
                        range.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                        range.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                        range.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                        range.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                        range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    }

                    // Raggruppa i dati per Studio (Sala)
                    var datiPerStudio = datiGiorno.GroupBy(d => d["Studio"]?.ToString() ?? "Sconosciuto")
                        .OrderBy(g =>
                        {
                            var studio = g.Key;

                            // Estrae il numero dal nome dello studio (es. "Adr 5" -> 5)
                            var parts = studio.Split(' ');
                            if (parts.Length >= 2 && int.TryParse(parts[parts.Length - 1], out int numero))
                            {
                                // Ordina prima per la parte testuale, poi per il numero
                                return $"{string.Join(" ", parts.Take(parts.Length - 1))} {numero:D3}";
                            }

                            // Se non riesce a estrarre il numero, usa l'ordinamento normale
                            return studio;
                        });

                    int rigaCorrente = 2;

                    foreach (var gruppoStudio in datiPerStudio)
                    {
                        var nomeStudio = gruppoStudio.Key;

                        // Ordina i dati dello studio per orario di inizio
                        var datiStudio = gruppoStudio.OrderBy(d =>
                        {
                            var fromTimeStr = d["From"]?.ToString();
                            if (string.IsNullOrEmpty(fromTimeStr)) return TimeSpan.Zero;

                            // Prova a parsare l'orario, gestendo diversi formati
                            if (TimeSpan.TryParse(fromTimeStr, out TimeSpan result))
                                return result;

                            // Se il parsing fallisce, prova a estrarre solo HH:MM
                            if (fromTimeStr.Length >= 5)
                            {
                                var timeOnly = fromTimeStr.Substring(0, 5);
                                if (TimeSpan.TryParse(timeOnly, out TimeSpan result2))
                                    return result2;
                            }

                            return TimeSpan.Zero;
                        }).ToList();

                        // Definisci il numero di righe per ogni sala (come nel template)
                        int righePerSala = Math.Max(5, datiStudio.Count); // Minimo 5 righe come nel template

                        // Colonna A: Sala (merge verticale per tutte le righe di questa sala)
                        worksheet.Cells[rigaCorrente, 1].Value = nomeStudio;
                        worksheet.Cells[rigaCorrente, 1, rigaCorrente + righePerSala - 1, 1].Merge = true;
                        worksheet.Cells[rigaCorrente, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                        worksheet.Cells[rigaCorrente, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                        worksheet.Cells[rigaCorrente, 1].Style.Font.Bold = true;

                        // Per ogni riga di questa sala
                        for (int i = 0; i < righePerSala; i++)
                        {
                            if (i < datiStudio.Count)
                            {
                                var dato = datiStudio[i];

                                // Colonna B: Turno (From - To)
                                var fromTime = dato["From"]?.ToString();
                                var toTime = dato["To"]?.ToString();

                                if (!string.IsNullOrEmpty(fromTime) && !string.IsNullOrEmpty(toTime))
                                {
                                    // Gestisce diversi formati di orario (HH:MM:SS o HH:MM)
                                    fromTime = FormatTime(fromTime);
                                    toTime = FormatTime(toTime);
                                    worksheet.Cells[rigaCorrente, 2].Value = $"{fromTime} - {toTime}";
                                }
                                else
                                {
                                    worksheet.Cells[rigaCorrente, 2].Value = "-";
                                }

                                // Colonna C: Titolo Progetto
                                worksheet.Cells[rigaCorrente, 3].Value = dato["Titolo"]?.ToString() ?? "-";

                                // Colonna D: Security Title (assumendo che sia un campo nei dati)
                                worksheet.Cells[rigaCorrente, 4].Value = dato["SecurityTitle"]?.ToString() ?? "-";

                                // Colonna E: Direttore
                                worksheet.Cells[rigaCorrente, 5].Value = dato["Director"]?.ToString() ?? "-";

                                // Colonna F: Fonico
                                worksheet.Cells[rigaCorrente, 6].Value = dato["Resource"]?.ToString() ?? "-";
                            }
                            else
                            {
                                // Se non ci sono abbastanza dati, lascia le celle vuote con "-"
                                worksheet.Cells[rigaCorrente, 2].Value = "-";
                                worksheet.Cells[rigaCorrente, 3].Value = "-";
                                worksheet.Cells[rigaCorrente, 4].Value = "-";
                                worksheet.Cells[rigaCorrente, 5].Value = "-";
                                worksheet.Cells[rigaCorrente, 6].Value = "-";
                            }

                            // Colonna G e H: Inizio e Fine - sempre vuote (da riempire a mano)
                            worksheet.Cells[rigaCorrente, 7].Value = "-";
                            worksheet.Cells[rigaCorrente, 8].Value = "-";

                            // Applica bordi a tutte le celle della riga (ora 8 colonne)
                            using (var range = worksheet.Cells[rigaCorrente, 1, rigaCorrente, 8])
                            {
                                range.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                                range.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                                range.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                                range.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                            }

                            rigaCorrente++;
                        }
                    }

                    // Se non ci sono dati, crea comunque una struttura base (6 sale con 5 righe ciascuna)
                    if (!dati.Any())
                    {
                        for (int sala = 1; sala <= 6; sala++)
                        {
                            var nomeSalaDefault = $"Sala {sala}";

                            // Colonna A: Sala (merge verticale)
                            worksheet.Cells[rigaCorrente, 1].Value = nomeSalaDefault;
                            worksheet.Cells[rigaCorrente, 1, rigaCorrente + 4, 1].Merge = true;
                            worksheet.Cells[rigaCorrente, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                            worksheet.Cells[rigaCorrente, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                            worksheet.Cells[rigaCorrente, 1].Style.Font.Bold = true;

                            // 5 righe per ogni sala
                            for (int riga = 0; riga < 5; riga++)
                            {
                                worksheet.Cells[rigaCorrente, 2].Value = "-";
                                worksheet.Cells[rigaCorrente, 3].Value = "-";
                                worksheet.Cells[rigaCorrente, 4].Value = "-";
                                worksheet.Cells[rigaCorrente, 5].Value = "-";
                                worksheet.Cells[rigaCorrente, 6].Value = "-";
                                worksheet.Cells[rigaCorrente, 7].Value = "-";
                                worksheet.Cells[rigaCorrente, 8].Value = "-";

                                // Applica bordi (ora 8 colonne)
                                using (var range = worksheet.Cells[rigaCorrente, 1, rigaCorrente, 8])
                                {
                                    range.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                                    range.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                                    range.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                                    range.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                                }

                                rigaCorrente++;
                            }
                        }
                    }

                    // IMPOSTAZIONI DELLE COLONNE (ora 8 colonne totali)
                    worksheet.Column(1).Width = 20; // Sala
                    worksheet.Column(2).Width = 18; // Turno (From-To)
                    worksheet.Column(3).Width = 25; // Titolo Progetto
                    worksheet.Column(4).Width = 25; // Security Title
                    worksheet.Column(5).Width = 20; // Direttore
                    worksheet.Column(6).Width = 25; // Fonico/Resource
                    worksheet.Column(7).Width = 12; // Inizio
                    worksheet.Column(8).Width = 12; // Fine
                }

                // Se non ci sono dati per nessuna data, crea comunque un foglio
                if (!datiPerData.Any())
                {
                    var worksheet = package.Workbook.Worksheets.Add("Nessun Dato");
                    worksheet.Cells[1, 1].Value = $"Nessun dato trovato per il periodo {dataInizio:dd/MM/yyyy} - {dataFine:dd/MM/yyyy}";
                    worksheet.Cells[1, 1].Style.Font.Bold = true;
                    worksheet.Cells[1, 1].Style.Font.Size = 14;
                    worksheet.Column(1).Width = 50;
                }

                return package.GetAsByteArray();
            }
        }
        private byte[] Old2GeneraExcelReport(List<DynamicRecordsqlquery> dati, DateTime dataInizio, DateTime dataFine)
        {
            using (var package = new ExcelPackage())
            {
                // Raggruppa i dati per data
                var datiPerData = dati.GroupBy(d => Convert.ToDateTime(d["Data"]).Date)
                                     .OrderBy(g => g.Key);

                // Per ogni data, crea un foglio Excel
                foreach (var gruppoData in datiPerData)
                {
                    var data = gruppoData.Key;
                    var nomeFoglio = data.ToString("dd-MM-yyyy");
                    var datiGiorno = gruppoData.ToList();

                    // Crea un nuovo foglio
                    var worksheet = package.Workbook.Worksheets.Add(nomeFoglio);

                    // INTESTAZIONE (riga 1) - senza colonna Progetto
                    worksheet.Cells[1, 1].Value = "Sala";
                    worksheet.Cells[1, 2].Value = "Turno";
                    worksheet.Cells[1, 3].Value = "Titolo Progetto";
                    worksheet.Cells[1, 3].Value = "Security Title";
                    worksheet.Cells[1, 4].Value = "Direttore";
                    worksheet.Cells[1, 5].Value = "Fonico";
                    worksheet.Cells[1, 6].Value = "Inizio";
                    worksheet.Cells[1, 7].Value = "Fine";

                    // Formattazione dell'intestazione
                    using (var range = worksheet.Cells[1, 1, 1, 7])
                    {
                        range.Style.Font.Bold = true;
                        range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                        range.Style.Fill.BackgroundColor.SetColor(Color.LightBlue);
                        range.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                        range.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                        range.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                        range.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                        range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    }

                    // Raggruppa i dati per Studio (Sala)
                    var datiPerStudio = datiGiorno.GroupBy(d => d["Studio"]?.ToString() ?? "Sconosciuto")
                        .OrderBy(g =>
                        {
                            var studio = g.Key;

                            // Estrae il numero dal nome dello studio (es. "Adr 5" -> 5)
                            var parts = studio.Split(' ');
                            if (parts.Length >= 2 && int.TryParse(parts[parts.Length - 1], out int numero))
                            {
                                // Ordina prima per la parte testuale, poi per il numero
                                return $"{string.Join(" ", parts.Take(parts.Length - 1))} {numero:D3}";
                            }

                            // Se non riesce a estrarre il numero, usa l'ordinamento normale
                            return studio;
                        });
                    // .OrderBy(g => g.Key);

                    int rigaCorrente = 2;

                    foreach (var gruppoStudio in datiPerStudio)
                    {
                        var nomeStudio = gruppoStudio.Key;

                        // Ordina i dati dello studio per orario di inizio
                        var datiStudio = gruppoStudio.OrderBy(d =>
                        {
                            var fromTimeStr = d["From"]?.ToString();
                            if (string.IsNullOrEmpty(fromTimeStr)) return TimeSpan.Zero;

                            // Prova a parsare l'orario, gestendo diversi formati
                            if (TimeSpan.TryParse(fromTimeStr, out TimeSpan result))
                                return result;

                            // Se il parsing fallisce, prova a estrarre solo HH:MM
                            if (fromTimeStr.Length >= 5)
                            {
                                var timeOnly = fromTimeStr.Substring(0, 5);
                                if (TimeSpan.TryParse(timeOnly, out TimeSpan result2))
                                    return result2;
                            }

                            return TimeSpan.Zero;
                        }).ToList();

                        // Definisci il numero di righe per ogni sala (come nel template)
                        int righePerSala = Math.Max(5, datiStudio.Count); // Minimo 5 righe come nel template

                        // CORREZIONE PROBLEMA 1: Usa nomeStudio invece di numeroSala
                        // Colonna A: Sala (merge verticale per tutte le righe di questa sala)
                        worksheet.Cells[rigaCorrente, 1].Value = nomeStudio; // <-- CORRETTO: era numeroSala
                        worksheet.Cells[rigaCorrente, 1, rigaCorrente + righePerSala - 1, 1].Merge = true;
                        worksheet.Cells[rigaCorrente, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                        worksheet.Cells[rigaCorrente, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                        worksheet.Cells[rigaCorrente, 1].Style.Font.Bold = true;

                        // Per ogni riga di questa sala
                        for (int i = 0; i < righePerSala; i++)
                        {
                            if (i < datiStudio.Count)
                            {
                                var dato = datiStudio[i];

                                // CORREZIONE PROBLEMA 2: Migliorato parsing degli orari
                                // Colonna B: Turno (From - To)
                                var fromTime = dato["From"]?.ToString();
                                var toTime = dato["To"]?.ToString();

                                if (!string.IsNullOrEmpty(fromTime) && !string.IsNullOrEmpty(toTime))
                                {
                                    // Gestisce diversi formati di orario (HH:MM:SS o HH:MM)
                                    fromTime = FormatTime(fromTime);
                                    toTime = FormatTime(toTime);
                                    worksheet.Cells[rigaCorrente, 2].Value = $"{fromTime} - {toTime}";
                                }
                                else
                                {
                                    worksheet.Cells[rigaCorrente, 2].Value = "-";
                                }

                                // Colonna C: Titolo Progetto
                                worksheet.Cells[rigaCorrente, 3].Value = dato["Titolo"]?.ToString() ?? "-";

                                // Colonna D: Direttore
                                worksheet.Cells[rigaCorrente, 4].Value = dato["Director"]?.ToString() ?? "-";

                                // Colonna E: Fonico
                                worksheet.Cells[rigaCorrente, 5].Value = dato["Resource"]?.ToString() ?? "-";
                            }
                            else
                            {
                                // Se non ci sono abbastanza dati, lascia le celle vuote con "-"
                                worksheet.Cells[rigaCorrente, 2].Value = "-";
                                worksheet.Cells[rigaCorrente, 3].Value = "-";
                                worksheet.Cells[rigaCorrente, 4].Value = "-";
                                worksheet.Cells[rigaCorrente, 5].Value = "-";
                            }

                            // Colonna F e G: Inizio e Fine - sempre vuote (da riempire a mano)
                            worksheet.Cells[rigaCorrente, 6].Value = "-";
                            worksheet.Cells[rigaCorrente, 7].Value = "-";

                            // Applica bordi a tutte le celle della riga
                            using (var range = worksheet.Cells[rigaCorrente, 1, rigaCorrente, 7])
                            {
                                range.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                                range.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                                range.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                                range.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                            }

                            rigaCorrente++;
                        }
                    }

                    // Se non ci sono dati, crea comunque una struttura base (6 sale con 5 righe ciascuna)
                    if (!dati.Any())
                    {
                        for (int sala = 1; sala <= 6; sala++)
                        {
                            var nomeSalaDefault = $"Sala {sala}";

                            // Colonna A: Sala (merge verticale)
                            worksheet.Cells[rigaCorrente, 1].Value = nomeSalaDefault; // <-- CORRETTO: era solo 'sala'
                            worksheet.Cells[rigaCorrente, 1, rigaCorrente + 4, 1].Merge = true;
                            worksheet.Cells[rigaCorrente, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                            worksheet.Cells[rigaCorrente, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                            worksheet.Cells[rigaCorrente, 1].Style.Font.Bold = true;

                            // 5 righe per ogni sala
                            for (int riga = 0; riga < 5; riga++)
                            {
                                worksheet.Cells[rigaCorrente, 2].Value = "-";
                                worksheet.Cells[rigaCorrente, 3].Value = "-";
                                worksheet.Cells[rigaCorrente, 4].Value = "-";
                                worksheet.Cells[rigaCorrente, 5].Value = "-";
                                worksheet.Cells[rigaCorrente, 6].Value = "-";
                                worksheet.Cells[rigaCorrente, 7].Value = "-";

                                // Applica bordi
                                using (var range = worksheet.Cells[rigaCorrente, 1, rigaCorrente, 7])
                                {
                                    range.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                                    range.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                                    range.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                                    range.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                                }

                                rigaCorrente++;
                            }
                        }
                    }

                    // IMPOSTAZIONI DELLE COLONNE (7 colonne totali)
                    worksheet.Column(1).Width = 20; // Sala - aumentata per contenere i nomi
                    worksheet.Column(2).Width = 18; // Turno (From-To)
                    worksheet.Column(3).Width = 25; // Titolo Progetto
                    worksheet.Column(4).Width = 20; // Direttore
                    worksheet.Column(5).Width = 25; // Fonico/Resource
                    worksheet.Column(6).Width = 12; // Inizio
                    worksheet.Column(7).Width = 12; // Fine
                }

                // Se non ci sono dati per nessuna data, crea comunque un foglio
                if (!datiPerData.Any())
                {
                    var worksheet = package.Workbook.Worksheets.Add("Nessun Dato");
                    worksheet.Cells[1, 1].Value = $"Nessun dato trovato per il periodo {dataInizio:dd/MM/yyyy} - {dataFine:dd/MM/yyyy}";
                    worksheet.Cells[1, 1].Style.Font.Bold = true;
                    worksheet.Cells[1, 1].Style.Font.Size = 14;
                    worksheet.Column(1).Width = 50;
                }

                return package.GetAsByteArray();
            }
        }

        // Metodo helper per formattare gli orari
        private string FormatTime(string timeString)
        {
            if (string.IsNullOrEmpty(timeString)) return "";

            // Se contiene secondi (HH:MM:SS), rimuovili
            if (timeString.Length > 5 && timeString.Count(c => c == ':') == 2)
            {
                return timeString.Substring(0, 5);
            }

            // Se è già nel formato HH:MM, restituiscilo così com'è
            if (timeString.Length == 5 && timeString.Count(c => c == ':') == 1)
            {
                return timeString;
            }

            // Prova a parsare come TimeSpan e riconvertire
            if (TimeSpan.TryParse(timeString, out TimeSpan ts))
            {
                return ts.ToString(@"hh\:mm");
            }

            return timeString; // Restituisce l'originale se non riesce a parsare
        }
        private byte[] OldGeneraExcelReport(List<DynamicRecordsqlquery> dati, DateTime dataInizio, DateTime dataFine)
        {
             
            using (var package = new ExcelPackage())
            {
                // Raggruppa i dati per data
                var datiPerData = dati.GroupBy(d => Convert.ToDateTime(d["Data"]).Date)
                                     .OrderBy(g => g.Key);

                // Per ogni data, crea un foglio Excel
                foreach (var gruppoData in datiPerData)
                {
                    var data = gruppoData.Key;
                    var nomeFoglio = data.ToString("dd-MM-yyyy");
                    var datiGiorno = gruppoData.ToList();

                    // Crea un nuovo foglio
                    var worksheet = package.Workbook.Worksheets.Add(nomeFoglio);

                    // INTESTAZIONE (riga 1) - senza colonna Progetto
                    worksheet.Cells[1, 1].Value = "Sala";
                    worksheet.Cells[1, 2].Value = "Turno";
                    worksheet.Cells[1, 3].Value = "Titolo Progetto";
                    worksheet.Cells[1, 4].Value = "Direttore";
                    worksheet.Cells[1, 5].Value = "Fonico";
                    worksheet.Cells[1, 6].Value = "Inizio";
                    worksheet.Cells[1, 7].Value = "Fine";

                    // Formattazione dell'intestazione
                    using (var range = worksheet.Cells[1, 1, 1, 7])
                    {
                        range.Style.Font.Bold = true;
                        range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                        range.Style.Fill.BackgroundColor.SetColor(Color.LightBlue);
                        range.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                        range.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                        range.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                        range.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                        range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    }

                    // Raggruppa i dati per Studio (Sala)
                    var datiPerStudio = datiGiorno.GroupBy(d => d["Studio"]?.ToString())
                                                 .OrderBy(g => g.Key);

                    int rigaCorrente = 2;
                    int numeroSala = 1;

                    foreach (var gruppoStudio in datiPerStudio)
                    {
                        var nomeStudio = gruppoStudio.Key;
                        var datiStudio = gruppoStudio.OrderBy(d => TimeSpan.Parse(d["From"]?.ToString() ?? "00:00:00")).ToList();

                        // Definisci il numero di righe per ogni sala (come nel template)
                        int righePerSala = Math.Max(5, datiStudio.Count); // Minimo 5 righe come nel template

                        // Colonna A: Sala (merge verticale per tutte le righe di questa sala)
                        worksheet.Cells[rigaCorrente, 1].Value = numeroSala;
                        worksheet.Cells[rigaCorrente, 1, rigaCorrente + righePerSala - 1, 1].Merge = true;
                        worksheet.Cells[rigaCorrente, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                        worksheet.Cells[rigaCorrente, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                        worksheet.Cells[rigaCorrente, 1].Style.Font.Bold = true;

                        // Per ogni riga di questa sala
                        for (int i = 0; i < righePerSala; i++)
                        {
                            if (i < datiStudio.Count)
                            {
                                var dato = datiStudio[i];

                                // Colonna B: Turno (From - To)
                                var fromTime = dato["From"]?.ToString();
                                var toTime = dato["To"]?.ToString();

                                if (!string.IsNullOrEmpty(fromTime) && !string.IsNullOrEmpty(toTime))
                                {
                                    // Rimuovi i secondi se presenti
                                    if (fromTime.Length > 5) fromTime = fromTime.Substring(0, 5);
                                    if (toTime.Length > 5) toTime = toTime.Substring(0, 5);
                                    worksheet.Cells[rigaCorrente, 2].Value = $"{fromTime} - {toTime}";
                                }
                                else
                                {
                                    worksheet.Cells[rigaCorrente, 2].Value = "-";
                                }

                                // Colonna C: Titolo Progetto
                                worksheet.Cells[rigaCorrente, 3].Value = dato["Titolo"]?.ToString() ?? "-";

                                // Colonna D: Direttore (era colonna E)
                                worksheet.Cells[rigaCorrente, 4].Value = dato["Director"]?.ToString() ?? "-";

                                // Colonna E: Fonico (era colonna F)
                                worksheet.Cells[rigaCorrente, 5].Value = dato["Resource"]?.ToString() ?? "-";
                            }
                            else
                            {
                                // Se non ci sono abbastanza dati, lascia le celle vuote con "-"
                                worksheet.Cells[rigaCorrente, 2].Value = "-";
                                worksheet.Cells[rigaCorrente, 3].Value = "-";
                                worksheet.Cells[rigaCorrente, 4].Value = "-";
                                worksheet.Cells[rigaCorrente, 5].Value = "-";
                            }

                            // Colonna F e G: Inizio e Fine - sempre vuote (da riempire a mano)
                            worksheet.Cells[rigaCorrente, 6].Value = "-";
                            worksheet.Cells[rigaCorrente, 7].Value = "-";

                            // Applica bordi a tutte le celle della riga
                            using (var range = worksheet.Cells[rigaCorrente, 1, rigaCorrente, 7])
                            {
                                range.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                                range.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                                range.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                                range.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                            }

                            rigaCorrente++;
                        }

                        numeroSala++;
                    }

                    // Se non ci sono dati, crea comunque una struttura base (6 sale con 5 righe ciascuna)
                    if (!dati.Any())
                    {
                        for (int sala = 1; sala <= 6; sala++)
                        {
                            // Colonna A: Sala (merge verticale)
                            worksheet.Cells[rigaCorrente, 1].Value = sala;
                            worksheet.Cells[rigaCorrente, 1, rigaCorrente + 4, 1].Merge = true;
                            worksheet.Cells[rigaCorrente, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                            worksheet.Cells[rigaCorrente, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                            worksheet.Cells[rigaCorrente, 1].Style.Font.Bold = true;

                            // 5 righe per ogni sala
                            for (int riga = 0; riga < 5; riga++)
                            {
                                worksheet.Cells[rigaCorrente, 2].Value = "-";
                                worksheet.Cells[rigaCorrente, 3].Value = "-";
                                worksheet.Cells[rigaCorrente, 4].Value = "-";
                                worksheet.Cells[rigaCorrente, 5].Value = "-";
                                worksheet.Cells[rigaCorrente, 6].Value = "-";
                                worksheet.Cells[rigaCorrente, 7].Value = "-";

                                // Applica bordi
                                using (var range = worksheet.Cells[rigaCorrente, 1, rigaCorrente, 7])
                                {
                                    range.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                                    range.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                                    range.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                                    range.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                                }

                                rigaCorrente++;
                            }
                        }
                    }

                    // IMPOSTAZIONI DELLE COLONNE (7 colonne totali)
                    worksheet.Column(1).Width = 8;  // Sala
                    worksheet.Column(2).Width = 18; // Turno (From-To)
                    worksheet.Column(3).Width = 25; // Titolo Progetto
                    worksheet.Column(4).Width = 20; // Direttore
                    worksheet.Column(5).Width = 25; // Fonico/Resource
                    worksheet.Column(6).Width = 12; // Inizio
                    worksheet.Column(7).Width = 12; // Fine

                    // AutoFit per migliorare la visualizzazione se necessario
                    // worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();
                }

                // Se non ci sono dati per nessuna data, crea comunque un foglio
                if (!datiPerData.Any())
                {
                    var worksheet = package.Workbook.Worksheets.Add("Nessun Dato");
                    worksheet.Cells[1, 1].Value = $"Nessun dato trovato per il periodo {dataInizio:dd/MM/yyyy} - {dataFine:dd/MM/yyyy}";
                    worksheet.Cells[1, 1].Style.Font.Bold = true;
                    worksheet.Cells[1, 1].Style.Font.Size = 14;
                    worksheet.Column(1).Width = 50;
                }

                return package.GetAsByteArray();
            }
        }
        

        private void CreaFoglioRiassuntivo(ExcelPackage package, List<DynamicRecordsqlquery> dati, DateTime dataInizio, DateTime dataFine)
        {
            var worksheet = package.Workbook.Worksheets.Add("Riepilogo");

            // Imposta il titolo
            worksheet.Cells[1, 1].Value = $"Riepilogo Report Turni dal {dataInizio:dd/MM/yyyy} al {dataFine:dd/MM/yyyy}";
            worksheet.Cells[1, 1, 1, 6].Merge = true;
            worksheet.Cells[1, 1].Style.Font.Bold = true;
            worksheet.Cells[1, 1].Style.Font.Size = 14;
            worksheet.Cells[1, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            // Imposta l'intestazione
            worksheet.Cells[3, 1].Value = "Servizio";
            worksheet.Cells[3, 2].Value = "Studio";
            worksheet.Cells[3, 3].Value = "Totale Sessioni";
            worksheet.Cells[3, 4].Value = "Totale Minuti";
            worksheet.Cells[3, 5].Value = "Totale Ore";

            // Formatta l'intestazione
            using (var range = worksheet.Cells[3, 1, 3, 5])
            {
                range.Style.Font.Bold = true;
                range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                range.Style.Fill.BackgroundColor.SetColor(Color.LightGray);
                range.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                range.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                range.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                range.Style.Border.Right.Style = ExcelBorderStyle.Thin;
            }

            // Raggruppa i dati per Servizio e Studio
            var datiRaggrupati = dati
                .GroupBy(d => new {
                    Servizio = d["Service"]?.ToString(),
                    Studio = d["Studio"]?.ToString()
                })
                .Select(g => new
                {
                    g.Key.Servizio,
                    g.Key.Studio,
                    TotaleSessioni = g.Sum(x => Convert.ToInt32(x["Sessioni"] ?? 0)),
                    TotaleMinuti = g.Sum(x => Convert.ToInt32(x["TotaleMinuti"] ?? 0))
                })
                .OrderBy(x => x.Servizio)
                .ThenBy(x => x.Studio)
                .ToList();

            // Aggiungi i dati
            int riga = 4;
            foreach (var dato in datiRaggrupati)
            {
                worksheet.Cells[riga, 1].Value = dato.Servizio;
                worksheet.Cells[riga, 2].Value = dato.Studio;
                worksheet.Cells[riga, 3].Value = dato.TotaleSessioni;
                worksheet.Cells[riga, 4].Value = dato.TotaleMinuti;

                // Calcola le ore totali
                TimeSpan ts = TimeSpan.FromMinutes(dato.TotaleMinuti);
                worksheet.Cells[riga, 5].Value = ts.ToString(@"hh\:mm");

                riga++;
            }

            // Aggiungi riga di totale
            if (riga > 4)
            {
                worksheet.Cells[riga, 1].Value = "TOTALE GENERALE";
                worksheet.Cells[riga, 1, riga, 2].Merge = true;
                worksheet.Cells[riga, 1].Style.Font.Bold = true;
                worksheet.Cells[riga, 3].Formula = $"SUM(C4:C{riga - 1})";
                worksheet.Cells[riga, 4].Formula = $"SUM(D4:D{riga - 1})";

                // Calcola il totale delle ore
                TimeSpan totaleOre = TimeSpan.FromMinutes(dati.Sum(d => Convert.ToInt32(d["TotaleMinuti"] ?? 0)));
                worksheet.Cells[riga, 5].Value = totaleOre.ToString(@"hh\:mm");
            }

            // Imposta la larghezza delle colonne
            worksheet.Column(1).Width = 20;
            worksheet.Column(2).Width = 25;
            worksheet.Column(3).Width = 15;
            worksheet.Column(4).Width = 15;
            worksheet.Column(5).Width = 15;

            // Applica bordi a tutti i dati
            using (var range = worksheet.Cells[3, 1, riga, 5])
            {
                range.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                range.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                range.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                range.Style.Border.Right.Style = ExcelBorderStyle.Thin;
            }
        }
    }

}
public class ReportTurniRiga
{
    public string Ufficio { get; set; }
    public string Servizio { get; set; }
    public string Studio { get; set; }
    public DateTime Data { get; set; }
    public int Sessioni { get; set; }
    public int TotaleMinuti { get; set; }
    public string TotaleOre { get; set; }
}

public class ReportTurniParametri
{
    [DataType(DataType.Date)]
    public DateTime DataInizio { get; set; }
    [DataType(DataType.Date)]
    public DateTime DataFine { get; set; }
    public int IdUfficio { get; set; }
}

//public class DynamicRecordsqlquery
//{
//    private Dictionary<string, object> _properties = new Dictionary<string, object>();

//    public object this[string name]
//    {
//        get { return _properties[name]; }
//        set { _properties[name] = value; }
//    }

//    public Dictionary<string, object> GetProperties()
//    {
//        return _properties;
//    }
//}
public class DynamicRecordsqlquery
{
    private Dictionary<string, object> _properties = new Dictionary<string, object>();

    public object this[string name]
    {
        get { return _properties.ContainsKey(name) ? _properties[name] : null; }
        set { _properties[name] = value; }
    }

    public Dictionary<string, object> GetProperties()
    {
        return _properties;
    }

    // Metodi di utilità per conversioni sicure
    public T GetValue<T>(string name, T defaultValue = default(T))
    {
        if (_properties.ContainsKey(name) && _properties[name] != null)
        {
            try
            {
                return (T)Convert.ChangeType(_properties[name], typeof(T));
            }
            catch
            {
                return defaultValue;
            }
        }
        return defaultValue;
    }

    public string GetString(string name, string defaultValue = "")
    {
        return GetValue(name, defaultValue);
    }

    public int GetInt(string name, int defaultValue = 0)
    {
        return GetValue(name, defaultValue);
    }

    public DateTime GetDateTime(string name, DateTime defaultValue = default(DateTime))
    {
        return GetValue(name, defaultValue);
    }
}
public class FilterModel
{
    public string what { get; set; }
    public string predicate { get; set; }
    public string value { get; set; }
}

