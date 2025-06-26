using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using System.Text.RegularExpressions;
using System.Web;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public class EmailValidator
    {
        // Regex pattern per una validazione più rigorosa
        private static readonly Regex EmailRegex = new Regex(
            @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // Pattern specifico per email Iyuno (nome.cognome@iyuno.com)
        private static readonly Regex IyunoEmailRegex = new Regex(
            @"^[a-zA-Z]+\.[a-zA-Z]+@iyuno\.com$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        /// <summary>
        /// Esegue una validazione base dell'email usando il formato standard
        /// </summary>
        public static bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            try
            {
                // Validazione usando la classe MailAddress di .NET
                var addr = new MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Esegue una validazione più rigorosa dell'email usando regex
        /// </summary>
        public static bool IsValidEmailStrict(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            return EmailRegex.IsMatch(email);
        }

        /// <summary>
        /// Verifica se l'email è nel formato Iyuno (nome.cognome@iyuno.com)
        /// </summary>
        public static bool IsValidIyunoEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            return IyunoEmailRegex.IsMatch(email);
        }

        /// <summary>
        /// Esegue una validazione completa dell'email con dettagli sugli errori
        /// </summary>
        public static (bool isValid, string errorMessage) ValidateEmailDetailed(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return (false, "L'email non può essere vuota");

            if (email.Length > 254)
                return (false, "L'email supera la lunghezza massima consentita di 254 caratteri");

            if (!email.Contains("@"))
                return (false, "L'email deve contenere il carattere @");

            var parts = email.Split('@');
            if (parts.Length != 2)
                return (false, "L'email deve contenere esattamente un carattere @");

            var localPart = parts[0];
            var domainPart = parts[1];

            if (localPart.Length > 64)
                return (false, "La parte locale dell'email supera i 64 caratteri");

            if (localPart.StartsWith(".") || localPart.EndsWith("."))
                return (false, "La parte locale non può iniziare o finire con un punto");

            if (!IsValidEmail(email))
                return (false, "Formato email non valido");

            return (true, "Email valida");
        }

        /// <summary>
        /// Verifica se il dominio dell'email è valido
        /// </summary>
        public static bool HasValidDomain(string email)
        {
            try
            {
                var addr = new MailAddress(email);
                var domain = addr.Host;

                // Verifica che il dominio abbia almeno un punto
                if (!domain.Contains("."))
                    return false;

                // Verifica che l'ultima parte del dominio sia almeno di 2 caratteri
                var lastPart = domain.Split('.').Last();
                if (lastPart.Length < 2)
                    return false;

                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}