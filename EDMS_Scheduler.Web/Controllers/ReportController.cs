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
 


using Elmah;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Data;
using EDMS_Scheduler.Web;
using EDMS_Scheduler.Web.Models;
using Web.KPIInfo;
using System.Data.SqlClient;
using WebMatrix.Data;


namespace EDMS_Scheduler.Web.Controllers
{
    [Authorize]
    [InitializeSimpleMembership]
    [Authorize(Roles = "SuperUser,Administrator")]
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
                    decimal decimale=0;
                    plvm.Amount = decimal.TryParse(amt,out decimale) ? Convert.ToDecimal(amt):0;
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
            return RedirectToAction("Upl",pls);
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
                ErrorLog.GetDefault(System.Web.HttpContext.Current).Log(new Error(exception));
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
            var query = @"SELECT 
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
FROM EDMS_SCHEDULER.dbo.Timelines AS t 
INNER JOIN EDMS_SCHEDULER.dbo.Laboratori AS l 
    ON l.idLaboratorio = t.idLaboratorio
INNER JOIN EDMS_SCHEDULER.dbo.Services AS s 
    ON s.IdService = l.IdService 
INNER JOIN EDMS_SCHEDULER.dbo.Offices AS osch 
    ON osch.IdOffice = l.IdOffice
INNER JOIN EDMS_SCHEDULER.dbo.Progetti AS p 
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
            //        $"StudioHours_{startDate:yyyyMMdd}_{endDate:yyyyMMdd}.xlsx"
            //    );
            //}
        }

    }
    public class DynamicRecordsqlquery
    {
        private Dictionary<string, object> _properties = new Dictionary<string, object>();

        public object this[string name]
        {
            get { return _properties[name]; }
            set { _properties[name] = value; }
        }

        public Dictionary<string, object> GetProperties()
        {
            return _properties;
        }
    }

    public class FilterModel
    {
        public string what { get; set; }
        public string predicate { get; set; }
        public string value { get; set; }
    }
}
