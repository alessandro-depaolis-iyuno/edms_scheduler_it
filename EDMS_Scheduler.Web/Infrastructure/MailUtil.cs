using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using System.Web;

namespace Web.Infrastructure
{
    public  class MailUtil
    {
       
        private  MailAddress FROM = new MailAddress("edmsscheduler@iyuno.com");


        public void SendMail(string oggetto, string body, string[] A, string[] CC, string[] Bcc,string From)
        {
            MailMessage mail = new MailMessage();
            mail.From = !string.IsNullOrEmpty(From)?new MailAddress(From): FROM;
            foreach (string addr in A)
            {
                try
                {
                    mail.To.Add(new MailAddress(addr));
                }
                catch (Exception)
                {
                }
            }

            if (CC != null)
                foreach (string addr in CC)
                {
                    try
                    {
                        mail.CC.Add(new MailAddress(addr));
                    }
                    catch (Exception)
                    {
                    }
                }

            if (Bcc != null)
                foreach (string addr in Bcc)
                {
                    try
                    {
                        mail.Bcc.Add(new MailAddress(addr));
                    }
                    catch (Exception)
                    {
                    }
                }
            mail.IsBodyHtml = true;
            mail.Body = body;
            mail.Subject = oggetto;
            System.Net.Mail.SmtpClient cli = new SmtpClient();

            //  System.Net.NetworkCredential SMTPUserInfo = new System.Net.NetworkCredential(USER, PASSWORD);
           // cli.UseDefaultCredentials = true;
            //  cli.Credentials = SMTPUserInfo;
            cli.Send(mail);
        }

        public void SendMail(string oggetto, string body, string[] A, string[] CC, string[] Bcc, string From,List<Attachment> attachments)
        {
            MailMessage mail = new MailMessage();
            mail.From = !string.IsNullOrEmpty(From) ? new MailAddress(From) : FROM;
            foreach (string addr in A)
            {
                try
                {
                    mail.To.Add(new MailAddress(addr));
                }
                catch (Exception)
                {
                }
            }

            if (CC != null)
                foreach (string addr in CC)
                {
                    try
                    {
                        mail.CC.Add(new MailAddress(addr));
                    }
                    catch (Exception)
                    {
                    }
                }

            if (Bcc != null)
                foreach (string addr in Bcc)
                {
                    try
                    {
                        mail.Bcc.Add(new MailAddress(addr));
                    }
                    catch (Exception)
                    {
                    }
                }
            mail.IsBodyHtml = true;
            mail.Body = body;
            mail.Subject = oggetto;
            if (attachments.Count > 0)
            {
                foreach (Attachment a in attachments)
                {
                    mail.Attachments.Add(a);
                }
            }
            System.Net.Mail.SmtpClient cli = new SmtpClient();

            //  System.Net.NetworkCredential SMTPUserInfo = new System.Net.NetworkCredential(USER, PASSWORD);
            // cli.UseDefaultCredentials = true;
            //  cli.Credentials = SMTPUserInfo;
            cli.Send(mail);
        }
    }
}