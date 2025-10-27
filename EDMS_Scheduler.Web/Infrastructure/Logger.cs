using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using log4net;
using log4net.Config;
namespace EDMS_Scheduler.Web.Infrastructure
{
    public class Logger:ILogger
    {
        #region Properties   
        private readonly ILog log;   //ILog refers to interface from log4net library

        //Singleton Instance of Logger Class
        private static readonly object threadLock = new Object();
        private static Lazy<Logger> instance;

        public static Logger Instance
        {
            get
            {
                if (instance == null)
                {
                    lock (threadLock)
                    {
                        instance = new Lazy<Logger>(() => new Logger());
                        return instance.Value;
                    }
                }
                else
                {
                    return instance.Value;
                }
            }
        }

        #endregion

        #region Constructor
        //Private constructor to restrict from any instance creation
        private Logger()
        {
            XmlConfigurator.Configure();
            log = LogManager.GetLogger(GetType());
            //log = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        }
        #endregion

        #region Methods
        public void Info(string message)
        {
            log.Info(message + " - user:" + (System.Web.HttpContext.Current != null ? System.Web.HttpContext.Current.User.Identity.Name : "async"));
        }

        public void Warning(string message)
        {
            log.Warn(message + " - user:" + (System.Web.HttpContext.Current != null ? System.Web.HttpContext.Current.User.Identity.Name : "async"));
        }
        public void Warn(string message)
        {
            log.Warn(message + " - user:" + (System.Web.HttpContext.Current != null ? System.Web.HttpContext.Current.User.Identity.Name : "async"));
        }
        public void Debug(string message)
        {
            log.Debug(message + " - user:" + (System.Web.HttpContext.Current != null ? System.Web.HttpContext.Current.User.Identity.Name : "async"));
        }

        public void Error(string message)
        {
            log.Error(message + " - user:" + (System.Web.HttpContext.Current != null ? System.Web.HttpContext.Current.User.Identity.Name : "async"));
        }

        public void Error(Exception exception)
        {
            log.Error(exception + " - user:" + (System.Web.HttpContext.Current != null ? System.Web.HttpContext.Current.User.Identity.Name : "async"));
        }
        public void ErrorAnonymous(string message)
        {
            log.Error(message);
        }

        public void Fatal(string message)
        {
            log.Fatal(message + " - user:" + (System.Web.HttpContext.Current != null ? System.Web.HttpContext.Current.User.Identity.Name : "async"));
        }
        #endregion
    }
}