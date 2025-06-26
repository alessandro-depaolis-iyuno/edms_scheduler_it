
using Elmah;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using EDMS_Scheduler.Web.Infrastructure;
using System.Net;
using Newtonsoft.Json;
using System.Web.Routing;
using System.IO;

namespace EDMS_Scheduler.Web.Controllers
{
    public class ErrorController : Controller
    {
        //    //
        //    // GET: /Error/

        public ActionResult Index()
        {
            return View();
        }

        public ActionResult Generic()
        {
            var exception = RouteData.Values["exception"] as Exception;
            string message = exception!=null? exception.InnerException != null && !string.IsNullOrEmpty(exception.InnerException.Message) ? exception.InnerException.Message : exception.Message:"";
            string stacktrace = exception != null ? exception.StackTrace:"";
            var statusCode = RouteData.Values["statusCode"] as int? ?? 500;

            Logger.Instance.ErrorAnonymous("ErrorController - message: " + message);
            Logger.Instance.ErrorAnonymous("ErrorController - stacktrace: " + stacktrace);

            ////BEGIN.
            //if you want to use the ORIGINAL EXCEPTION CONTENTS, uncomment this : 
            ////USED BEFORE I WAS ASKED TO MAP THE ORIGINAL MESSAGE/STACKTRACE TO A STANDARD ERROR MESSAGES FOR THE USERS HIDING DETAILS.
            ////if (exception == null)
            ////{
            ////    exception = new Exception("An unknown error occurred.");
            ////}
            ////else
            ////{
            ////    message = string.IsNullOrWhiteSpace(exception.Message)
            ////        ? "An error occurred, but no further details are available."
            ////        : exception.Message;
            ////    stacktrace = string.IsNullOrWhiteSpace(exception.StackTrace)
            ////        ? "StackTrace is not available."
            ////        : exception.StackTrace;
            ////}
            //// AND USE THEM IN THE VIEWBAG!
            ////END.


            //Try to get data from json. In case of errors, it will get from the internal dictionary
            var errorDetails = ((HttpStatusCode)statusCode).GetErrorDetails();

            string staticErrorHeader = errorDetails.StaticErrorHeader;
            string staticErrorBody = errorDetails.StaticErrorBody;

            ViewBag.StatusCode = statusCode;
            ViewBag.Message = errorDetails.Message;
            //Uncomment the following to use also the descriptions from JSON File
            //ViewBag.StackTrace = errorDetails.Description;
            ViewBag.StackTrace = "";  //this will return in the view a standard message.
            ViewBag.StaticErrorHeader = staticErrorHeader;
            ViewBag.StaticErrorBody = staticErrorBody;
            return View();
        }

        // Metodo di troncamento
        public string Truncate(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value)) return value;
            return value.Length <= maxLength ? value : value.Substring(0, maxLength) + "[...]";
        }

        [HttpPost]
        public void LogJavaScriptError(string message)
        {
            ErrorSignal.FromCurrentContext().Raise(new Web.Models.Extensions.JavaScriptErrorException(message));
        }
    }

    public class ErrorDetails
    {
        public string Message { get; set; }
        public string Description { get; set; }
        public string StaticErrorHeader { get; set; }
        public string StaticErrorBody { get; set; }
    }

    public static class HttpStatusCodeExtensions
    {
        private static readonly Dictionary<int, string> StatusDescriptions = new Dictionary<int, string>
    {
        { 400, "Bad Request" },
        { 401, "Unauthorized" },
        { 402, "Payment Required" },
        { 403, "Forbidden" },
        { 404, "Not Found" },
        { 405, "Method Not Allowed" },
        { 406, "Not Acceptable" },
        { 407, "Proxy Authentication Required" },
        { 408, "Request Timeout" },
        { 409, "Conflict" },
        { 410, "Gone" },
        { 411, "Length Required" },
        { 412, "Precondition Failed" },
        { 413, "Payload Too Large" },
        { 414, "URI Too Long" },
        { 415, "Unsupported Media Type" },
        { 416, "Range Not Satisfiable" },
        { 417, "Expectation Failed" },
        { 418, "I'm a teapot" },
        { 421, "Misdirected Request" },
        { 422, "Unprocessable Entity" },
        { 423, "Locked" },
        { 424, "Failed Dependency" },
        { 425, "Too Early" },
        { 426, "Upgrade Required" },
        { 428, "Precondition Required" },
        { 429, "Too Many Requests" },
        { 431, "Request Header Fields Too Large" },
        { 451, "Unavailable For Legal Reasons" },
        { 500, "Internal Server Error" },
        { 501, "Not Implemented" },
        { 502, "Bad Gateway" },
        { 503, "Service Unavailable" },
        { 504, "Gateway Timeout" },
        { 505, "HTTP Version Not Supported" },
        { 506, "Variant Also Negotiates" },
        { 507, "Insufficient Storage" },
        { 508, "Loop Detected" },
        { 510, "Not Extended" },
        { 511, "Network Authentication Required" }
    };

        public static ErrorDetails GetErrorDetails(this HttpStatusCode statusCode)
        {
            int code = (int)statusCode;
            var errorDetails = new ErrorDetails();
            string staticErrorHeader = "";
            string staticErrorBody = "";

            try
            {
                string jsonFilePath = HttpContext.Current.Server.MapPath("~/Templates/ErrorMessages.json");
                var jsonData = File.ReadAllText(jsonFilePath);

                // Deserializza l'intero JSON in un dizionario
                var jsonDict = JsonConvert.DeserializeObject<Dictionary<string, object>>(jsonData);

                // Estrai StaticErrorHeader e StaticErrorBody
                staticErrorHeader = jsonDict.ContainsKey("StaticErrorHeader") ? jsonDict["StaticErrorHeader"].ToString() : "";
                staticErrorBody = jsonDict.ContainsKey("StaticErrorBody") ? jsonDict["StaticErrorBody"].ToString() : "";

                // Deserializza i dettagli dell'errore
                var errorMessages = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, string>>>(jsonData);
                if (errorMessages != null && errorMessages.ContainsKey(code.ToString()))
                {
                    var details = errorMessages[code.ToString()];
                    errorDetails.Message = details.ContainsKey("message") ? details["message"] : "Unknown Error";
                    errorDetails.Description = details.ContainsKey("description") ? details["description"] : "";
                }
                else
                {
                    errorDetails.Message = StatusDescriptions.ContainsKey(code) ? StatusDescriptions[code] : "Unknown Status Code";
                    errorDetails.Description = "";
                }
            }
            catch (Exception)
            {
                errorDetails.Message = StatusDescriptions.ContainsKey(code) ? StatusDescriptions[code] : "Unknown Status Code";
                errorDetails.Description = "";
            }

            return new ErrorDetails
            {
                Message = errorDetails.Message,
                Description = errorDetails.Description,
                StaticErrorHeader = staticErrorHeader,
                StaticErrorBody = staticErrorBody
            };
        }
    }

}


