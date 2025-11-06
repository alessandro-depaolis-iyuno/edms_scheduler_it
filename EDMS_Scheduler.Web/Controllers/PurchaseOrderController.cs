using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Migrations;
using System.Data.SqlTypes;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Transactions;
using System.Web;
using System.Web.Mvc;
using System.Web.Script.Serialization;
using System.Web.Security;
using System.Xml.Serialization;
using DayPilot.Web.Mvc.Json;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;
using EDMS_Scheduler.Web.Infrastructure;
using Web.Infrastructure;

using Web.NAVRome;
using EDMS_Scheduler.Web.Controllers;
using EDMS_Scheduler.Web.Models;
using GleamTech.DocumentUltimate.AspNet;
using GleamTech.Examples;
using iTextSharp.text;
using iTextSharp.text.pdf;
using iTextSharp.text.pdf.parser;
using iTextSharp.tool.xml;
using Newtonsoft.Json;

using GleamTech.DocumentUltimate.AspNet.UI;

namespace EDMS_Scheduler.Web.Controllers
{
    [Authorize]
    public class PurchaseOrderController : Controller
    {
        private IEDMSUnitOfWork uow;
        public PurchaseOrderController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
            //  this.Rolesstring = string.Join(",",uow.Ruoli.Select(x=>x.Descrizione).ToArray());
        }
        //
        // GET: /PurchaseOrder/

        public ActionResult Index(string ViewType)
        {
            bool isactive = Convert.ToInt32(ViewType) == 1;
            List<PoListVM> result = new List<PoListVM>();

            List<PurchaseOrder> POs = uow.PurchaseOrders.Where(x => x.Active == isactive && x.IdPOStatus != (int)POStatusEnum.Cancelled).OrderBy(x => x.Creationdate).ToList();
            foreach (var po in POs)
            {
                PoListVM pol = new PoListVM();
                pol.IdPO = po.idPurchaseOder;

                pol.PONumber = po.PONumber;
                pol.Amount = po.Amount;
                if (po.Active)
                {
                    if (po.Customer == null)
                    {
                        pol.Subject = string.Empty;
                    }
                    else
                    {
                        pol.Subject =
                            uow.Clienti.Where(c => c.idClient == po.IdCustomer).SingleOrDefault().DescrizioneCliente;
                    }
                    pol.referringDate = null;
                }
                else
                {
                    if (po.IdVendor != null)
                    {
                        // uow.Vendor.Any(v => v.IdVendor == po.IdVendor))

                        pol.Subject = po.Isresource ? uow.Risorse.Where(r => r.idRisorsa == po.IdVendor).SingleOrDefault().Cognome + " " + uow.Risorse.Where(r => r.idRisorsa == po.IdVendor).SingleOrDefault().Nome : uow.Vendor.Where(v => v.IdVendor == po.IdVendor).SingleOrDefault().Description;
                    }
                    else
                    {
                        pol.Subject = string.Empty;
                    }
                    pol.referringDate = new DateTime(po.referringYear.Value, po.referringMonth.Value, 1);

                }
                //   pol.Creationdate = new DateTime(po.referringYear.Value, po.referringMonth.Value, 1);
                pol.Active = po.Active;
                result.Add(pol);
            }

            return View(result);
        }

        //
        // GET: /PurchaseOrder/Details/5

        public ActionResult Details(int id)
        {
            return View();
        }

        //
        // GET: /PurchaseOrder/Create

        public ActionResult Create()
        {
            POViewModel povm = new POViewModel();
            povm.PaymentTermsDay = 60;
            return View(povm);
        }

        //
        // POST: /PurchaseOrder/Create

        [HttpPost]
        public ActionResult Create(POViewModel po)
        {
            //    return View();
            try
            {
                if (!ModelState.IsValid)
                {
                    foreach (var val in ModelState.Values)
                    {
                        if (val.Errors.Count != 0)
                        {
                            foreach (var err in val.Errors)
                            {
                                ModelState.AddModelError(err.ErrorMessage, "There are some errors; please correct");

                            }
                        }
                    }


                }
                po.Active = po.PurchaseOrderType == 1;
                if (!po.Active && (po.referringMonth == null || po.referringYear == null))
                {

                    ModelState.AddModelError("Insert Month/Year", "There are some errors; please correct");
                    //  return View(po);
                }
                PONumber newponumber = new PONumber();
                PurchaseOrder por = new PurchaseOrder();
                using (TransactionScope tr = new TransactionScope())
                {
                    if (!po.Active)
                    {
                        if (uow.PONumber.Count() == 0)
                        {

                            newponumber.IntPONumber = 1;
                            newponumber.PO_Number = string.Format("IT{0}-PRO{1}", DateTime.Now.Year.ToString().Substring(3, 1),
                                newponumber.IntPONumber.ToString().PadLeft(4, '0'));
                            newponumber.CreationDate = DateTime.Now;

                        }
                        else
                        {
                            PONumber ponumber = uow.PONumber.OrderByDescending(o => o.IntPONumber).Take(1).SingleOrDefault();
                            newponumber.IntPONumber = ponumber.IntPONumber + 1;
                            newponumber.PO_Number = string.Format("IT7-PRO{0}",
                                newponumber.IntPONumber.ToString().PadLeft(4, '0'));
                            newponumber.CreationDate = DateTime.Now;
                        }
                        uow.PONumber.Add(newponumber);
                        int[] idresources = po.IdResources != null ? po.IdResources.TrimEnd('|').Split('|').ToArray().Select(int.Parse).ToArray() : null;
                        decimal[] resourcesamount = po.ResourcesAmount != null ? po.ResourcesAmount.TrimEnd('|').Split('|').ToArray().Select(decimal.Parse).ToArray() : null;

                        if (idresources != null && idresources.Count() > 0)
                        {
                            por.Resources = uow.Risorse.Where(x => idresources.Contains(x.idRisorsa)).ToList();
                            int res = 0;
                            foreach (decimal amount in resourcesamount)
                            {
                                POResourcesInfo poResourcesInfo = new POResourcesInfo();
                                poResourcesInfo.IdResource = idresources[res];
                                poResourcesInfo.Amount = amount;
                                por.POResourcesInfo.Add(poResourcesInfo);
                                res++;
                            }
                        }



                    }
                    por.Creationdate = DateTime.Now;
                    User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
                    por.IdUserCreation = user != null ? user.IdUtente : (int?)null;
                    por.PONumber = po.Active ? po.PONumber : newponumber.PO_Number;
                    por.Amount = po.Amount;
                    por.IdCustomer = po.IdCustomer;
                    por.IdVendor = po.IdVendor; //uow.Risorse.Any(x => x.idRisorsa == po.IdVendor)? uow.Risorse.Where(x => x.idRisorsa == po.IdVendor).SingleOrDefault().IdVendor: null;
                    if (po.IdProjects != null)
                    {
                        if (po.Active)
                        {
                            foreach (string idproject in po.IdProjects.Split(','))
                            {
                                int res = 0;
                                if (int.TryParse(idproject, out res))
                                {
                                    por.Projects.Add(uow.Progetti.Where(x => x.idProgetto == res).SingleOrDefault());

                                }
                            }
                        }
                        else
                        {
                            int[] idprojects = po.IdProjects.TrimEnd(',').Split(',').ToArray().Select(int.Parse).ToArray();
                            decimal[] prjsamount = po.ProjectsAmount.TrimEnd('|').Split('|').ToArray().Select(decimal.Parse).ToArray();
                            int[] qtys = po.qtys != null ? po.qtys.TrimEnd('|').Split('|').ToArray().Select(int.Parse).ToArray() : null;
                            string[] UoMs = po.UoMs != null ? po.UoMs.TrimEnd('|').Split('|').ToArray() : null;
                            decimal[] Unitprice = po.Unitprice != null ? po.Unitprice.TrimEnd('|').Split('|').ToArray().Select(decimal.Parse).ToArray() : null;
                            por.Projects = uow.Progetti.Where(p => idprojects.Contains(p.idProgetto)).ToList();

                            int res = 0;
                            foreach (decimal amount in prjsamount)
                            {
                                POProjectInfo poProjectInfo = new POProjectInfo();
                                poProjectInfo.IdProject = idprojects[res];
                                poProjectInfo.Amount = amount;
                                poProjectInfo.Qty = qtys[res];
                                poProjectInfo.UoM = UoMs[res];
                                poProjectInfo.Unitprice = Unitprice[res];
                                por.PoProjectInfo.Add(poProjectInfo);
                                res++;
                            }
                        }
                    }

                    por.IncludeVAT = po.IncludeVAT;
                    por.Description = po.Description;
                    por.IdPOStatus = (int)POStatusEnum.Draft;
                    por.PaymentTermsDay = po.PaymentTermsDay;
                    por.Active = po.Active;
                    por.PurchaseOrderType = po.Active ? 1 : 2;
                    por.referringMonth = po.referringMonth;
                    por.Isresource = po.Isresource;
                    por.referringYear = po.referringYear;
                    uow.PurchaseOrders.Add(por);
                    uow.Commit();
                    //newponumber.PO_Number = string.Format("{0}")
                    tr.Complete();
                }


                // TODO: Add insert logic here

                return Json(por.idPurchaseOder);
            }
            catch
            {
                return View();
            }
        }

        [HttpPost]
        public ActionResult InsertDoc(FormCollection form)
        {
            //  int idPo, HttpPostedFile fileupl, string[] filedata

            string[] descriptions = JsonConvert.DeserializeObject<string[]>(form["filedata"]);
            PurchaseOrder PO = uow.PurchaseOrders.Find(Convert.ToInt32(Request["idPo"]));
            int i = 0;
            foreach (var filename in Request.Files)
            {

                PoDocuments podoc = new PoDocuments();
                HttpPostedFileBase fileupl = Request.Files[filename.ToString()];
                podoc.Description = descriptions[i];
                podoc.FileName = filename.ToString();
                using (var binaryreader = new BinaryReader(fileupl.InputStream))
                {
                    podoc.File = binaryreader.ReadBytes(fileupl.ContentLength);
                }
                podoc.IdPurchaseOrder = PO.idPurchaseOder;
                //PO.Documents.Add(podoc);
                // uow.PoDocuments.AddOrUpdate(podoc);
                PO.Documents.Add(podoc);
                i++;
            }


            uow.PurchaseOrders.AddOrUpdate(PO);
            uow.Commit();
            
            return Json("ok");
        }

        public ActionResult ViewDocument(int IdDoc)
        {
            ViewBag.IdDoc = IdDoc;
            return View();
        }
        public ActionResult DocumentViewerPartialView(int iddoc)
        {
            var documentViewer = GetDocumentViewerModel(iddoc);

            return PartialView(documentViewer);
        }
        private DocumentViewer GetDocumentViewerModel(int IdDoc)
        {
            PoDocuments podoc = uow.PoDocuments.Where(d => d.IdPoDocument == IdDoc).SingleOrDefault();
            var documentViewer = new DocumentViewer
            {
                Width = 800,
                Height = 600,
                Resizable = true,
                Document = "~/App_Data/ExampleFiles/Default.pdf",
                DocumentSource = new DocumentSource(new DocumentInfo(IdDoc.ToString(),podoc.FileName),podoc.File )
            };

            return documentViewer;
        }
        //
        // GET: /PurchaseOrder/Edit/5

        

        public ActionResult Edit(int id)
        {
    
            PurchaseOrder po = uow.PurchaseOrders.Include(p => p.UserCreation).Include(p => p.PoProjectInfo.Select(poo => poo.Progetto)).Include(p => p.POResourcesInfo.Select(poo => poo.Risorsa)).Where(p => p.idPurchaseOder == id).SingleOrDefault();
            POViewModel povm = new POViewModel();
            povm.Active = po.Active;
            povm.PONumber = po.PONumber;
            povm.Amount = po.Amount;
            povm.VMCustomer = po.Active ? po.Customer.DescrizioneCliente : null;
            povm.Vendor = po.Vendor;
            povm.VMVendor = po.Active ? null : uow.Vendor.Find(po.IdVendor).Description;
            povm.referringMonth = po.referringMonth;
            povm.referringYear = po.referringYear;
            povm.Description = po.Description;
            povm.IncludeVAT = po.IncludeVAT;
            povm.IdPOStatus = po.IdPOStatus;
            povm.PurchaseOrderType = po.PurchaseOrderType;
            povm.IncludeVAT = po.IncludeVAT;
            povm.Documents = po.Documents;
            povm.UserCreation = po.UserCreation;
            povm.Creationdate = po.Creationdate;
            povm.idPurchaseOder = po.idPurchaseOder;
            povm.Projects = po.Projects;
            povm.POResourcesInfo = po.POResourcesInfo;
            povm.PoProjectInfo = po.PoProjectInfo;
            povm.Resources = po.Resources;
            var status = uow.PoStatus.Select(s => new SelectListItem() { Text = s.Description, Value = s.idPOStatus.ToString(), Selected = s.idPOStatus == po.IdPOStatus }).ToList();
            SelectList statusList = new SelectList(status, "Value", "Text");
            ViewBag.statuslist = statusList;
            ViewBag.enabled = true;
            if (povm.IdPOStatus > 1)
            {
                ViewBag.enabled = User.IsInRole("Super User") || User.IsInRole("SuperUser");
            }

            return View(povm);
        }

        //
        // POST: /PurchaseOrder/Edit/5

        [HttpPost]
        public ActionResult Edit(int? id, POViewModel po)
        {
            try
            {

                PurchaseOrder oldpo = uow.PurchaseOrders.Where(p => p.idPurchaseOder == po.idPurchaseOder).SingleOrDefault();
                if (oldpo.IdPOStatus == (int)POStatusEnum.Draft)
                {
                    oldpo.IdPOStatus = po.IdPOStatus;
                    oldpo.IncludeVAT = po.IncludeVAT;

                }

                uow.PurchaseOrders.AddOrUpdate(oldpo);
                uow.Commit();
                return Json("");
            }
            catch
            {
                return View();
            }
        }

        //
        // GET: /PurchaseOrder/Delete/5



        //
        // POST: /PurchaseOrder/Delete/5

        [HttpPost]

        public ActionResult Delete(int id)
        {
            try
            {

                string[] rolesArray = System.Web.Security.Roles.GetRolesForUser();
                // TODO: Add delete logic here

                PurchaseOrder po = uow.PurchaseOrders.Find(id);
                if (po.IdPOStatus == (int)POStatusEnum.Draft || User.IsInRole("SuperUser"))
                {
                    po.IdPOStatus = (int)POStatusEnum.Cancelled;
                    uow.PurchaseOrders.AddOrUpdate(po);
                    uow.Commit();
                    return Json("Item Deleted");
                }
                else
                {
                    return Json("User cannot delete item");
                }
                //   return RedirectToAction("Index");7

            }
            catch
            {
                return View();
            }
        }

        public ActionResult GetCustomerList(string query)
        {
            var response =
                uow.Clienti.Where(r => r.DescrizioneCliente.Contains(query))
                    .Select(r => new Autocomplete()
                    {
                        Name = r.DescrizioneCliente,
                        Id = r.idClient
                    });



            return Json(response, JsonRequestBehavior.AllowGet);

        }
        public ActionResult GetResourcesList(string query)
        {

            List<Vendor> vendors = uow.Vendor.ToList();
            User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
            if (user.IdOffice == null)
            {
                user.IdOffice = 1;
            }
            Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();
            var resources =
                uow.Risorse.Where(r => r.Active && (r.Cognome.Contains(query) || r.Nome.Contains(query)))
                    .Select(r => new Autocomplete()
                    {
                        Name = r.Cognome + " " + r.Nome,
                        Id = r.idRisorsa
                    });

            var response = office != null ?
                    vendors.Where(r => (r.Description.ToUpper().Contains(query.ToUpper()) || r.VendorNo.ToUpper().Contains(query.ToUpper())) && !r.Deleletd && r.IdOffice == office.IdOffice).Take(20)
                    .Select(r => new Autocomplete()
                    {
                        Name = r.VendorNo + " - " + r.Description,
                        Id = r.IdVendor
                    }) :
                     vendors.Where(r => (r.Description.ToUpper().Contains(query.ToUpper()) || r.VendorNo.ToUpper().Contains(query.ToUpper())) && !r.Deleletd).Take(20)
                    .Select(r => new Autocomplete()
                    {
                        Name = r.VendorNo + " - " + r.Description,
                        Id = r.IdVendor
                    });
            var tmprisorse =
                uow.Risorse.Where(r => r.Cognome.Contains(query) || r.Nome.Contains(query))
                    .Take(20);
            List<Autocomplete> tmpList = new List<Autocomplete>();
            foreach (var r in tmprisorse)
            {
                Autocomplete a = new Autocomplete();
                a.Id = r.idRisorsa;
                var vendor = r.IdVendor != null ? vendors.Where(v => v.IdVendor == r.IdVendor).SingleOrDefault() : null;
                a.Name = vendor != null
                    ? r.Cognome + " " + r.Nome + "(Soc: " + vendor.Description + ")"
                    : r.Cognome + " " + r.Nome;
                tmpList.Add(a);
            }

            //var response = resources.Union(vendors);
            return Json(response.Union(tmpList), JsonRequestBehavior.AllowGet);

        }
        public ActionResult GetVendorList(string query)
        {
            var response =
                uow.Vendor.Where(r => r.Description.Contains(query) || r.VendorNo.Contains(query))
                    .Select(r => new Autocomplete()
                    {
                        Name = r.Description,
                        Id = r.IdVendor
                    });



            return Json(response, JsonRequestBehavior.AllowGet);

        }

        public ActionResult GeProjectList(string query)
        {
            User user = uow.Utenti.Where(u => u.Attivo && u.UserName == System.Web.HttpContext.Current.User.Identity.Name).SingleOrDefault();
            Office office = uow.Offices.Where(o => o.IdOffice == user.IdOffice).SingleOrDefault();
            var response = office == null ? uow.Progetti.Where(p => p.Titolo.Contains(query) && p.IsActive).Select(p => new Autocomplete2()
            {
                Name = p.Titolo,
                Id = p.idProgetto,
                IdTemp = p.idClient
            }) :
             uow.Progetti.Where(p => p.Titolo.Contains(query) && p.IsActive && p.IdOffice == office.IdOffice).Select(p => new Autocomplete2()
             {
                 Name = p.Titolo,
                 Id = p.idProgetto,
                 IdTemp = p.idClient
             });
            return Json(response, JsonRequestBehavior.AllowGet);

        }
        public ActionResult GetVendorNORome()
        {

            BPM_WS vendorRome = new BPM_WS();
            vendorRome.Credentials = new NetworkCredential("bpm_prod_ws", "3ucEp8PH", "EU");
            vendorRome.Timeout = 1000000000;

            prefix[] ap;

            return View();

        }

        [AllowAnonymous]
        public FileResult DownloadPO(int idpo)
        {
            //   PurchaseOrder po = uow.PurchaseOrders.Where(x => x.idPurchaseOder == idpo).FirstOrDefault();
            PurchaseOrder po = uow.PurchaseOrders.Include(p => p.UserCreation).Include(p => p.PoProjectInfo.Select(poo => poo.Progetto)).Include(p => p.POResourcesInfo.Select(poo => poo.Risorsa)).Where(p => p.idPurchaseOder == idpo).SingleOrDefault();
            if (po == null)
            {
                throw new Exception();
            }
            //var subject = po.Active ? null : uow.Risorse.Where(r => r.IdVendor == po.IdVendor.Value).SingleOrDefault();
            int idricerca = po.Active ? po.IdCustomer.Value : po.IdVendor.Value;// uow.Risorse.Where(r => r.idRisorsa == po.IdVendor.Value).SingleOrDefault().idRisorsa;
            int[] idsricerca = po.Resources.Count > 0 ? po.Resources.Select(xx => xx.idRisorsa).ToArray() : null;
            if (!po.Active)
            {
                int[] idprjs = new[] { 0 };
                if (po.POResourcesInfo.Count > 0)
                {
                    var idresoruces = po.POResourcesInfo.Select(x => x.IdResource).ToArray();
                    idprjs = uow.TimeLines.Where(
                        t =>
                            t.StartDate.Year == po.referringYear.Value && t.StartDate.Month == po.referringMonth.Value &&
                            idresoruces.Contains(t.idRisorsa.Value)).Select(t => t.idProgetto).ToArray();

                }
                if (po.PoProjectInfo.Count > 0)
                {
                    idprjs = po.PoProjectInfo.Select(x => x.IdProject).ToArray();
                }


                var prjs = uow.Progetti.Include(p => p.TimeLines).Where(p => idprjs.Contains(p.idProgetto) && p.IsActive);
                po.Projects = prjs.ToList();
                int? idvendor = po.IdVendor != null ? po.IdVendor : null;// uow.Risorse.Where(r => r.idRisorsa == idricerca).SingleOrDefault().IdVendor;
                po.Vendor = idvendor == null ? po.Vendor :
                    uow.Vendor.Where(
                        x => x.IdVendor == idvendor.Value).SingleOrDefault();

            }
            else
            {
                var idprjs =
                    uow.TimeLines.Where(
                        t =>
                            t.StartDate.Year == po.referringYear.Value && t.StartDate.Month == po.referringMonth.Value).Select(t => t.idProgetto).ToArray();

                po.Projects = uow.Progetti.Where(p => p.IsActive && idprjs.Contains(p.idProgetto) && p.idClient == idricerca).ToList();


            }
            //po.Projects = !po.Active
            //    ? uow.Progetti.Include(p=>p.TimeLines).Where(
            //        p =>
            //            p.TimeLines.Any(
            //                x =>
            //                    x.StartDate.Month == po.referringMonth && x.StartDate.Year == po.referringYear &&
            //                    x.idRisorsa == idricerca)).ToList()
            //    : uow.Progetti.Include(p => p.TimeLines).Where(
            //        p =>
            //            p.TimeLines.Any(
            //                x =>
            //                    x.StartDate.Month == po.referringMonth && x.StartDate.Year == po.referringYear
            //                    ) && p.idClient == idricerca).ToList();

            //string fname = Server.MapPath("/Temp//PO_" + po.PONumber.ToString() + "" + Guid.NewGuid().ToString() + "PO_" +
            //                   po.PONumber.ToString() + ".pdf");
            string fileName = string.Format("PO_{0}_{1}.pdf", po.PONumber.ToString(),
            Guid.NewGuid().ToString());
            string fname = System.IO.Path.GetTempPath() + fileName;
            Byte[] bytesf;
            using (var ms = new MemoryStream())
            {

                //Create an iTextSharp Document which is an abstraction of a PDF but **NOT** a PDF
                using (var doc = new Document())
                {
                    using (var writer = PdfWriter.GetInstance(doc, ms))
                    {
                        doc.Open();
                        using (var srHtml = new StringReader(RenderViewToString("DownloadPassiveInvoice", po)))
                        {

                            //Parse the HTML
                            iTextSharp.tool.xml.XMLWorkerHelper.GetInstance().ParseXHtml(writer, doc, srHtml);
                        }
                        doc.Close();

                    }
                }
                bytesf = ms.ToArray();
            }
            //var testFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), fname);
            System.IO.File.WriteAllBytes(fname, bytesf);
            //using (MemoryStream stream = new MemoryStream())
            //{
            //    StringReader sr = new StringReader(RenderViewToString("DownloadPassiveInvoice", po));
            //    Document pdfdoc = new Document(PageSize.A4, 8f, 8f, 10f, 10f);
            //    PdfWriter writer = PdfWriter.GetInstance(pdfdoc, stream);
            //    var totpages = pdfdoc.PageNumber.ToString();
            //    pdfdoc.Open();
            //    XMLWorkerHelper.GetInstance().ParseXHtml(writer, pdfdoc, sr);



            //    pdfdoc.Close();

            //    FileStream fs = System.IO.File.Create(fname, (int)stream.Length);

            //    byte[] bytesinstream = new byte[stream.Length];
            //    stream.Read(bytesinstream, 0, bytesinstream.Length);
            //    fs.Write(bytesinstream, 0, bytesinstream.Length);
            //    fs.Close();
            //    fs.Dispose();


            //}
            byte[] bytes = System.IO.File.ReadAllBytes(fname);
            Font blackFont = FontFactory.GetFont("Arial", 10, Font.NORMAL, BaseColor.BLACK);
            using (MemoryStream stream = new MemoryStream())
            {
                PdfReader reader = new PdfReader(bytes);
                using (PdfStamper stamper = new PdfStamper(reader, stream))
                {
                    int pages = reader.NumberOfPages;
                    for (int i = 1; i <= pages; i++)
                    {
                        ColumnText.ShowTextAligned(stamper.GetUnderContent(i), Element.ALIGN_RIGHT, new Phrase("Page " + i.ToString()), 568f, 15f, 0);


                    }
                }
                return File(stream.ToArray(), "application/pdf", "PO_" + po.PONumber.ToString() + ".pdf");

            }
        }

        public ActionResult DownloadPassiveInvoice(int idpo)
        {
            PurchaseOrder po = uow.PurchaseOrders.Where(x => x.idPurchaseOder == idpo).FirstOrDefault();

            return View(po);
        }

        public string RenderViewToString(string ViewName, object model)
        {
            ViewData.Model = model;
            using (var sw = new StringWriter())
            {
                var viewresult = ViewEngines.Engines.FindPartialView(ControllerContext, ViewName);
                var viewContext = new ViewContext(ControllerContext, viewresult.View, ViewData, TempData, sw);
                viewresult.View.Render(viewContext, sw);
                viewresult.ViewEngine.ReleaseView(ControllerContext, viewresult.View);
                return sw.GetStringBuilder().ToString();

            }
        }

        public FileResult Download(string id)
        {
            int iddoc = 0;

            if (int.TryParse(id, out iddoc))
            {
                //Convert.ToInt32(id);

                PoDocuments podoc = uow.PoDocuments.Where(pdoc => pdoc.IdPoDocument == iddoc).SingleOrDefault();

                return File(podoc.File, "application/octet-stream", podoc.FileName);
            }
            else
            {
                return null;
            }

        }
        [HttpPost]
        public JsonResult getResourcesForVendor(string idvendor)
        {
            int id = Convert.ToInt32(idvendor);
            var risorse = uow.Risorse.Where(r => r.IdVendor == id && r.Active).ToList().Select(x => new
            {
                IdRisorsa = x.idRisorsa,
                Cognome = x.Cognome,
                Nome = x.Nome
            });
            return Json(risorse);
        }



        public ActionResult deleteduplicate()
        {
            List<PaymentLine> pls = uow.PaymentLines.ToList();
            foreach (PaymentLine p in pls)
            {
                var lista =
                    uow.PaymentLines.Where(
                        pp =>
                            pp.NavisionCode == p.NavisionCode && pp.IdProject == p.IdProject &&
                            pp.Progressive == p.Progressive && pp.IdPaymentLine != p.IdPaymentLine)
                        .ToList();
                if (lista.Count > 0)
                {
                    foreach (var premove in lista)
                    {
                        uow.PaymentLines.Remove(premove);
                        uow.Commit();
                        //pls.Remove(premove);
                    }
                }
            }

            return Json("");
        }
        //public JsonResult DownloadPassiveIvoice(int idpo)
        //{
        //    PurchaseOrder po = uow.PurchaseOrders.Find(idpo);

        //    string pdftemplate = Server.MapPath("/Templates//PO template.pdf");
        //    string newFile = Server.MapPath("/Temp//PO_" + po.PONumber + ".pdf");
        //    PdfReader pdfReader = new PdfReader(pdftemplate);
        //    using (MemoryStream ms = new MemoryStream())
        //    {
        //        using (PdfStamper pdfStamper = new PdfStamper(pdfReader, ms, '\0', true))
        //        {
        //            AcroFields pdfformFields = pdfStamper.AcroFields;
        //            pdfformFields.SetField("PONumnber", po.PONumber);
        //        }
        //        base.Response.AddHeader("content-disposition", "attachment;filename=" + "PO_"+po.PONumber+".pdf");
        //        base.Response.Charset = "";
        //        base.Response.ContentType = "application/vnd.ms-excel";
        //        StringWriter writer = new StringWriter();
        //        base.Response.BinaryWrite(ms.ToArray());
        //        base.Response.End();
        //    }

        //    //   PdfStamper pdfStamper = new PdfStamper(pdfReader,new FileStream(newFile,FileMode.Create));


        //    return Json("");
        //}


    }
}

namespace EDMS_Scheduler.Web.Controllers
{
    public class PoListVM
    {
        public int IdPO { get; set; }
        public string PONumber { get; set; }


        //1=Attivo o 2=Passivo
        public int PurchaseOrderType { get; set; }


        public string Subject { get; set; }

        public decimal Amount { get; set; }

        public int IdPOStatus { get; set; }

        public string POStatus { get; set; }

        public DateTime? referringDate { get; set; }

        public int? referringMonth { get; set; }
        public int? referringYear { get; set; }


        public int PaymentTermsDay { get; set; }
        public string Description { get; set; }

        public bool IncludeVAT { get; set; }

        public bool Active { get; set; }
        public DateTime Creationdate { get; set; }



    }
}
