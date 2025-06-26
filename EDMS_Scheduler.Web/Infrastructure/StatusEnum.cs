using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Web;

namespace Web.Infrastructure
{
    public enum StatusEnum
    {
        [Description("New")]
        NEW = 1,
        [Description("Unconfirmed")]
        UNCONFIRMED = 2,
        [Description("Confirmed")]
        CONFIRMED = 3,
        [Description("Completed")]
        COMPLETED = 4,
        [Description("Closed")]
        CLOSED = 5,
        [Description("Reconciled")]
        RECONCILED = 6,
        [Description("Payed")]
        PAYED=7


    }
}