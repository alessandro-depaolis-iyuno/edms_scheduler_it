using EDMS_Scheduler.Web.Controllers;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http.Headers;
using System.Net.Http;
using System.Net;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.Services.Protocols;
using EDMS_Scheduler.Web.BC_PROD;
using static EDMS_Scheduler.Web.Infrastructure.BCHelper;
 
using System.ComponentModel.DataAnnotations;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public class BCHelper
    {
        search s = new search();
        prefix p = new prefix();
        Responces p_responce = new Responces();
        public string GetAccessToken(HttpClient client)
        {
            try
            {
                // URL dell'endpoint per ottenere l'access token
                string tokenUrl = "https://login.microsoftonline.com/2474247c-aa32-48ba-b9a0-38e470449497/oauth2/v2.0/token";

                // Costruisci i parametri richiesti
                var parameters = new Dictionary<string, string>
            {
                { "client_id", "638e4687-7765-45e6-8844-df4d41ef2202" },
                { "scope", "https://api.businesscentral.dynamics.com/.default" },
                //{ "client_secret", "zK_8Q~FtddPH6C_1RelCWR.qgf8mRbyTiAp4dcM_" },
                 { "client_secret", "huM8Q~hS~2FU6nBFpJNs3~45TGv3BVeVbU1l.c7c" },
                { "grant_type", "client_credentials" }
            };



                // Crea una richiesta HTTP POST
                var request = new HttpRequestMessage(HttpMethod.Post, tokenUrl)
                {
                    Content = new FormUrlEncodedContent(parameters)
                };



                // Aggiungi l'header Content-Type
                request.Content.Headers.Clear();
                request.Content.Headers.Add("Content-Type", "application/x-www-form-urlencoded");

                System.Net.ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls12;

                // Esegui la richiesta HTTP in modo sincrono
                HttpResponseMessage response = client.SendAsync(request).Result;



                if (response.IsSuccessStatusCode)
                {
                    // Leggi il contenuto della risposta
                    string content = response.Content.ReadAsStringAsync().Result;



                    // Deserializza la risposta JSON per estrarre il token bearer
                    var responseJson = Newtonsoft.Json.JsonConvert.DeserializeObject<BearerTokenResponse>(content);
                    return responseJson?.Access_Token;
                }
                else
                {
                    Console.WriteLine("Errore nella richiesta HTTP per l'access token.");
                    return null;
                }
            }
            catch (Exception ex)
            {

                throw;
            }

        }

        public string Getwsdl()
        {
            //string wsdlurl = $"https://api.businesscentral.dynamics.com/v2.0/2474247c-aa32-48ba-b9a0-38e470449497/ITALYDev/WS/32451%20SDI%20Media%20Italia%20SRL/Codeunit/BPM_WS";
            string wsdlurl = $"https://api.businesscentral.dynamics.com/v2.0/2474247c-aa32-48ba-b9a0-38e470449497/EMEAPROD/WS/32451%20SDI%20Media%20Italia%20SRL/Codeunit/BPM_WS";
            wsdlurl = $"https://api.businesscentral.dynamics.com/v2.0/2474247c-aa32-48ba-b9a0-38e470449497/ITALYPROD/WS/324511%20SDI%20Media%20Italia%20SRL/Codeunit/BPM_WS";


            var bearerToken = GetAccessToken(new HttpClient());
            System.Net.ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls12;
            try
            {
                using (var client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);

                    HttpResponseMessage response = client.GetAsync(wsdlurl).Result;

                    if (response.IsSuccessStatusCode)
                    {
                        var test = response.Content.ReadAsStringAsync();
                        string content = response.Content.ReadAsStringAsync().Result;
                        string destinationFile = "";
                        if (wsdlurl.ToUpper().Contains("PrePROD"))
                        {
                            destinationFile = HttpContext.Current.Server.MapPath("~/WSDLFiles/Preprod_IT_WSDL.WSDL");
                        }
                        else if (wsdlurl.ToUpper().Contains("UAT"))
                        {
                            destinationFile = HttpContext.Current.Server.MapPath("~/WSDLFiles/EMEAUAT_IT_WSDL.WSDL");
                        }
                        else if (wsdlurl.ToUpper().Contains("PROD"))
                        {
                            destinationFile = HttpContext.Current.Server.MapPath("~/WSDLFiles/EMEAPROD_IT_WSDL.WSDL");
                        }
                        else if (wsdlurl.ToUpper().Contains("DEV"))
                        {
                            destinationFile = HttpContext.Current.Server.MapPath($"~/WSDLFiles/BCDEV_IT_WSDL2_bp.WSDL");
                        }
                        try
                        {
                            StreamWriter writer = new StreamWriter(destinationFile);

                            // Scrivere il contenuto della stringa nel file di destinazione.
                            writer.Write(content);

                            // Chiudere l'oggetto StreamWriter.
                            writer.Close();
                        }
                        catch (IOException iox)
                        {
                            Console.WriteLine(iox.Message);
                        }

                    }
                    else
                    {
                        Console.WriteLine($"Error: {response.StatusCode}");

                    }
                }
            }
            catch (Exception ex)
            {

                throw;
            }


            return new JavaScriptSerializer().Serialize("");
        }


        //GetEis
        //public List<resultEI> GetEis()
        //{
        //    string bearertoken = GetAccessToken(new HttpClient());
        //    MyWebServiceClientWithBearerToken webservice = new MyWebServiceClientWithBearerToken(bearertoken);
        //    List<resultEI> resultEIs = new List<resultEI>();
        //    BC_PROD.OutputElectronicDocumentMgm OutputElectronicDocumentMgm = new BC_PROD.OutputElectronicDocumentMgm();
        //    webservice.Credentials = new NetworkCredential("bpm_prod_ws", "3ucEp8PH", "EU");
        //    webservice.Timeout = 1000000000;
        //    DateTime limit = new DateTime(2020, 1, 1);
        //    double reref = 0;
        //    DateTime pastmonth = DateTime.Now.AddMonths(-2);
        //    DateTime past = new DateTime(pastmonth.Year, pastmonth.Month, 1);
        //    p.fieldName = "Input Receipt Date";

        //    //string test = DataBinder.Eval(row.DataItem, "codice_fiscale").ToString();
        //    //fiscalcodeprocessed.Add(DataBinder.Eval(row.DataItem, "codice_fiscale").ToString());
        //    //p.Text = new string[] { DataBinder.Eval(row.DataItem, "codice_fiscale").ToString() };
        //    p.Text = new string[] { past.ToString("yyyyMMdd") + ".." };
        //    s.prefix = new prefix[] { p };

        //    // string networkPath = @"\\Sm-pl-fs-01\MDMS\FE\PROD\945\in";
        //    webservice.getElectronicDocumentByPrefix(s, ref OutputElectronicDocumentMgm);//.GetElectronicDocumentByPrefix(s, ref OutputElectronicDocumentMgm);

        //    var ouptut = OutputElectronicDocumentMgm.OutputElectronicDocument.OrderBy(x => x.InputReceiptDate)
        //        .Where(x => !double.TryParse(x.CodiceFiscale, out reref) && !string.IsNullOrEmpty(x.CodiceFiscale)).ToList();

        //    var company = OutputElectronicDocumentMgm.OutputElectronicDocument.OrderBy(x => x.InputReceiptDate)
        //        .Where(x => double.TryParse(x.CodiceFiscale, out reref)).ToList();
        //    var wrongcf = OutputElectronicDocumentMgm.OutputElectronicDocument.OrderBy(x => x.InputReceiptDate)
        //        .Where(x => string.IsNullOrEmpty(x.CodiceFiscale)).ToList();
        //    var wrongimporto = OutputElectronicDocumentMgm.OutputElectronicDocument.OrderBy(x => x.InputReceiptDate)
        //       .Where(x => x.ImportoPagamento == 0).ToList();
        //    var ordered = OutputElectronicDocumentMgm.OutputElectronicDocument.OrderBy(x => x.InputReceiptDate).ToList();


        //    var mylist = OutputElectronicDocumentMgm.OutputElectronicDocument.Where(x => x.InputReceiptDate > new DateTime(2021, 05, 20)).ToList();
        //    var gusev = OutputElectronicDocumentMgm.OutputElectronicDocument.Where(x => x.VendorName.Contains("GIULIAN")).ToList();
        //    try
        //    {
        //        var mylista = OutputElectronicDocumentMgm.OutputElectronicDocument.Where(x => x.InputReceiptDate > DateTime.Now.AddMonths(-4)).OrderByDescending(x => x.InputReceiptDate).ToList();
        //        var lastthreemonths = ouptut.OrderByDescending(x => x.InputReceiptDate).Where(x => x.InputReceiptDate > DateTime.Now.AddMonths(-4)).ToList();
        //        var noimporto = ouptut.Where(x => x.ImportoPagamento == 0).ToList();
        //        var lista = ouptut.OrderByDescending(x => x.InputReceiptDate).Where(x => x.InputReceiptDate > past).ToList();
        //        var cfvuoto = OutputElectronicDocumentMgm.OutputElectronicDocument.OrderBy(x => x.InputReceiptDate)
        //        .Where(x => string.IsNullOrEmpty(x.CodiceFiscale)).ToList();
        //        var cfcfsolonumeri = OutputElectronicDocumentMgm.OutputElectronicDocument.OrderBy(x => x.InputReceiptDate)
        //        .Where(x => !string.IsNullOrEmpty(x.CodiceFiscale) && double.TryParse(x.CodiceFiscale, out reref)).ToList();
        //        var fattureconiddoc = lista.Where(x => !string.IsNullOrEmpty(x.IdDocumento)).ToList();
        //        foreach (var doc in ouptut.OrderByDescending(x => x.InputReceiptDate).ToList())
        //        {
        //            int nullcf = lista
        //            .Where(x => string.IsNullOrEmpty(x.CodiceFiscale)).Count();

        //            if (double.TryParse(doc.CodiceFiscale, out reref) || string.IsNullOrEmpty(doc.CodiceFiscale))
        //            {
        //                continue;
        //            }
        //            resultEI EI = new resultEI();

        //            EI.idEDMS = !string.IsNullOrEmpty(doc.IdDocumento) ? doc.IdDocumento : string.Empty;

        //            EI.InputDocumentNo = doc.DocumentId;
        //            if (EI.InputDocumentNo == "d72648d0-735d-4e12-a71c-1777ffaad077")
        //            {
        //                var trovato = true;
        //            }
        //            EI.codfis = doc.CodiceFiscale;
        //            EI.totaledapagare = doc.ImportoPagamento;
        //            EI.totale_documento = doc.InputTotalAmount;
        //            EI.EDMStotaledapagare = 0;
        //            EI.EDMSimponibile_fiscale = 0;
        //            EI.nfattura = doc.VendorDocNo;
        //            EI.datafattrua = doc.InputDocumentDate;
        //            EI.alreadyposted = false;
        //            EI.alreadymatched = false;
        //            EI.notmatched = false;
        //            EI.matched = false;
        //            var totalamount = doc.InputTotalAmount;
        //            if (doc.OutputElectronicDocumentLine != null && string.IsNullOrEmpty(EI.idEDMS))
        //            {
        //                foreach (var item in doc.OutputElectronicDocumentLine)
        //                {

        //                    EI.imponibile_fiscale += item.Amount;
        //                }
        //            }

        //            resultEIs.Add(EI);
        //        }

        //        foreach (var EI in resultEIs)
        //        {
        //            int nullcf = lista
        //                .Where(x => string.IsNullOrEmpty(x.VatRegistrationNo)).Count();
        //            if (EI.InputDocumentNo == "ff06363c-4f4b-4510-bbc4-193a44c030a1")
        //            {
        //                var trovato = true;
        //            }

        //            EI.valid = true;
        //            var coniddoc = resultEIs.Where(x => !string.IsNullOrEmpty(x.idEDMS)).ToList();
        //            if (EI.totale_documento == 0 && EI.totaledapagare == 0)
        //            {
        //                EI.messaggio = "ImportoTotaleDocumento e ImportoPagamento field not valid/null";
        //                EI.valid = false;
        //                EI.alreadyposted = false;
        //                EI.alreadymatched = false;
        //                EI.notmatched = true;
        //                EI.matched = false;
        //            }
        //            if (EI.totaledapagare == 0)
        //            {
        //                EI.messaggio = "ImportoPagamento field not valid/null";
        //                EI.valid = false;
        //                EI.alreadyposted = false;
        //                EI.alreadymatched = false;
        //                EI.notmatched = true;
        //                EI.matched = false;
        //            }
        //            if (EI.totaledapagare == 0)
        //            {
        //                EI.messaggio = "ImportoTotaleDocumento field not valid/null";
        //                EI.valid = false;
        //                EI.alreadyposted = false;
        //                EI.alreadymatched = false;
        //                EI.notmatched = true;
        //                EI.matched = false;
        //            }
        //            int checkid = 0;

        //            if (!int.TryParse(EI.idEDMS.Replace("#", ""), out checkid))
        //            {

        //            }

        //            if (!EI.valid)
        //            {
        //                continue;
        //            }
        //            var fatture =
        //                !string.IsNullOrEmpty(EI.idEDMS.Replace("#", "")) && int.TryParse(EI.idEDMS.Replace("#", ""), out checkid) ?
        //                FatturaController.GetFattureGlobalidaId(Convert.ToInt32(EI.idEDMS.Replace("#", "")))
        //                :
        //                FatturaController.GetFattureGlobalidaCF(EI.codfis, EI.imponibile_fiscale, EI.totaledapagare, true);
        //            foreach (var item in fatture)
        //            {
        //                if (!string.IsNullOrEmpty(EI.idEDMS.Replace("#", "")) && int.TryParse(EI.idEDMS.Replace("#", ""), out checkid))
        //                {
        //                    continue;
        //                }
        //                else if (string.IsNullOrEmpty(item.codice_fiscale))
        //                {
        //                    item.codice_fiscale = EI.codfis;
        //                }

        //            }
        //            if (fatture.Count == 0)
        //            {
        //                EI.messaggio = "No invoices found for Fiscal Code or EDMSID";
        //                EI.valid = false;
        //                EI.alreadyposted = false;
        //                EI.alreadymatched = false;
        //                EI.notmatched = true;
        //                EI.matched = false;
        //                continue;
        //            }
        //            EI.cognome = fatture.First().cognomerisorsa.Trim();
        //            EI.nome = fatture.First().nomerisorsa.Trim();

        //            var minvalue = EI.totaledapagare - 0.5M;
        //            var maxvalue = EI.totaledapagare + 0.5M;
        //            var notposted = fatture.Where(x => !x.esportatoinnav//!x.esportatoinnav.HasValue 
        //                            ).ToList();
        //            var allposted = fatture.All(x => x.esportatoinnav);
        //            var checkall = fatture.Where(x => x.netto_a_pagare.Value >= minvalue
        //                                && x.netto_a_pagare.Value <= maxvalue).ToList();
        //            var fattimporto = notposted.Where(x =>
        //                                x.netto_a_pagare.Value >= minvalue
        //                                && x.netto_a_pagare.Value <= maxvalue).ToList();
        //            var myt1 = notposted.Where(x =>
        //                                 x.netto_a_pagare.Value >= minvalue
        //                                && x.netto_a_pagare.Value <= maxvalue).ToList();
        //            var incanna = ouptut.Where(x => x.DocumentId == "d72648d0-735d-4e12-a71c-1777ffaad077").ToList();
        //            if ((fatture.All(x => x.esportatoinnav) && checkall.Count() == fatture.Count()) || (notposted.Count() == 0 && checkall.Count() == 1))
        //            {
        //                EI.EDMSimponibile_fiscale = 0;
        //                EI.EDMStotaledapagare = 0;
        //                EI.messaggio = "Invoice Already Posted for invoice id# ";
        //                EI.idEDMS = (string.IsNullOrEmpty(EI.idEDMS) ?
        //                    string.Join(" ", checkall.Select(f => f.idFatturaGlobale.ToString()).ToList()) : EI.idEDMS);
        //                //checkall.First().idFatturaGlobale.ToString(): EI.idEDMS);
        //                EI.valid = false;
        //                EI.alreadyposted = true;
        //                EI.alreadymatched = false;
        //                EI.notmatched = false;
        //                EI.matched = false;
        //                continue;
        //            }
        //            else
        //            if (notposted.Count() == 0 && !string.IsNullOrEmpty(EI.idEDMS))
        //            {
        //                EI.EDMSimponibile_fiscale = 0;
        //                EI.EDMStotaledapagare = 0;
        //                EI.messaggio = "No invoices found in NOTPOSTED for invoice id#" + EI.idEDMS;
        //                EI.valid = false;
        //                EI.alreadyposted = true;
        //                EI.alreadymatched = false;
        //                EI.notmatched = false;
        //                EI.matched = false;
        //                continue;
        //            }

        //            if (fattimporto.Count() == 0)
        //            {
        //                EI.EDMSimponibile_fiscale = 0;
        //                EI.EDMStotaledapagare = 0;
        //                EI.messaggio = "No invoices found in NOTPOSTED for ImportoPagamento or mismatch in ImportoPagamento";
        //                EI.valid = false;
        //                EI.alreadyposted = false;
        //                EI.alreadymatched = false;
        //                EI.notmatched = true;
        //                EI.matched = false;
        //                continue;
        //            }

        //            if (EI.valid && fattimporto.Count() > 1)
        //            {
        //                EI.messaggio = "More than 1 invoice match";
        //                EI.nfatturaEDMS = string.Join(",", fattimporto.Select(x => x.idFatturaGlobale).ToArray());
        //                EI.valid = false;
        //                EI.alreadyposted = false;
        //                EI.alreadymatched = false;
        //                EI.notmatched = true;
        //                EI.matched = false;
        //                continue;
        //            }
        //            if (fattimporto.Any(x => x.codice_fiscale.Trim() != EI.codfis.Trim()))
        //            {
        //                EI.messaggio = "IdDocumento MATCH, Codice Fiscale doesn't MATCH CF_EI:" + EI.codfis + " EDMS_CF:"
        //                    + fattimporto.Where(x => x.codice_fiscale != EI.codfis).First().codice_fiscale;
        //                EI.nfatturaEDMS = string.Join(",", fattimporto.Select(x => x.idFatturaGlobale).ToArray());
        //                EI.valid = false;
        //                EI.alreadyposted = false;
        //                EI.alreadymatched = false;
        //                EI.notmatched = true;
        //                EI.matched = false;
        //                continue;
        //            }
        //            if (fattimporto.All(x => x.EI_DocId != null))
        //            {
        //                EI.nfatturaEDMS = string.Join(",", fattimporto.Select(x => x.idFatturaGlobale).ToArray());
        //                EI.messaggio = "Invoice already matched";
        //                EI.valid = false;
        //                EI.alreadyposted = false;
        //                EI.alreadymatched = true;
        //                EI.notmatched = false;
        //                EI.matched = false;
        //                continue;
        //            }




        //            EI.messaggio = "Invoice MATCH " + (!string.IsNullOrEmpty(EI.idEDMS) ? " by IdDocumento " : " Amount payable");
        //            EI.nfatturaEDMS = string.Join(",", fattimporto.Select(x => x.numero).ToArray());
        //            EI.idEDMS = string.Join(",", fattimporto.Select(x => x.idFatturaGlobale.ToString()).ToArray());
        //            EI.valid = true;
        //            EI.alreadyposted = false;
        //            EI.alreadymatched = true;
        //            EI.notmatched = false;
        //            EI.matched = true;



        //        }


        //    }
        //    catch (Exception exx)
        //    {


        //        DbDebugger.Store(exx.Message, "GetElectronicDocumentByPrefix", string.Empty);
        //        resultEIs.Add(new resultEI()
        //        {
        //            cognome = "Error on GetElectronicDocumentByPrefix",
        //            datafattrua = new DateTime(),
        //            imponibile_fiscale = 0,
        //            messaggio = exx.Message,
        //            valid = true,
        //            totaledapagare = 0,
        //            EDMStotaledapagare = 0,
        //            EDMSimponibile_fiscale = 0,

        //        });
        //        return resultEIs;
        //    }
        //    // ViewState["presponce"] = p_responce;
        //    return resultEIs.OrderBy(x => x.codfis).ToList();
        //}

        //public List<ResultToNav> getPostedPurchaseInvoiceNo(string inputparameters)

        //{
        //    List<SendTonavPreassigned> parameters = new List<SendTonavPreassigned>();

        //    var myparameters = JsonConvert.DeserializeObject<List<SendTonavPreassigned>>(inputparameters);
        //    Responces p_responce = new Responces();

        //    List<ResultToNav> resultToNavs = new List<ResultToNav>();
        //    DataTable dtres = new DataTable();
        //    try
        //    {


        //        string bearertoken = GetAccessToken(new HttpClient());
        //        MyWebServiceClientWithBearerToken webservice = new MyWebServiceClientWithBearerToken(bearertoken);
        //        InvoiceDocumentNumbers Invoices = new InvoiceDocumentNumbers();

        //        List<InvoiceDocumentNumber> list = new List<InvoiceDocumentNumber>();
        //        foreach (var par in myparameters)
        //        {
        //            InvoiceDocumentNumber docnum = new InvoiceDocumentNumber();
        //            docnum.PreAssignedNo = par.PreassignedNo;
        //            list.Add(docnum);
        //        }

        //       ;
        //        Invoices.InvoiceDocumentNumber = list.ToArray();
        //        //List<Invoice> Invoices = FatturaController.GetInoicesForNav(ids);
        //        //  Invoices invoices = new Invoices();
        //        //  invoices.Invoice = Invoices.ToArray();

        //        webservice.Credentials = new NetworkCredential("bpm_prod_ws", "3ucEp8PH", "EU");
        //        webservice.Timeout = 1000000000;

        //        try
        //        {
        //            webservice.getPostedPurchaseInvoiceNo(Invoices, ref Invoices);
        //            //  ViewState["presponce"] = p_responce;
        //        }
        //        catch (SoapException ex)
        //        {

        //            ResultToNav rn = new ResultToNav();
        //            rn.ResourceName = "System Error";
        //            rn.Result = ex.Message;
        //            resultToNavs.Add(rn);
        //            DbDebugger.Store(ex.Message, "CreatePurchaseInvoice", string.Empty);


        //        }



        //        List<int> rowstoremove = new List<int>();
        //        foreach (var inv in Invoices.InvoiceDocumentNumber)
        //        {
        //            ResultToNav rn = new ResultToNav();
        //            FatturaGlobale fattura =
        //                FatturaController.CaricaFatturaGlobaleDaId(myparameters.Where(x => x.PreassignedNo == inv.PreAssignedNo).First().InvoiceId);

        //            if (string.IsNullOrEmpty(inv.ErrorText))
        //            {
        //                FatturaController.setDocumentNo(inv.PreAssignedNo, inv.PostedDocumentNo);
        //            }
        //            rn.ResourceName = fattura.Cognome.Trim() + " " + fattura.Nome.Trim();
        //            rn.EDMSID = fattura.ID.ToString();
        //            rn.InvoiceNo = fattura.NumeroFattura;
        //            rn.PreAssignedNo = inv.PreAssignedNo;
        //            rn.DocumentNo = inv.PostedDocumentNo;
        //            rn.Result = string.IsNullOrEmpty(inv.ErrorText) ? "Loaded " : "Not Loaded";
        //            rn.Result = rn.Result + " " + DateTime.Now;
        //            rn.Error = inv.ErrorText;
        //            resultToNavs.Add(rn);
        //        }

        //    }
        //    catch (Exception ex)
        //    {
        //        ResultToNav rn = new ResultToNav();
        //        rn.ResourceName = "System Error";
        //        rn.Result = ex.Message;
        //        resultToNavs.Add(rn);
        //        DbDebugger.Store(ex.Message + " " + p_responce, ex.StackTrace, ex.HelpLink);
        //    }
        //    return resultToNavs;
        //}

        public vendors GetVendorByPrefix()
        {
            string bearertoken = GetAccessToken(new HttpClient());
            MyWebServiceClientWithBearerToken webservice = new MyWebServiceClientWithBearerToken(bearertoken);
            vendors v = new vendors();

            p.fieldName = "Name";
            p.Text = new string[] { "BALDINI" };
            try
            {
                webservice.getVendorByPrefix(s, ref v);

                return v;
            }
            catch (SoapException ex)
            {
                Logger.Instance.Error($"GetVendorByPrefix erro {ex.Message}");
                //DbDebugger.Store(ex.Message, "CreatePurchaseInvoice", string.Empty);
                throw;
            }

        }
        public List<NAVPrjDto> getBCTitles(string title, string navnumber)
        {
            Logger.Instance.Info($"getBCTitles title {title} navnumber {navnumber}");
            List<NAVPrjDto> result = new List<NAVPrjDto>();
            NAVPrjDto emptydata = new NAVPrjDto()
            {
                billToCustomerName = "",
                billToCustomerNo = "",
                description = "No data found",
                description2 = "No data found",
                finalCustomerName = "",
                no = "",
                opsDubbingProjectStatus = "",
                projectManager = "",
            };
            projects vs = new projects();
            var bearerToken = GetAccessToken(new HttpClient());
            try
            {


                BC_PROD.projects Basevs = GetTitles(title, navnumber, bearerToken);
                List<NAVPrjDto> Basemyresult = Basevs.project == null ? new List<NAVPrjDto>() : Basevs.project.ToList().Select(x => new NAVPrjDto()
                {
                    billToCustomerName = x.billToCustomerName,
                    billToCustomerNo = x.billToCustomerNo,
                    description = x.description,
                    description2 = x.description2,
                    //finalCustomerName = x.finalCustomerName,
                    no = x.no,
                    opsDubbingProjectStatus = "",
                    //projectManager = x.projectManager
                    //x.opsDubbingProjectStatus,


                }).ToList();


                result = Basemyresult.Count() > 0 ? result.Union(Basemyresult).ToList().Distinct().ToList() : new List<NAVPrjDto>()
                        {
                            new NAVPrjDto()
            {
                billToCustomerName = "",
                billToCustomerNo = "",
                description = "No data found",
                description2 = "No data found",
                finalCustomerName = "",
                no = "",
                opsDubbingProjectStatus = "",
                projectManager = "",
            }
                        };
                return result;




            }
            catch (Exception ex)
            {
                Logger.Instance.Error("Error getBCTitles " + ex.Message);
                Logger.Instance.Error("Error getBCTitles " + ex.StackTrace);
            }


            return result;
        }
        public List<PaymentDto> getpaymentlines(string BCNumber)
        {
            var bearerToken = GetAccessToken(new HttpClient());
            List<PaymentDto> result = new List<PaymentDto>();
            BC_PROD.payments vs = new BC_PROD.payments();
            BC_PROD.search s = new BC_PROD.search();
            BC_PROD.prefix p = new BC_PROD.prefix();
             
            MyWebServiceClientWithBearerToken ws = new MyWebServiceClientWithBearerToken(bearerToken);
            s.contains = new BC_PROD.contains[] { new BC_PROD.contains { fieldName = "Project No.", Text = new string[] { BCNumber } } };
            Logger.Instance.Info($"getpaymentlines {ws.Url}");
            ws.getPaymentLinesByPrefix(s, ref vs);
            result = vs!=null && vs.payment!=null ?  vs.payment.Select(x => x.ToDto()).ToList():new List<PaymentDto>();

            return result;
        }
        public BC_PROD.projects GetTitles(string prjtitle, string NAVnumber, string bearerToken)
        {
            MyWebServiceClientWithBearerToken ws = new MyWebServiceClientWithBearerToken(bearerToken);
            BC_PROD.projects vs = new BC_PROD.projects();
            List<BC_PROD.project> result = new List<BC_PROD.project>();
            try
            {
                Logger.Instance.Info($" GetTitlesBC_HU {ws.Url}");
                ws.Credentials = new NetworkCredential("bpm_prod_ws", "3ucEp8PH", "EU");
                ws.Timeout = 1000000;
                BC_PROD.search s = new BC_PROD.search();
                BC_PROD.prefix p = new BC_PROD.prefix();
                if (!string.IsNullOrEmpty(NAVnumber))
                {
                    s.contains = new BC_PROD.contains[] { new BC_PROD.contains { fieldName = "No.", Text = new string[] { NAVnumber } } };
                }
                else
                {
                    s.contains = new BC_PROD.contains[] { new BC_PROD.contains { fieldName = "Description", Text = new string[] { prjtitle } } };
                }

                ws.getProjectsByPrefix(s, ref vs);
                return ws == null ? new BC_PROD.projects() : vs;


            }
            catch (Exception ex)
            {
                Logger.Instance.Error("Error GetTitlesBC_HU " + ex.Message);
                Logger.Instance.Error("Error GetTitlesBC_HU " + ex.StackTrace);
                return ws == null ? new BC_PROD.projects() : vs;

            }
        }
        public List<BCcustomerDto> GetCustomerBC(string query)
        {
            var bearerToken = GetAccessToken(new HttpClient());
            List<BCcustomerDto> result = new List<BCcustomerDto>();
            BC_PROD.customers vs = new BC_PROD.customers();
            BC_PROD.search s = new BC_PROD.search();
            BC_PROD.prefix p = new BC_PROD.prefix();
            MyWebServiceClientWithBearerToken ws = new MyWebServiceClientWithBearerToken(bearerToken);
            s.contains = new BC_PROD.contains[] { new BC_PROD.contains { fieldName = "No.", Text = new string[] { query } } };

            //s.contains = new contains[] { new contains { fieldName = "Description", Text = new string[] { query } }};
            ws.getCustomerByPrefix(s, ref vs);
            result = vs.customer == null ? new List<BCcustomerDto>() : vs.customer.ToList().Select(x => new BCcustomerDto()
            {
                id = x.id,
                name = x.name,
                searchname = x.searchname,
                city = x.city,
                country = x.country,
                postCode = x.postCode,
                address = x.address,
                address2 = x.address2

            }).ToList();
            return result;
        }
        //public List<ResultToNav> SendToBC(Invoices Invoices, string postingdate)
        //{
        //    List<ResultToNav> resultToNavs = new List<ResultToNav>();
        //    string bearertoken = GetAccessToken(new HttpClient());
        //    MyWebServiceClientWithBearerToken webservice = new MyWebServiceClientWithBearerToken(bearertoken);
        //    try
        //    {
        //        webservice.Credentials = new NetworkCredential("bpm_prod_ws", "3ucEp8PH", "EU");
        //        var json = new JavaScriptSerializer().Serialize(Invoices);
        //        var wsjson = new JavaScriptSerializer().Serialize(webservice);
        //        webservice.CreatePurchaseInvoice(Invoices, ref p_responce);
        //        // ViewState["presponce"] = p_responce;
        //    }
        //    catch (SoapException ex)
        //    {

        //        ResultToNav rn = new ResultToNav();
        //        rn.ResourceName = "System Error";
        //        rn.Result = ex.Message;
        //        rn.Error = ex.Detail?.InnerText;// ex.InnerException?.Message?.ToString();
        //        resultToNavs.Add(rn);
        //        DbDebugger.Store(ex.Message, "CreatePurchaseInvoice", string.Empty);

        //        return resultToNavs;
        //    }
        //    catch (WebException webEx)
        //    {
        //        // Cattura anche WebException per errori di rete/HTTP
        //        string webError = $"WebException: {webEx.Message}";
        //        if (webEx.Response != null)
        //        {
        //            using (var reader = new StreamReader(webEx.Response.GetResponseStream()))
        //            {
        //                webError += $"\nResponse: {reader.ReadToEnd()}";
        //            }
        //        }
        //        DbDebugger.Store(webError, "CreatePurchaseInvoice", "WebException");
        //    }


        //    List<int> rowstoremove = new List<int>();

        //    foreach (var r in p_responce.Responce)
        //    {
        //        ResultToNav rn = new ResultToNav();
        //        FatturaGlobale fattura =
        //            FatturaController.CaricaFatturaGlobaleDaId(Convert.ToInt32(r.EdmsID.ToString()));

        //        if (string.IsNullOrEmpty(r.ErrorText))
        //        {
        //            FatturaController.setPreassignedNo(Convert.ToInt32(r.EdmsID), r.PreAssignedNo, postingdate);
        //        }
        //        rn.ResourceName = fattura.Cognome + " " + fattura.Nome;
        //        rn.EDMSID = r.EdmsID;
        //        rn.InvoiceNo = fattura.NumeroFattura;
        //        rn.PreAssignedNo = r.PreAssignedNo;
        //        rn.Result = string.IsNullOrEmpty(r.ErrorText) ? "Exported " : "Not Exported";
        //        rn.Result = rn.Result + " " + DateTime.Now;
        //        rn.Error = r.ErrorText;
        //        resultToNavs.Add(rn);

        //    }

        //    return resultToNavs;
        //}

        public class MyWebServiceClientWithBearerToken : BC_PROD.BPM_WS
        {
            public readonly string _bearerToken;



            public MyWebServiceClientWithBearerToken(string bearerToken)
            {
                _bearerToken = bearerToken;
            }



            protected override WebRequest GetWebRequest(Uri uri)
            {

                HttpWebRequest req = (HttpWebRequest)base.GetWebRequest(uri);
                req.Headers.Add(HttpRequestHeader.Authorization, "Bearer " + _bearerToken);
                return req;
            }
        }
     
        public class PaymentDto
        {
            public string ProjectNo { get; set; }

            public string Code { get; set; }

            public string Description { get; set; }

            [StringLength(3)]
            public string CurrencyCode { get; set; }

            public decimal? Amount { get; set; }

            public decimal? AmountLCY { get; set; }

            public string PaymentType { get; set; }

            public bool IsPosted { get; set; }

            public DateTime? PlanInvoiceDate { get; set; }

            public string TaskCode { get; set; }

            public string CustomerNo { get; set; }

            public bool IsReadyToInvoice { get; set; }

            public string CmComments { get; set; }

            public string PoStatus { get; set; }

            public DateTime? PlannedDeliveryDate { get; set; }

            public DateTime? CreatedDate { get; set; }

            public decimal? UnitPrice { get; set; }

            public string Service { get; set; }

            // Collections - using List instead of arrays for better usability
            public List<string> Description2 { get; set; } = new List<string>();

            public List<string> ProjectManager { get; set; } = new List<string>();

            public List<string> ProjectDescription2 { get; set; } = new List<string>();

            public List<string> ProjectLanguageCode { get; set; } = new List<string>();

            public List<string> PersonResponsible { get; set; } = new List<string>();

            public List<string> ProjectDescription { get; set; } = new List<string>();
        }
    }

    // Extension method per convertire dalla classe originale al DTO
    public static class PaymentExtensions
    {
        public static PaymentDto ToDto(this payment source)
        {
            if (source == null) return null;

            return new PaymentDto
            {
                ProjectNo = source.projectNo,
                Code = source.code,
                Description = source.description,
                CurrencyCode = source.currencyCode,
                Amount = ParseDecimal(source.amount),
                AmountLCY = ParseDecimal(source.amountLCY),
                PaymentType = source.paymentType,
                IsPosted = ParseBool(source.posted),
                PlanInvoiceDate = ParseDateTime(source.planInvoiceDate),
                TaskCode = source.taskCode,
                CustomerNo = source.customerNo,
                IsReadyToInvoice = ParseBool(source.readyToInvoice),
                CmComments = source.cmComments,
                PoStatus = source.poStatus,
                PlannedDeliveryDate = ParseDateTime(source.plannedDeliveryDate),
                CreatedDate = ParseDateTime(source.createdDate),
                UnitPrice = ParseDecimal(source.unitPrice),
                Service = source.service,
                Description2 = source.description2?.ToList() ?? new List<string>(),
                ProjectManager = source.projectManager?.ToList() ?? new List<string>(),
                ProjectDescription2 = source.projectDescription2?.ToList() ?? new List<string>(),
                ProjectLanguageCode = source.projectLanguageCode?.ToList() ?? new List<string>(),
                PersonResponsible = source.personResponsible?.ToList() ?? new List<string>(),
                ProjectDescription = source.projectDescription?.ToList() ?? new List<string>()
            };
        }

        public static payment ToEntity(this PaymentDto dto)
        {
            if (dto == null) return null;

            return new payment
            {
                projectNo = dto.ProjectNo,
                code = dto.Code,
                description = dto.Description,
                currencyCode = dto.CurrencyCode,
                amount = dto.Amount?.ToString(),
                amountLCY = dto.AmountLCY?.ToString(),
                paymentType = dto.PaymentType,
                posted = dto.IsPosted.ToString().ToLower(),
                planInvoiceDate = dto.PlanInvoiceDate?.ToString("yyyy-MM-dd"),
                taskCode = dto.TaskCode,
                customerNo = dto.CustomerNo,
                readyToInvoice = dto.IsReadyToInvoice.ToString().ToLower(),
                cmComments = dto.CmComments,
                poStatus = dto.PoStatus,
                plannedDeliveryDate = dto.PlannedDeliveryDate?.ToString("yyyy-MM-dd"),
                createdDate = dto.CreatedDate?.ToString("yyyy-MM-dd"),
                unitPrice = dto.UnitPrice?.ToString(),
                service = dto.Service,
                description2 = dto.Description2?.ToArray(),
                projectManager = dto.ProjectManager?.ToArray(),
                projectDescription2 = dto.ProjectDescription2?.ToArray(),
                projectLanguageCode = dto.ProjectLanguageCode?.ToArray(),
                personResponsible = dto.PersonResponsible?.ToArray(),
                projectDescription = dto.ProjectDescription?.ToArray()
            };
        }

        private static decimal? ParseDecimal(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return decimal.TryParse(value, out var result) ? (decimal?)result : null;
        }

        private static bool ParseBool(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            return bool.TryParse(value, out var result) && result;
        }

        private static DateTime? ParseDateTime(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return DateTime.TryParse(value, out var result) ? (DateTime?)result : null;
        }
    }


    public class BearerTokenResponse
    {
        public string Access_Token { get; set; }
        public string Token_Type { get; set; }
        public int Expires_In { get; set; }
        public string Refresh_Token { get; set; }
    }
}