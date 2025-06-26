using System;
using System.Collections.Generic;
using System.Linq;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;

namespace EDMS_Scheduler.Web.App_Start
{
    public interface ILogPaymentLinesRepository
    {
        IEnumerable<LogUploadPaymentLine> GetData(out int totalRecords, string globalSearch, int? limitOffset, int? limitRowCount, string orderBy, bool desc);
        IEnumerable<LogUploadPaymentLine> GetData(out int totalRecords, int? limitOffset, int? limitRowCount, string orderBy, bool desc);

        IEnumerable<LogUploadPaymentLine> GetData(out int totalRecords,  string filterNavCode,string PrjDesc, int? limitOffset, int? limitRowCount, string orderBy, bool desc);
    }

    public class LogPaymentRepository : ILogPaymentLinesRepository
    {
        private IEDMSUnitOfWork uow;

        public IEnumerable<LogUploadPaymentLine> GetData(out int totalRecords, string filterNavCode, string PrjDesc, int? limitOffset, int? limitRowCount, string orderBy, bool desc)
        {
            return GetData(out totalRecords, null, filterNavCode, PrjDesc, limitOffset, limitRowCount, orderBy, desc);
        }
        public IEnumerable<LogUploadPaymentLine> GetData(out int totalRecords, string globalSearch, int? limitOffset, int? limitRowCount, string orderBy, bool desc)
        {
            return GetData(out totalRecords, globalSearch, null, null, limitOffset, limitRowCount, orderBy, desc);
        }
        public IEnumerable<LogUploadPaymentLine> GetData(out int totalRecords, int? limitOffset, int? limitRowCount, string orderBy, bool desc)
        {
            return GetData(out totalRecords, null, null, null, limitOffset, limitRowCount, orderBy, desc);
        }
        public IEnumerable<LogUploadPaymentLine> GetData(out int totalRecords, string globalSearch, string filterNavCode, string PrjDesc, int? limitOffset, int? limitRowCount, string orderBy, bool desc)
        {

            var query = uow.LogUploadPaymentLines.AsQueryable();

           
            if (!String.IsNullOrWhiteSpace(filterNavCode))
            {
                query = query.Where(p => p.NavCode.Contains(filterNavCode));
            }
          

            totalRecords = query.Count();

            if (!String.IsNullOrWhiteSpace(orderBy))
            {
                switch (orderBy.ToLower())
                {
                    case "NavCode":
                        if (!desc)
                            query = query.OrderBy(p => p.NavCode);
                        else
                            query = query.OrderByDescending(p => p.NavCode);
                        break;
                    //case "lastname":
                    //    if (!desc)
                    //        query = query.OrderBy(p => p.LastName);
                    //    else
                    //        query = query.OrderByDescending(p => p.LastName);
                    //    break;
                    //case "active":
                    //    if (!desc)
                    //        query = query.OrderBy(p => p.Active);
                    //    else
                    //        query = query.OrderByDescending(p => p.Active);
                    //    break;
                    //case "email":
                    //    if (!desc)
                    //        query = query.OrderBy(p => p.Email);
                    //    else
                    //        query = query.OrderByDescending(p => p.Email);
                    //    break;
                    //case "gender":
                    //    if (!desc)
                    //        query = query.OrderBy(p => p.Gender);
                    //    else
                    //        query = query.OrderByDescending(p => p.Gender);
                    //    break;
                    //case "id":
                    //    if (!desc)
                    //        query = query.OrderBy(p => p.Id);
                    //    else
                    //        query = query.OrderByDescending(p => p.Id);
                    //    break;
                    //case "startdate":
                    //    if (!desc)
                    //        query = query.OrderBy(p => p.StartDate);
                    //    else
                    //        query = query.OrderByDescending(p => p.StartDate);
                    //    break;
                }
            }


            if (limitOffset.HasValue)
            {
                query = query.Skip(limitOffset.Value).Take(limitRowCount.Value);
            }

            return query.ToList();
        }

        //public IEnumerable<LogUploadPaymentLine> GetData(out int totalRecords, int? limitOffset, int? limitRowCount, string orderBy, bool desc)
        //{
        //    return GetData(out totalRecords, null, null, null, limitOffset, limitRowCount, orderBy, desc);
        //}
    }
}
