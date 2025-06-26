using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Web.WebPages.OAuth;


namespace EDMS_Scheduler.Web
{
    public static class AuthConfig
    {
        public static void RegisterAuth()
        {
            // Per consentire agli utenti di questo sito di accedere utilizzando account di altri siti quali Microsoft, Facebook e Twitter,
            // è necessario eseguire l'aggiornamento del sito. Per ulteriori informazioni, visitare http://go.microsoft.com/fwlink/?LinkID=252166

            //OAuthWebSecurity.RegisterMicrosoftClient(
            //    clientId: "",
            //    clientSecret: "");

            //OAuthWebSecurity.RegisterTwitterClient(
            //    consumerKey: "",
            //    consumerSecret: "");

            //OAuthWebSecurity.RegisterFacebookClient(
            //    appId: "",
            //    appSecret: "");

            //OAuthWebSecurity.RegisterGoogleClient();
        }
    }
}
