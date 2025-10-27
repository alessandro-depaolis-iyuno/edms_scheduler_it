using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public interface ILogger
    {
        void Info(string message);

        void Warning(string message);
        void Warn(string message);

        void Debug(string message);

        void Error(string message);

        void Error(Exception exception);

        void Fatal(string message);
    }
}