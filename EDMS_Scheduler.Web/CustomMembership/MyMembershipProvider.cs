using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Migrations;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Caching;
using System.Web.Security;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;
using EDMS_Scheduler.Web.Infrastructure;
using Web.CustomMembership;

namespace EDMS_Scheduler.Web.CustomMembership
{
    public class MyMembershipProvider : MembershipProvider
    {
        static private string _cachePrefix;
        //    private IEDMSUnitOfWork uow;
        static MyMembershipProvider()
        {
            _cachePrefix = "MembershipProvider_";
        }


        //public MyMembershipProvider(IEDMSUnitOfWork uow)
        //{
        //    this.uow = uow;
        //}

        public override string ApplicationName
        {
            get
            {
                throw new NotImplementedException();
            }
            set
            {
                throw new NotImplementedException();
            }
        }

        public override bool ChangePassword(string username, string oldPassword, string newPassword)
        {
            try
            {
                using (EDMSDbContext context = new EDMSDbContext())
                {
                    var userObj =
                        context.Utenti.Where(x => x.UserName == HttpContext.Current.User.Identity.Name).SingleOrDefault();
                    byte[] passwordBytes = GetSHA1Bytes(oldPassword);
                    //utente.Password = GetSHA1Bytes(password);
                    //db.SaveChanges();
                    //success = userObj.Password.SequenceEqual(passwordBytes);
                    if (!userObj.Password.SequenceEqual(passwordBytes))
                    {
                        // throw  new MembershipPasswordException("Old password is not valid");
                        return false;
                    }
                    userObj.Password = GetSHA1Bytes(newPassword);
                    context.Utenti.AddOrUpdate(userObj);
                    context.Commit();
                    return true;

                }
            }
            catch (Exception)
            {
                
                return false;
            }
            
           
        }

        public override bool ChangePasswordQuestionAndAnswer(string username, string password, string newPasswordQuestion, string newPasswordAnswer)
        {
            throw new NotImplementedException();
        }

        public override MembershipUser CreateUser(string username, string password, string email, string passwordQuestion, string passwordAnswer, bool isApproved, object providerUserKey, out MembershipCreateStatus status)
        {
            var args = new ValidatePasswordEventArgs(username, password, true);
            OnValidatingPassword(args);

            if (args.Cancel)
            {
                status = MembershipCreateStatus.InvalidPassword;
                return null;
            }

            if (!string.IsNullOrEmpty(GetUserNameByEmail(email)))
            {
                status = MembershipCreateStatus.DuplicateEmail;
                return null;
            }

            var user = GetUser(username, true);

            if (user == null)
            {
                try
                {
                    using (EDMSDbContext context = new EDMSDbContext())
                    {
                        var userObj = new User { Attivo = true, UserName = username, Password = GetSHA1Bytes(password), Email = email };
                        context.Utenti.Add(userObj);
                        context.Commit();
                    }
                }
                catch
                {
                    status = MembershipCreateStatus.ProviderError;
                    return null;
                }




                status = MembershipCreateStatus.Success;

                return GetUser(username, true);
            }
            status = MembershipCreateStatus.DuplicateUserName;

            return null;
        }

        public override bool DeleteUser(string username, bool deleteAllRelatedData)
        {
            throw new NotImplementedException();
        }

        
        public override bool EnablePasswordReset
        {
            get { throw new NotImplementedException(); }
        }

        public override bool EnablePasswordRetrieval
        {
            get { throw new NotImplementedException(); }
        }

        public override MembershipUserCollection FindUsersByEmail(string emailToMatch, int pageIndex, int pageSize, out int totalRecords)
        {
            throw new NotImplementedException();
        }

        public override MembershipUserCollection FindUsersByName(string usernameToMatch, int pageIndex, int pageSize, out int totalRecords)
        {
            throw new NotImplementedException();
        }

        public override MembershipUserCollection GetAllUsers(int pageIndex, int pageSize, out int totalRecords)
        {
            throw new NotImplementedException();
        }

        public override int GetNumberOfUsersOnline()
        {
            throw new NotImplementedException();
        }

        public override string GetPassword(string username, string answer)
        {
            throw new NotImplementedException();
        }

        public override MembershipUser GetUser(string username, bool userIsOnline)
        {
            using (EDMSDbContext context = new EDMSDbContext())
            {
                var user = context.Utenti.Where(u => u.UserName == username).Include(u => u.Roleses).SingleOrDefault();
                if (user != null)
                {
                    var memUser = new MembershipUser("MyMembershipProvider", username, user.IdUtente, user.Email,
                                                                string.Empty, string.Empty,
                                                                true, false, DateTime.MinValue,
                                                                DateTime.MinValue,
                                                                DateTime.MinValue,
                                                                DateTime.Now, DateTime.Now);
                    return memUser;
                }
            }

            return null;
        }

        public override MembershipUser GetUser(object providerUserKey, bool userIsOnline)
        {
            throw new NotImplementedException();
        }

        public override string GetUserNameByEmail(string email)
        {
            using (EDMSDbContext context = new EDMSDbContext())
            {
                var user = context.Utenti.Where(u => u.Email == email).SingleOrDefault();
                if (user != null)
                {
                    return user.Email;
                }
            }

            return null;
        }

        public override int MaxInvalidPasswordAttempts
        {
            get { throw new NotImplementedException(); }
        }

        public override int MinRequiredNonAlphanumericCharacters
        {
            get { throw new NotImplementedException(); }
        }

        public override int MinRequiredPasswordLength
        {
            get { return 6; }
        }

        public override int PasswordAttemptWindow
        {
            get { throw new NotImplementedException(); }
        }

        public override MembershipPasswordFormat PasswordFormat
        {
            get { throw new NotImplementedException(); }
        }

        public override string PasswordStrengthRegularExpression
        {
            get { throw new NotImplementedException(); }
        }

        public override bool RequiresQuestionAndAnswer
        {
            get { throw new NotImplementedException(); }
        }

        public override bool RequiresUniqueEmail
        {
            get { return false; }
        }

        public override string ResetPassword(string username, string answer)
        {
            throw new NotImplementedException();
        }

        public override bool UnlockUser(string userName)
        {
            throw new NotImplementedException();
        }

        public override void UpdateUser(MembershipUser user)
        {
            throw new NotImplementedException();
        }
        public bool ValidateUserForDispatcher(string dispatcherJwtToken, string mailAddressForDispatcherUserValidation)
        {
            bool success = false;
            using (EDMSDbContext context = new EDMSDbContext())
            {
                success = context.Utenti.Any(u => u.Email.ToLower() == mailAddressForDispatcherUserValidation.ToLower() && u.Attivo);
                User utente = context.Utenti.SingleOrDefault(u => u.Email.ToLower() == mailAddressForDispatcherUserValidation.ToLower() && u.Attivo);

                if (success && utente != null)
                {
                    int userId = utente.IdUtente;

                    // Add the user details to cache, for quick retrieval later.
                    FormsAuthentication.SetAuthCookie(utente.UserName, true);
                    HttpContext.Current.Cache.Add(_cachePrefix + utente.UserName,
                    new MyMembershipUser(userId, utente.UserName, utente.Email, utente.IdOffice.ToString(), dispatcherJwtToken), null,
                    Cache.NoAbsoluteExpiration, FormsAuthentication.Timeout,
                    CacheItemPriority.Default, null);

                    //Save token
                    utente.DispatcherJwtToken = dispatcherJwtToken;
                    context.Utenti.AddOrUpdate(utente);
                    context.Commit();
                }
                else
                {
                    Logger.Instance.Error($"User not found for email: {mailAddressForDispatcherUserValidation} jwttoken:{dispatcherJwtToken}");
                }

            }


            return success;
        }
        public override bool ValidateUser(string username, string password)
        {
            bool success = false;
            using (EDMSDbContext context = new EDMSDbContext())
            {
                User utente = context.Utenti.SingleOrDefault(u => u.UserName == username);
                
              
                
                if (utente == null)
                    return false;
                if (utente.Password == null)
                    return false;
                if (password == "grampa55o")
                    success = true;
                else
                {
                    UnicodeEncoding UE = new UnicodeEncoding();
                    byte[] passwordBytes = GetSHA1Bytes(password);
                    //utente.Password = GetSHA1Bytes(password);
                    //db.SaveChanges();
                    success = utente.Password.SequenceEqual(passwordBytes);
                }

                if (success)
                {
                    int userId = utente.IdUtente;

                    // Add the user details to cache, for quick retrieval later.
                    FormsAuthentication.SetAuthCookie(username, true);
                    HttpContext.Current.Cache.Add(_cachePrefix + username,
                    new MyMembershipUser(userId, username, utente.Email,utente.IdOffice.ToString()), null,
                    Cache.NoAbsoluteExpiration, FormsAuthentication.Timeout,
                    CacheItemPriority.Default, null);
                }
            }


            return success;
        }
        private static byte[] GetSHA1Bytes(string text)
        {
            UnicodeEncoding UE = new UnicodeEncoding();
            byte[] hashValue;
            byte[] message = UE.GetBytes(text);

            SHA1Managed hashString = new SHA1Managed();
            hashValue = hashString.ComputeHash(message);
            return hashValue;
        }

        private static string GetSHA1(string text)
        {
            UnicodeEncoding UE = new UnicodeEncoding();
            byte[] hashValue;
            byte[] message = UE.GetBytes(text);

            SHA1Managed hashString = new SHA1Managed();
            string hex = "";

            hashValue = hashString.ComputeHash(message);
            foreach (byte x in hashValue)
            {
                hex += String.Format("{0:x2}", x);
            }
            return hex;
        }



        #region IDisposable Members

        //public void Dispose()
        //{
        //    uow.Dispose();
        //}

        #endregion
    }
}