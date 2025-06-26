using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace EDMS_Scheduler.Infrastructure
{
    public static class TextHelper
    {
        public static byte[] GetMD5Bytes(string input)
        {
            // step 1, calculate MD5 hash from input
            MD5 md5 = System.Security.Cryptography.MD5.Create();
            byte[] inputBytes = System.Text.Encoding.ASCII.GetBytes(input);
            byte[] hash = md5.ComputeHash(inputBytes);

            return hash;
        }

        public static string GetSHA1String(string text)
        {
            byte[] bytes = GetSHA1Bytes(text);
            StringBuilder sb = new StringBuilder();
            foreach (byte x in bytes)
            {
                sb.AppendFormat("{0:x2}", x);
            }
            return sb.ToString();
        }

        public static byte[] GetSHA1Bytes(string text)
        {
            UnicodeEncoding UE = new UnicodeEncoding();
            byte[] hashValue;
            byte[] message = UE.GetBytes(text);

            SHA1Managed hashString = new SHA1Managed();
            hashValue = hashString.ComputeHash(message);
            return hashValue;
        }

    }
}
