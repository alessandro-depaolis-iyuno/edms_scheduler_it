using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel;

namespace Web.Infrastructure
{
    public enum ServiceEnum
    {
        [Description("ADR")]
        ADR = 1,
        [Description("EDIT")]
        EDIT = 2,
        [Description("MIX")]
        MIX = 3,
    }
}