using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Services;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;
using EDMS_Scheduler.Web.Infrastructure;
using EDMS_Scheduler.Web.Models;
using Web.Infrastructure;



namespace EDMS_Scheduler.Web.Services
{
    /// <summary>
    /// Summary description for InsertWO
    /// </summary>
    [WebService(Namespace = "http://tempuri.org/")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [System.ComponentModel.ToolboxItem(false)]
    // To allow this Web Service to be called from script, using ASP.NET AJAX, uncomment the following line. 
    // [System.Web.Script.Services.ScriptService]
    public class InsertWO : System.Web.Services.WebService
    {


        [WebMethod]
        public bool InserData(WOFromEDMS parametersList)
        {
            try
            {
                using (EDMSDbContext ctx = new EDMSDbContext())
                {
                    int idAdr = ctx.Laboratori.Where(l => l.Descrizione == "UserADR").Select(l => l.idLaboratorio).Single();
                    Progetto prj = ctx.Progetti.Include(p => p.TimeLines).Where(p => p.idProgetto == parametersList.IdProject).Single();

                    //List<DateTime> dateturnischeduler = prj.TimeLines.GroupBy(x => x.StartDate).Select(x => x.Key).ToList();
                    

                    List<DateTime> insertedshift = new List<DateTime>();
                    foreach (EDMSWO edmswo in parametersList.Shifts.Where(s => !s.Deleted))
                    {
                        if (insertedshift.Contains(edmswo.StartDateTime))
                        {
                            continue;
                        }
                        insertedshift.Add(edmswo.StartDateTime);
                        WorkOrderFromEDMS wo = new WorkOrderFromEDMS();
                        wo.idLaboratorio = idAdr;
                        wo.idProgetto = parametersList.IdProject;
                        wo.Continuous = false;
                        wo.Deleted = false;
                        //  wo.DeletedEDMS = edmswo.Deleted;
                        wo.StartDate = edmswo.EffectiveStartDateTime != null ? edmswo.EffectiveStartDateTime.Value : edmswo.StartDateTime;

                        wo.Note = !string.IsNullOrEmpty(edmswo.Note) ?  edmswo.Note : string.Empty;
                        //wo.Note = !string.IsNullOrEmpty(edmswo.Note) ? "Ora Inizio Turno = " + edmswo.Note : string.Empty;
                        //   wo.StartDate = start;
                        wo.EndDate = edmswo.EndDateTime;
                        //wo.IdUser = 
                        wo.idStato = (int)StatusEnum.NEW;
                        ctx.WorkOrderFromEDMS.Add(wo);

                    }
                    ctx.Commit();

                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error in InsertData {ex.Message}");
                Logger.Instance.Error($"Error in InsertData {ex.StackTrace}");

               // Elmah.ErrorLog.GetDefault(System.Web.HttpContext.Current).Log(new Elmah.Error(ex));
                return false;
            }

            return true;
        }


    }
}
