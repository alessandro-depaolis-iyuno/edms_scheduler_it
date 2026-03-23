using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace EDMS_Scheduler.Web.Controllers
{
    public class SentimentController : Controller
    {
        public ActionResult Index()
        {
            // Read API URL from Web.config appSettings, fallback to localhost:5005
            ViewBag.ApiBaseUrl = ConfigurationManager.AppSettings["SentimentApi:BaseUrl"]
                                 ?? "http://localhost:5005";
            return View();
        }
    }
}