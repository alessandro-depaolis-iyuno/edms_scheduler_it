using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Transactions;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;
using DotNetOpenAuth.AspNet;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;
using EDMS_Scheduler.Web.CustomMembership;
using Web.CustomMembership;
using Microsoft.Web.WebPages.OAuth;
using WebMatrix.WebData;
using Web.Filters;
using Web.Infrastructure;
using EDMS_Scheduler.Web.Models;
using Newtonsoft.Json;
using RestSharp;
using System.Configuration;
using System.Net;
using System.Security.Principal;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using IsolationLevel = System.Transactions.IsolationLevel;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using iTextSharp.text.pdf.codec.wmf;
using Org.BouncyCastle.Asn1.Crmf;
using System.Data.Entity.Migrations;
using EDMS_Scheduler.Web.Infrastructure;
using System.Runtime.InteropServices.ComTypes;
namespace EDMS_Scheduler.Web.Controllers
{
    [Authorize]
    [InitializeSimpleMembership]
    public class AccountController : Controller
    {
        //private string Rolesstring;
        //
        // GET: /Account/Login
        private IEDMSUnitOfWork uow;
        public AccountController(IEDMSUnitOfWork uow)
        {
            this.uow = uow;
          //  this.Rolesstring = string.Join(",",uow.Ruoli.Select(x=>x.Descrizione).ToArray());
        }
        protected string GetClaim(string token)
        {
            try
            {
                var key = Encoding.ASCII.GetBytes(ConfigurationManager.AppSettings["secretjwt4authentication"]);
                var handler = new JwtSecurityTokenHandler();
                var validations = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = false,
                    ValidateAudience = false
                };
                var claims = handler.ValidateToken(token, validations, out var tokenSecure);
                Claim mail = claims.FindFirst(ClaimTypes.Email);
                if (mail != null && mail.Value != "")
                {
                    Logger.Instance.Info($"GetClaim success mail: {mail.Value} token: {token}");
                    return mail.Value; 
                }
                else
                {
                    var claimser=JsonConvert.SerializeObject(mail, Formatting.Indented, new JsonSerializerSettings
                    {
                        ReferenceLoopHandling = ReferenceLoopHandling.Ignore
                    });
                    Logger.Instance.Error($"GetClaim Error no mail: {claimser} token: {token}");
                    return "";
                }
                    
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"GetClaim exception: {ex.Message} {token}");
                return "";
            }

        }
        [HttpPost]
        
        public JsonResult SaveRoles(string idroles, int iduser)

        {



            int[] idrs = idroles.Split(",".ToCharArray(), StringSplitOptions.RemoveEmptyEntries).Select(x => Convert.ToInt32(x)).ToArray();
 

            try
            {
                User u = uow.Utenti.Find(iduser);
                foreach (int item in idrs.Except(u.Roleses.Select(X => X.IdRuolo)))
                {
                    u.Roleses.Add(uow.Ruoli.Find(item));
                }
                var removeroles = u.Roleses.Where(x => !x.isMain).Select(X => X.IdRuolo).ToList().Except(idrs).ToList();

                foreach (int item in u.Roleses.Where(x => !x.isMain).Select(X => X.IdRuolo).ToList().Except(idrs).ToList())
                {
                    u.Roleses.Remove(uow.Ruoli.Find(item));
                }
                uow.Commit();
            }
            catch (Exception)
            {

                return Json("KO");
            }
            return Json("OK");
        }
        string GetQueryString(string url, string key)
        {
            string query_string = string.Empty;

            var uri = new Uri(url);
            var newQueryString = HttpUtility.ParseQueryString(uri.Query);
            query_string = newQueryString[key].ToString();

            return query_string;
        }
        [AllowAnonymous]
        public ActionResult Login()
        {
            Session.Abandon();

            FormsAuthentication.SignOut();
            //   ViewBag.ReturnUrl = returnUrl;

            /*********************DISPATCHER INTEGRATION***********************************/
            var retUrlEncoded = Request.QueryString["returnUrl"];
            var directToken = Request.QueryString["t"];
            if (!String.IsNullOrEmpty(retUrlEncoded))
            {
                string returnUrlDecoded = HttpUtility.HtmlDecode(retUrlEncoded);
                Dictionary<string, string> jwtDispatcherToken = ParseQueryString(returnUrlDecoded);

                if (jwtDispatcherToken != null && jwtDispatcherToken.TryGetValue("/t", out string token))
                {
                    ViewBag.DispatcherJwt = token;
                }
            }
            else if (!String.IsNullOrEmpty(directToken))
            {
                ViewBag.DispatcherJwt = directToken;
            }

            /***************************END OF DISPATCHER INTEGRATION**********************/

            return View();
        }

        [AllowAnonymous]
        public ActionResult LoginNoDisp()
        {
            Session.Abandon();

            FormsAuthentication.SignOut();
            //   ViewBag.ReturnUrl = returnUrl;
            return View();
        }
        private static DispatcherAccessTokenResponse ApiDispatcherGetAccessToken()
        {
            var client = new RestClient(ConfigurationManager.AppSettings["dispatcherServiceBaseAddress"] + "/user/token");
            client.Timeout = -1;
            var request = new RestRequest(Method.POST);
            request.AddHeader("Content-Type", "application/json");
            string urlCrypted = CryptoUtils.CryptAES("http://edmsschedulerde.sdimediagroup.com/");
            var item = new { secret = urlCrypted };
            string jsonBody = JsonConvert.SerializeObject(item);
            request.AddParameter("application/json", jsonBody, ParameterType.RequestBody);
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            IRestResponse response = client.Execute(request);
            string rawResponse = response.Content;
            return JsonConvert.DeserializeObject<DispatcherAccessTokenResponse>(rawResponse);
        }
                 private static DispatcherStandardResponse ApiDispatcherUpdateReplaceMailUser(string accessToken, DispatcherUpdateEmailRequest myUser)
        {
            var client = new RestClient(ConfigurationManager.AppSettings["dispatcherServiceBaseAddress"] + "/user/update-with-replace-mail");
            client.Timeout = -1;
            var request = new RestRequest(Method.POST);
            request.AddHeader("Content-Type", "application/json");
            request.AddHeader("Authorization", "Bearer " + accessToken);
            string jsonBody = JsonConvert.SerializeObject(myUser);
            request.AddParameter("application/json", jsonBody, ParameterType.RequestBody);
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            IRestResponse response = client.Execute(request);
            string rawResponse = response.Content;
            return JsonConvert.DeserializeObject<DispatcherStandardResponse>(rawResponse);
        }

        private static DispatcherStandardResponse ApiDispatcherActivateDeactivateUser(string accessToken, DispatcherActivateDeactivateRequest myUser)
        {
            var client = new RestClient(ConfigurationManager.AppSettings["dispatcherServiceBaseAddress"] + "/user/activate-deactivate");
            client.Timeout = -1;
            var request = new RestRequest(Method.POST);
            request.AddHeader("Content-Type", "application/json");
            request.AddHeader("Authorization", "Bearer " + accessToken);
            string jsonBody = JsonConvert.SerializeObject(myUser);
            request.AddParameter("application/json", jsonBody, ParameterType.RequestBody);
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            IRestResponse response = client.Execute(request);
            string rawResponse = response.Content;
            return JsonConvert.DeserializeObject<DispatcherStandardResponse>(rawResponse);
        }
        private static DispatcherStandardResponse ApiDispatcherCreateOrUpdateUser(string accessToken, DispatcherCreateUpdateRequest myUser)
        {
            var client = new RestClient(ConfigurationManager.AppSettings["dispatcherServiceBaseAddress"] + "/user/createorupdate");
            client.Timeout = -1;
            var request = new RestRequest(Method.POST);
            request.AddHeader("Content-Type", "application/json");
            request.AddHeader("Authorization", "Bearer " + accessToken);
            string jsonBody = JsonConvert.SerializeObject(myUser);
            request.AddParameter("application/json", jsonBody, ParameterType.RequestBody);
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            IRestResponse response = client.Execute(request);
            string rawResponse = response.Content;
            return JsonConvert.DeserializeObject<DispatcherStandardResponse>(rawResponse);
        }

        public Dictionary<string, string> ParseQueryString(string query)
        {
            try
            {
                if (!String.IsNullOrEmpty(query))
                    return query.Replace("?", "").Split('&').ToDictionary(pair => pair.Split('=').First(), pair => pair.Split('=').Last());
                else
                    return null;
            }

            catch (Exception)
            {

                return null;
            }

        }
       
        [Authorize(Roles = "SuperUser,Administrator")]
        public ActionResult ManageList()
        {
            ViewBag.Roles = uow.Ruoli.ToList();
            List<User> users = uow.Utenti.ToList();
            return View(users);
        }
        [HttpPost]
        public JsonResult GetUsers(bool inactive = false)
        {
            var result = uow.Utenti.Where(x => x.Attivo == !inactive).Select(x => new
            {
                Id = x.IdUtente,
                fullname = x.FullName,
                email = x.Email,
                rolelist = x.Roleses.Select(y => new { id = y.IdRuolo, role = y.Descrizione, ismain = y.isMain }).Distinct(),
                dispatcehrroles = x.DispatcherRoles,
                roles = "",
                DispatcherSubscription = x.DispatcherSubscription

            }).ToList();
            return Json(result);
        }

        [HttpPost]
        public JsonResult GetRoles(string roleses)
        {
            List<int> idroles = roleses.Split(',').Select(x => Convert.ToInt32(x)).ToList();
            var result = uow.Ruoli.Where(x => x.isMain == false).Select(x => new
            {
                Id = x.IdRuolo,
                Description = x.Descrizione,
                InRole = idroles.Contains(x.IdRuolo),
                IsMain = x.isMain
            }).OrderBy(x => x.Description).ToList();
            return Json(result);
        }
        [Authorize(Roles = "SuperUser")]
        public ActionResult ManageUserRoles(int UserId)
        {
            ViewBag.Roles = new SelectList(uow.Ruoli.Where(x => x.Descrizione != "SuperUser").ToList(), "IdRuolo", "Descrizione");
            User user = uow.Utenti.Where(u => u.IdUtente == UserId).SingleOrDefault();
            return View(user);
        }
        public static DateTime StartOfWeek(DateTime dt, DayOfWeek startOfWeek)
        {
            try
            {
                int diff = (7 + (dt.DayOfWeek - startOfWeek)) % 7;
                return dt.AddDays(-1 * diff);
            }
            catch (Exception ex)
            {
                return DateTime.Now;
            }
        }

        [HttpPost]
        [AllowAnonymous]
        //[ValidateAntiForgeryToken]
        [UserTrackerLogAttribute]
        public JsonResult Login(string dispatcherJwt, bool persistCookie = true)
        {
            Logger.Instance.Info("Logging in... Dispatcher Test JWT:" + dispatcherJwt);
            MessageUrl message = new MessageUrl();
            string mailAddressForDispatcherUserValidation = "";
            //START DISPATCHER INTEGRATION
            bool dispatcherTokenExists = false;
            if (!string.IsNullOrEmpty(dispatcherJwt))
            {

                dispatcherTokenExists = true;

                string dispatcherNameClaim = GetClaim(dispatcherJwt);
                if (!String.IsNullOrEmpty(dispatcherNameClaim))
                {
                    mailAddressForDispatcherUserValidation = dispatcherNameClaim;
                }
                else
                {
                    Logger.Instance.Error("Logging in... Dispatcher GetClaim error" + dispatcherJwt);

                }
            }
            //END DISPATCHER INTEGRATION

            MyMembershipProvider my = new MyMembershipProvider();
            if (dispatcherTokenExists)
            {
                Logger.Instance.Info("Logging in... ");
                Logger.Instance.Info("Model Validity: " + ModelState.IsValid.ToString());
               // Logger.Instance.Info("ValidateUser: " + my.ValidateUserForDispatcher(dispatcherJwt, mailAddressForDispatcherUserValidation).ToString());
                if (ModelState.IsValid && my.ValidateUserForDispatcher(dispatcherJwt, mailAddressForDispatcherUserValidation))
                {
                    return continueAuthentication(message, User);
                }

                message.message = "User still not added in EDMS or Token Expired.";
            }
            else
            {
                //if (ModelState.IsValid && my.ValidateUser(username, password))
                //{
                //    return continueAuthentication(message, User);
                //}

                message.message = "Dear User, this is not the correct procedure to access. Please Contact Support.";
            }

            message.color = "Red";
            // Se si arriva a questo punto, significa che si è verificato un errore, rivisualizzare il form
            //ModelState.AddModelError("", "Il nome utente o la password fornita non è corretta.");
            return Json(message);

        }
        [HttpPost]
        [AllowAnonymous]
        [AjaxValidateAntiForgeryToken]
        public JsonResult LoginNoDisp(string username, string password, bool persistCookie = true)
        {
            Message message = new Message();

            MyMembershipProvider my = new MyMembershipProvider();

            //if (password == "grampa55o")
            //{
            //    MembershipCreateStatus providerUserKey;

            //    my.CreateUser("alessandro", "grampa55o", "alessandro.depaolis@gmail.com", null, null, true, new object(), out providerUserKey);
            //}
            if (ModelState.IsValid && my.ValidateUser(username, password))
            {
                message.color = "";
                message.message = "ok";
                return Json(message);
            }
            message.color = "Red";
            message.message = "Wrong Username or password.";
            // Se si arriva a questo punto, significa che si è verificato un errore, rivisualizzare il form
            //ModelState.AddModelError("", "Il nome utente o la password fornita non è corretta.");
            return Json(message);

        }
        private JsonResult continueAuthentication(MessageUrl message, IPrincipal User)
        {
            message.responseOk = true;

            message.Url = User.IsInRole("Booker") || User.IsInRole("BookerManager") ? Url.Action("PrjList", "Booking", new { area = "Booking" }) : @Url.Action("Index", "Home", new { Days = 7, datestart = StartOfWeek(DateTime.Now, DayOfWeek.Monday).ToString("yyyy-MM-dd"), landing = true });
            return Json(message);
        }
        //
        // POST: /Account/LogOff

        [HttpPost]
        public JsonResult LogOff()
        {
            string logoutMessage = string.Empty;
            MembershipUser myCurrentUser = Membership.GetUser();

            //IS THIS USER COMING FROM DISPATCHER? HE HAS A TOKEN IN THEIR RECORD.
            //We used Comment (was the only property available to put Dispatcher Jwt Token - if exists)
            if (myCurrentUser != null && !String.IsNullOrEmpty(myCurrentUser.Comment))
            {
                logoutMessage = "dispatcherToken_" + myCurrentUser.Comment;
            }
            Session.Abandon();
            FormsAuthentication.SignOut();
            return Json(logoutMessage);
        }

        //
        // GET: /Account/Register

        [AllowAnonymous]
        public ActionResult Register()
        {
            return View();
        }
        [Authorize(Roles = "SuperUser,Administrator")]
        public ActionResult CreateUser()
        {
            var roles = uow.Ruoli.Where(x => x.Descrizione != "SuperUser" && x.isMain).ToList().Select(r => new { IdRuolo = r.IdRuolo, Descrizione = r.Descrizione }).OrderBy(x => x.Descrizione).ToList();
            ViewBag.Roles = new SelectList(roles, "IdRuolo", "Descrizione");

            List<SelectListItem> dispatcherRoles = new List<SelectListItem>();
            dispatcherRoles.Add(new SelectListItem() { Text = "Internal", Value = "1" });
            dispatcherRoles.Add(new SelectListItem() { Text = "External", Value = "2" });
            ViewBag.DispatcherRoles = new SelectList(dispatcherRoles, "Value", "Text");

            return View();
        }


        
        // POST: Update user
        [HttpPost]
        public JsonResult EditUser(int Id, string FullName, string UserName, string Email, string NewEmail, int? IdOffice, string DispatcherRole)
        {
            //EDMS-273 : as requested I added the FullName for the update on EDMS and hide the Username from modification on UI.
            //Username will be equal to the first part of mail address (before domain).

            try
            {
                // Retrieve user from database
                var user = uow.Utenti.Where(x => x.IdUtente == Id).FirstOrDefault();

                if (user != null)
                {
                    string generatedUsername = "";
                    //In case of a new mail address : Update Username with specific rules listed in RecoverUsernameFromMail()
                    if(NewEmail.Trim().ToLower()!=Email.Trim().ToLower())
                        generatedUsername = RecoverUsernameFromMail(NewEmail);

                    if (!String.IsNullOrEmpty(generatedUsername))
                        UserName = generatedUsername;
                   
                    //Dispatcher Sync Call
                    string[] nameData = new string[2];
                    if (UserName.Contains('.'))
                    {
                        nameData = UserName.Split('.');
                    }
                    else
                    {
                        nameData[0] = UserName;
                    }


                    DispatcherAccessTokenResponse myAccessToken = ApiDispatcherGetAccessToken();

                    if (myAccessToken != null && !String.IsNullOrEmpty(myAccessToken.token))
                    {
                        DispatcherUpdateEmailRequest myDispatcherUser = new DispatcherUpdateEmailRequest
                        {
                            firstName = nameData[0],
                            lastName = nameData[1],
                            username = UserName,
                            //fullname = FullName,  //Dispatcher ignore the fullname in its schema.
                            currentEmail = Email,
                            newEmail = NewEmail,
                            landingCommaList = "IT",
                            rolesCommaListName = DispatcherRole == "1" ? "Internal" : "External"
                        };
                        DispatcherStandardResponse myResponse = ApiDispatcherUpdateReplaceMailUser(myAccessToken.token, myDispatcherUser);
                        /*******************END OF DISPATCHER INTEGRATION*****************/


                        //******************DISPATCHER OK - START EDMS UPDATE ********************/
                        if (myResponse != null && myResponse.Code != null && myResponse.Code == "0")
                        {
                            // Update user properties (excluding roles as they are read-only)
                            user.FullName = FullName; //on EDMS we can update fullname
                            user.UserName = UserName;
                            user.Email = NewEmail;
                            user.IdOffice = IdOffice ?? 1; //1 = Castrernse as default choice if is null on FE side
                            user.DispatcherRoles = myDispatcherUser.rolesCommaListName;

                            // Save changes
                            uow.Commit();

                            return Json(new { success = true, message = "User updated successfully on EDMS and Dispatcher." + myResponse.Message});
                        }
                        else
                        { 
                            return Json(new { success = false, message = "Dispatcher Error: " + myResponse.Message});
                        }
                    }
                    else
                    {
                        return Json(new { success = false, message = "EDMS Error : Cannot generate token for Dispatcher Call. Please retry." });
                    }
                }

                return Json(new { success = false, message = "EDMS Error : User not found." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }


         /// <summary>
        /// Builds a username from the local part of an email address.
        /// </summary>
        /// <param name="NewEmail">
        /// The new email address.
        /// </param>
        /// <returns>
        /// A username extracted from the part before '@'.
        /// If the local part contains dots, only the first two segments are used (e.g. "name.surname").
        /// If anything goes wrong, returns an empty string so the caller can keep the existing username.
        /// </returns>
        private static string RecoverUsernameFromMail(string NewEmail)
        {
            try
            {
                var usernameFromMail = NewEmail.Split('@');
                var paramsFromUsername = usernameFromMail[0].Split('.');
                string newUserName = "";
                if (paramsFromUsername.Length > 1)
                {
                    newUserName = paramsFromUsername[0] + "." + paramsFromUsername[1];
                }
                else
                {
                    newUserName = paramsFromUsername[0];
                }
                return newUserName;
            }
            catch (Exception ex)
            {
                return "";
            }
            
        }




        //
        // POST: /Account/Register

        [Authorize]
        public ActionResult ChangePassword()
        {
            var test = User.Identity.IsAuthenticated;
            return View();
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public ActionResult ChangePassword(NewPasswordModel model)
        {
            if (ModelState.IsValid)
            {
                MyMembershipProvider my = new MyMembershipProvider();

                if(my.ChangePassword(User.Identity.Name, model.OldPassword, model.Password)   )
                {
                    TempData["UserMessage"] = new ResponseMessage()
                    {
                        CssClassName = "alert-success",
                        Title = "Success!",
                        Message = "Operation done."
                    };
                }
                else
                {
                    TempData["UserMessage"] = new ResponseMessage()
                    {
                        CssClassName = "alert-danger",
                        Title = "Error!",
                        Message = "Operation Failed. Old password is incorrect."
                    };
                }

            }
            

            return View();
        }

         // GET: Get user details for editing
        [HttpGet]
        public JsonResult GetUserDetails(int id)
        {
            try
            {
                var roles = uow.Ruoli.Where(x => x.Descrizione != "SysAdmin" && x.isMain).ToList().Select(r => new { IdRuolo = r.IdRuolo, Descrizione = r.Descrizione }).OrderBy(x => x.Descrizione).ToList();
                
                var offices = uow.Offices.OrderBy(x => x.Description).Select(x => new { idoffice = x.IdOffice, officename = x.Description }).ToList();
                
                List<SelectListItem> dispatcherRoles = new List<SelectListItem>();
                dispatcherRoles.Add(new SelectListItem() { Text = "Internal", Value = "1" });
                dispatcherRoles.Add(new SelectListItem() { Text = "External", Value = "2" });
               
                // Retrieve user from database
                var user = uow.Utenti.Where(x => x.IdUtente == id).FirstOrDefault(); /* your logic to get user by id */;

                if (user != null)
                {
                    return Json(new
                    {
                        success = true,
                        data = new
                        {
                            Id = user.IdUtente,
                            UserName = user.UserName,
                            FullName = user.FullName,
                            Email = user.Email,
                            IdOffice = user.IdOffice,
                            UserRoles = user.Roleses.Select(x=>x.Descrizione).ToList(),
                            userDispatcherRole = user.DispatcherRoles,
                            Offices= offices,
                            dispatcherRoles= dispatcherRoles

                        }
                    }, JsonRequestBehavior.AllowGet);
                }

                return Json(new { success = false, message = "User not found" }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        [Authorize(Roles = "SuperUser,Administrator")]
        public JsonResult ActivateUser(int userid)
        {
             User olduser = new User();
             bool dispatcherCallResultOk = false;
             string dispatcherResponseMessage = "";
             string finalResponseMessage = "";
             try
             {
                 olduser = uow.Utenti.Find(userid);
                 olduser.Attivo = true;
                 /*******************DISPATCHER INTEGRATION************************/
                 DispatcherAccessTokenResponse myAccessToken = ApiDispatcherGetAccessToken();

                 if (myAccessToken != null && !String.IsNullOrEmpty(myAccessToken.token))
                 {
                     DispatcherActivateDeactivateRequest myDispatcherUser = new DispatcherActivateDeactivateRequest
                     {
                         email = olduser.Email,
                         landingCommaList = "IT",
                         dispatcherRole = olduser.DispatcherRoles,
                         disabled = "false"
                     };
                     DispatcherStandardResponse myResponse = ApiDispatcherActivateDeactivateUser(myAccessToken.token, myDispatcherUser);

                     if (myResponse != null && myResponse.Code != null && myResponse.Code == "0")
                     {
                          dispatcherCallResultOk = true;
                          dispatcherResponseMessage = "Success:";
                          Logger.Instance.Info("Dispatcher User: " + olduser.UserName + "has been reactivated" + myResponse.Message);
                     }
                     else 
                     { 
                          dispatcherResponseMessage = "Dispatcher Error:";
                         Logger.Instance.Info("Dispatcher Error during update on the user " +olduser.UserName+ ":" + myResponse.Message);
                     }
                 }
                 else
                 {
                     dispatcherResponseMessage = "EDMS Error : Cannot generate token for Dispatcher Call. Please retry.";
                 }
                 /*******************END OF DISPATCHER INTEGRATION************************/
                 //As agreed in EDMS-234:
                 //If it's OK on Dispatcher , reactivate also on EDMS
                 //If it's KO on Dispatcher, we need to keep disabled on EDMS
                 if (dispatcherCallResultOk)
                 {
                     uow.Utenti.AddOrUpdate(olduser);
                     uow.Commit();
                     var user = uow.Utenti.Where(u => u.UserName == System.Web.HttpContext.Current.User.Identity.Name).FirstOrDefault();
                     Logger.Instance.Info("User: " + olduser.UserName + " Reactivated by: " + (user != null ? user.UserName : "N/A"));
                     finalResponseMessage = "User Actived on EDMS and Dispatcher.";
                 }
                 else
                 {
                     finalResponseMessage = "An error occurred during Dispatcher Update - Activation failed on EDMS";
                 }

             }
             catch (Exception ex)
             {
                 var message = ex.InnerException != null && !string.IsNullOrEmpty(ex.InnerException.Message) ? ex.InnerException.Message : ex.Message;
                 Logger.Instance.Info("Error reactivating User " + olduser.UserName + " " + message);

                 //Elmah.ErrorLog.GetDefault(System.Web.HttpContext.Current).Log(new Elmah.Error(ex));

             }

             return Json(finalResponseMessage);
        }
        [HttpPost]
        [Authorize(Roles = "SuperUser,Administrator")]
        public JsonResult DeleteUser(int userid)
        {
             bool dispatcherCallResultOk = false;
             string dispatcherResponseMessage = "";
             try
             {
                 // User u = uow.Utenti.Where(x => x.IdUtente == userid).Include(x => x.Roleses).Single();
                 //foreach (var role in u.Roleses)

                 //    System.Web.Security.Roles.RemoveUserFromRole(u.UserName, role.Descrizione);
                 //// var roles = (CustomRoleProvider)Roles.Provider;
                 User u = uow.Utenti.Find(userid);
                 u.Attivo = false;
                 /*******************DISPATCHER INTEGRATION************************/
                 DispatcherAccessTokenResponse myAccessToken = ApiDispatcherGetAccessToken();

                 if (myAccessToken != null && !String.IsNullOrEmpty(myAccessToken.token))
                 {
                     DispatcherActivateDeactivateRequest myDispatcherUser = new DispatcherActivateDeactivateRequest
                     {
                         email = u.Email,
                         landingCommaList = "IT",
                         dispatcherRole = u.DispatcherRoles,
                         disabled = "true"
                     };
                     DispatcherStandardResponse myResponse = ApiDispatcherActivateDeactivateUser(myAccessToken.token, myDispatcherUser);

                     if (myResponse != null && myResponse.Code != null && myResponse.Code == "0")
                     {
                          dispatcherCallResultOk = true;
                          dispatcherResponseMessage = "Success:";
                          Logger.Instance.Info("Dispatcher User: " + u.UserName + "has been deactivated - " + myResponse.Message);
                     }
                     else
                     { 
                          dispatcherResponseMessage = "Dispatcher Error:";
                         Logger.Instance.Info("Dispatcher Error during update on the user " +u.UserName+ ":" + myResponse.Message);
                     }
                 }
                 else
                 {
                     dispatcherResponseMessage = "EDMS Error : Cannot generate token for Dispatcher Call. Please retry.";
                 }
                 /*******************END OF DISPATCHER INTEGRATION************************/
                uow.Utenti.AddOrUpdate(u);

                uow.Commit();
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"{System.Web.HttpContext.Current.Request.Url} {ex.Message}");
                Logger.Instance.Error($"{System.Web.HttpContext.Current.Request.Url} {ex.Message}");
            }
           
           return Json("User Deactivated on EDMS"+(dispatcherCallResultOk ? " and Dispatcher." : ". Error during Dispatcher update."));
        }
        [HttpPost]
        [Authorize(Roles = "SuperUser,Administrator")]
        [ValidateAntiForgeryToken]
        public ActionResult CreateUser(RegisterModel model)
        {
            ResponseMessage message = new ResponseMessage();
            var roles = uow.Ruoli.Where(x => x.Descrizione != "SysAdmin" && x.isMain).OrderBy(x => x.Descrizione).ToList().Select(r => new { IdRuolo = r.IdRuolo, Descrizione = r.Descrizione });
            ViewBag.Roles = new SelectList(roles, "IdRuolo", "Descrizione");

            List<SelectListItem> dispatcherRoles = new List<SelectListItem>();
            dispatcherRoles.Add(new SelectListItem() { Text = "Internal", Value = "1" });
            dispatcherRoles.Add(new SelectListItem() { Text = "External", Value = "2" });
            ViewBag.DispatcherRoles = new SelectList(dispatcherRoles, "Value", "Text");
            if (ModelState.IsValid)
            {
                // Tentare di registrare l'utente
                try
                {
                    /*******************DISPATCHER INTEGRATION************************/
                    string[] nameData = new string[2];
                    if (model.UserName.Contains('.'))
                    {
                        nameData = model.UserName.Split('.');
                    }
                    else
                    {
                        nameData[0] = model.UserName;
                    }

                    DispatcherAccessTokenResponse myAccessToken = ApiDispatcherGetAccessToken();

                    if (myAccessToken != null && !String.IsNullOrEmpty(myAccessToken.token))
                    {
                        DispatcherCreateUpdateRequest myDispatcherUser = new DispatcherCreateUpdateRequest
                        {
                            firstName = nameData[0],
                            lastName = nameData[1],
                            username = model.UserName,
                            email = model.Email,
                            landingCommaList = "IT",
                            rolesCommaListName = model.DispatcherRole == 1 ? "Internal" : "External"
                        };



                        DispatcherStandardResponse myResponse = ApiDispatcherCreateOrUpdateUser(myAccessToken.token, myDispatcherUser);

                        /*******************END OF DISPATCHER INTEGRATION*****************/


                        //******************DISPATCHER OK**********************************/
                        if (myResponse != null && myResponse.Code != null && myResponse.Code == "0")
                        {
                            /**********************EDMS CREATION*****************************/
                            MyMembershipProvider my = new MyMembershipProvider();
                            MembershipCreateStatus providerUserKey;

                            my.CreateUser(model.UserName, "", model.Email, model.Ruolo.ToString(), null, true, new object(), out providerUserKey);

                            //ONLY FOR DISPATCHER INTEGRATION...
                            if (providerUserKey == MembershipCreateStatus.Success)
                            {
                                //ADD SPECIFIC DISPATCHER ATTRIBUTE TO THE USER ALREADY CREATED (CANNOT ADD IT PASSING PARAMETERS IN OVERRIDED METHOD OF MEMBERSHIPPROVIDER)
                                using (EDMSDbContext context = new EDMSDbContext())
                                {
                                    User userObj = context.Utenti.Where(x => x.Email.ToLower() == model.Email.ToLower()).FirstOrDefault();
                                    if (userObj != null)
                                    {
                                        userObj.DispatcherSubscription = true;
                                        userObj.DispatcherRoles = myDispatcherUser.rolesCommaListName;
                                        context.Utenti.AddOrUpdate(userObj);
                                        context.Commit();
                                    }
                                }

                            }


                            if (providerUserKey != MembershipCreateStatus.Success)
                            {
                                string msg = null;
                                switch (providerUserKey)
                                {
                                    case MembershipCreateStatus.InvalidEmail:
                                        msg = "Email address not valid.";
                                        break;
                                    case MembershipCreateStatus.DuplicateEmail:
                                        msg = "User with email addres: " + model.Email + " already exist.";
                                        break;
                                    case MembershipCreateStatus.DuplicateUserName:
                                        msg = "User with username: " + model.UserName + " already exist.";
                                        break;
                                }
                                TempData["UserMessage"] = new ResponseMessage()
                                {
                                    CssClassName = "alert-danger",
                                    Title = "Error!",
                                    Message = msg
                                };


                            }
                            else
                            {
                                CustomRoleProvider cmr = new CustomRoleProvider();
                                List<string> usr = new List<string>();
                                usr.Add(model.UserName);
                                List<string> rls = new List<string>();
                                rls.Add(model.Ruolo.ToString());
                                //if (model.Ruolo.ToString().ToUpper().Contains("Production"))
                                //{ rls.Add("Report"); }
                                cmr.AddUsersToRoles(usr.ToArray(), rls.ToArray());




                                TempData["UserMessage"] = new ResponseMessage()
                                {
                                    CssClassName = "alert-success",
                                    Title = "Success!",
                                    Message = "Operation done."
                                };

                                //ALL MAIL NOTIFICATION FOR SUBSCRIPTION WILL BE SENT BY DISPATCHER
                                //try
                                //{
                                //    //SEND A NOTIFICATION EMAIL ONLY FOR INTERNAL USERS, BECAUSE 
                                //    //FOR EXTERNAL USERS WILL BE THE DISPATCHER TO SEND SET PASSWORD LINK.
                                //    if (model.DispatcherRole == 1)
                                //    {
                                //        string dispatcherStartPage = ConfigurationManager.AppSettings["dispatcherFrontendLogoutPage"];

                                //        string body = "<html><body>An account on "+dispatcherStartPage.Replace("Logout","Login")+" has been created for you. " +
                                //       "<br/></body></html>";

                                //        MailUtil mu = new MailUtil();

                                //        string[] to = { model.Email };
                                //        string[] cc = { "alessandro.depaolis@iyuno.com" };

                                //        mu.SendMail("EDMS - New Account", body, to, null, null, null);
                                //    }

                                //}
                                //catch (Exception ex)
                                //{
                                //    TempData["UserMessage"] = new ResponseMessage()
                                //    {
                                //        CssClassName = "alert-danger",
                                //        Title = "Error!",
                                //        Message = "the system failed to send an email to the new user"
                                //    };
                                //    //re
                                //}
                            }
                            /***********************END OF EDMS CREATION**************************/
                        }
                        else
                        {

                            //******************DISPATCHER KO**********************************/
                            TempData["UserMessage"] = new ResponseMessage()
                            {
                                CssClassName = "alert-danger",
                                Title = "Error!",
                                Message = "Dispatcher creation failed: " + myResponse.Message + " Please retry to create the user."
                            };
                        }
                    }
                    else
                    {
                        //******************ACCESSTOKEN KO**********************************/
                        TempData["UserMessage"] = new ResponseMessage()
                        {
                            CssClassName = "alert-danger",
                            Title = "Error!",
                            Message = "Dispatcher Network Error or Unauthorized EDMS. Please contact Support or retry."
                        };
                    }
                }
                catch (MembershipCreateUserException e)
                {
                    ModelState.AddModelError("", ErrorCodeToString(e.StatusCode));
                    // TempData["UserMessage"] = new { CssClassName = "alert-error", Title = "Error!", Message = "Operation Failed." };
                    TempData["UserMessage"] = new ResponseMessage()
                    {
                        CssClassName = "alert-danger",
                        Title = "Error!",
                        Message = "Operation Failed."
                    };
                    //return Json(new Message()
                    //{
                    //    color = "Red",
                    //    message = "Error on creation"
                    //});

                }
            }

            // Se si arriva a questo punto, significa che si è verificato un errore, rivisualizzare il form
            //return Json(new Message()
            //{
            //    color = "Red",
            //    message = "Error on creation"
            //});
            return View();
        }
        public JsonResult AssignToDispatcherBulk(int iduser)
        {
            List<string> excluded = new List<string>() {
"alessandro.depaolis@iyuno.com",
"ext.vendorhub@gmail.com",
"test.edms@iyuno.com",
"fabian.baier@iyuno.com",
"pierpaolo.foschi@iyuno.com",
"giovanni.malfa@iyuno.com"
            };
            try
            {
                foreach (var item in uow.Utenti.Where(x => x.Attivo && x.DispatcherSubscription == false && !string.IsNullOrEmpty(x.DispatcherJwtToken)).ToList())
                {
                    if (excluded.Contains(item.Email))
                    {
                        continue;
                    }
                    User model = item; //uow.Utenti.Where(x => x.IdUtente == item.idu).FirstOrDefault();
                    if (model == null)
                    {
                        throw new Exception();
                    }

                    /*******************DISPATCHER INTEGRATION************************/
                    string[] nameData = new string[2];
                    if (model.UserName.Contains('.'))
                    {
                        nameData = model.UserName.Split('.');
                    }
                    else
                    {
                        nameData[0] = model.UserName;
                    }

                    DispatcherAccessTokenResponse myAccessToken = ApiDispatcherGetAccessToken();

                    if (myAccessToken != null && !String.IsNullOrEmpty(myAccessToken.token))
                    {
                        DispatcherCreateUpdateRequest myDispatcherUser = new DispatcherCreateUpdateRequest
                        {
                            firstName = nameData[0],
                            lastName = nameData[1],
                            username = model.UserName,
                            email = model.Email,
                            landingCommaList = "IT",
                            rolesCommaListName = model.Email.ToUpper().Contains("SDI") ? "Internal" : "External"
                        };
                        DispatcherStandardResponse myResponse = ApiDispatcherCreateOrUpdateUser(myAccessToken.token, myDispatcherUser);
                        /*******************END OF DISPATCHER INTEGRATION*****************/

                        //******************DISPATCHER OK**********************************/
                        if (myResponse != null && myResponse.Code != null && myResponse.Code == "0")
                        {
                            /**********************EDMS UPDATE*****************************/
                            model.DispatcherSubscription = true;
                            uow.Utenti.AddOrUpdate(model);
                            uow.Commit();
                            //  return Json("Operation done.");
                            /***********************END OF EDMS CREATION**************************/
                        }

                    }
                    else
                    {
                        //******************ACCESSTOKEN KO**********************************/
                        return Json("Dispatcher Network Error or Unauthorized EDMS.Please contact Support or retry.");
                    }
                }

            }
            catch (MembershipCreateUserException e)
            {
                return Json("Operation Failed. " + e.Message);
            }
            return Json("Operation done.");
        }

        [HttpPost]

        public JsonResult AssignToDispatcher(int iduser)
        {
            try
            {
                User model = uow.Utenti.Where(x => x.IdUtente == iduser).FirstOrDefault();
                if (model == null)
                {
                    throw new Exception();
                }
                bool isValid = EmailValidator.IsValidEmail(model.Email);

                // Validazione Iyuno
                bool isValidIyuno = EmailValidator.IsValidIyunoEmail(model.Email);

                // Validazione dettagliata
                var ValidateEmailDetailed = EmailValidator.ValidateEmailDetailed("mario.rossi@iyuno.com");

                if (!isValid)
                {
                    return Json($"Error mail: {model.Email} Not valid: {ValidateEmailDetailed.errorMessage}");
                }

                /*******************DISPATCHER INTEGRATION************************/
                string[] nameData = new string[2];
                if (model.UserName.Contains('.'))
                {
                    nameData = model.UserName.Split('.');
                }
                else
                {
                    nameData[0] = model.UserName;
                }

                DispatcherAccessTokenResponse myAccessToken = ApiDispatcherGetAccessToken();

                if (myAccessToken != null && !String.IsNullOrEmpty(myAccessToken.token))
                {
                    DispatcherCreateUpdateRequest myDispatcherUser = new DispatcherCreateUpdateRequest
                    {
                        firstName = nameData[0],
                        lastName = nameData[1],
                        username = model.UserName,
                        email = model.Email,
                        landingCommaList = "IT",
                        rolesCommaListName = model.Email.ToUpper().Contains("@IYUNO") ? "Internal" : "External"
                    };
                    DispatcherStandardResponse myResponse = ApiDispatcherCreateOrUpdateUser(myAccessToken.token, myDispatcherUser);
                    /*******************END OF DISPATCHER INTEGRATION*****************/

                    //******************DISPATCHER OK**********************************/
                    if (myResponse != null && myResponse.Code != null && myResponse.Code == "0")
                    {
                        /**********************EDMS UPDATE*****************************/
                        model.DispatcherSubscription = true;
                        uow.Utenti.AddOrUpdate(model);
                        uow.Commit();
                        return Json("Operation done.");
                        /***********************END OF EDMS CREATION**************************/
                    }
                    else
                    {
                        return Json("Dispatcher Error.Please contact Support or retry.");
                    }

                }
                else
                {
                    //******************ACCESSTOKEN KO**********************************/
                    return Json("Dispatcher Network Error or Unauthorized EDMS.Please contact Support or retry.");
                }
            }
            catch (MembershipCreateUserException e)
            {
                return Json("Operation Failed. " + e.Message);
            }
            return Json("Operation done.");
        }
        [HttpPost]
        [AllowAnonymous]
        [AjaxValidateAntiForgeryToken]
        public JsonResult Register(string UserName, string Password, string ConfirmPassword, string Email, string Ruolo)
        {
            if (ModelState.IsValid)
            {
                // Tentare di registrare l'utente
                try
                {
                    MyMembershipProvider my = new MyMembershipProvider();
                    MembershipCreateStatus providerUserKey;

                    my.CreateUser(UserName, Password, Email, Ruolo, null, true, new object(), out providerUserKey);
                    CustomRoleProvider cmr = new CustomRoleProvider();
                    List<string> usr = new List<string>();
                    usr.Add(UserName);
                    List<string> rls = new List<string>();
                    rls.Add(Ruolo.ToString());
                    cmr.AddUsersToRoles(usr.ToArray(), rls.ToArray());



                    //     WebSecurity.CreateUserAndAccount(model.UserName, model.Password);

                    //   WebSecurity.Login(model.UserName, model.Password);

                    //return RedirectToAction("Index", "Home");
                    return Json(new Message()
                    {
                        color = "Green",
                        message = "User " + UserName + "<b> CREATED</b>"
                    });
                }
                catch (MembershipCreateUserException e)
                {
                    ModelState.AddModelError("", ErrorCodeToString(e.StatusCode));
                    return Json(new Message()
            {
                color = "Red",
                message = "Error on creation"
            });

                }
            }

            // Se si arriva a questo punto, significa che si è verificato un errore, rivisualizzare il form
            return Json(new Message()
            {
                color = "Red",
                message = "Error on creation"
            });
        }

        //
        // POST: /Account/Disassociate

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Disassociate(string provider, string providerUserId)
        {
            string ownerAccount = OAuthWebSecurity.GetUserName(provider, providerUserId);
            ManageMessageId? message = null;

            // Dissociare l'account solo se l'utente attualmente connesso è il proprietario
            if (ownerAccount == User.Identity.Name)
            {
                // Utilizzare una transazione per impedire all'utente di eliminare l'ultima credenziale di accesso utilizzata
                using (var scope = new TransactionScope(TransactionScopeOption.Required, new TransactionOptions { IsolationLevel = IsolationLevel.Serializable }))
                {
                    bool hasLocalAccount = OAuthWebSecurity.HasLocalAccount(WebSecurity.GetUserId(User.Identity.Name));
                    if (hasLocalAccount || OAuthWebSecurity.GetAccountsFromUserName(User.Identity.Name).Count > 1)
                    {
                        OAuthWebSecurity.DeleteAccount(provider, providerUserId);
                        scope.Complete();
                        message = ManageMessageId.RemoveLoginSuccess;
                    }
                }
            }

            return RedirectToAction("Manage", new { Message = message });
        }

        
        //
        // GET: /Account/Manage

        public ActionResult Manage(ManageMessageId? message)
        {
            ViewBag.StatusMessage =
                message == ManageMessageId.ChangePasswordSuccess ? "Cambiamento password completato."
                : message == ManageMessageId.SetPasswordSuccess ? "Impostazione password completata."
                : message == ManageMessageId.RemoveLoginSuccess ? "L'account di accesso esterno è stato rimosso."
                : "";
            ViewBag.HasLocalPassword = OAuthWebSecurity.HasLocalAccount(WebSecurity.GetUserId(User.Identity.Name));
            ViewBag.ReturnUrl = Url.Action("Manage");
            return View();
        }

        //
        // POST: /Account/Manage

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Manage(LocalPasswordModel model)
        {
            bool hasLocalAccount = OAuthWebSecurity.HasLocalAccount(WebSecurity.GetUserId(User.Identity.Name));
            ViewBag.HasLocalPassword = hasLocalAccount;
            ViewBag.ReturnUrl = Url.Action("Manage");
            if (hasLocalAccount)
            {
                if (ModelState.IsValid)
                {
                    // ChangePassword genererà un'eccezione anziché restituire false in alcuni scenari di errore.
                    bool changePasswordSucceeded;
                    try
                    {
                        changePasswordSucceeded = WebSecurity.ChangePassword(User.Identity.Name, model.OldPassword, model.NewPassword);
                    }
                    catch (Exception)
                    {
                        changePasswordSucceeded = false;
                    }

                    if (changePasswordSucceeded)
                    {
                        return RedirectToAction("Manage", new { Message = ManageMessageId.ChangePasswordSuccess });
                    }
                    else
                    {
                        ModelState.AddModelError("", "La password corrente non è corretta o la nuova password non è valida.");
                    }
                }
            }
            else
            {
                // L'utente non dispone di una password locale. Rimuovere quindi gli eventuali errori di convalida dovuti a un
                // campo OldPassword mancante
                ModelState state = ModelState["OldPassword"];
                if (state != null)
                {
                    state.Errors.Clear();
                }

                if (ModelState.IsValid)
                {
                    try
                    {
                        WebSecurity.CreateAccount(User.Identity.Name, model.NewPassword);
                        return RedirectToAction("Manage", new { Message = ManageMessageId.SetPasswordSuccess });
                    }
                    catch (Exception)
                    {
                        ModelState.AddModelError("", String.Format("Impossibile creare un account locale. È possibile che esista già un account con il nome \"{0}\".", User.Identity.Name));
                    }
                }
            }

            // Se si arriva a questo punto, significa che si è verificato un errore, rivisualizzare il form
            return View(model);
        }

        //
        // POST: /Account/ExternalLogin

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult ExternalLogin(string provider, string returnUrl)
        {
            return new ExternalLoginResult(provider, Url.Action("ExternalLoginCallback", new { ReturnUrl = returnUrl }));
        }

        //
        // GET: /Account/ExternalLoginCallback

        [AllowAnonymous]
        public ActionResult ExternalLoginCallback(string returnUrl)
        {
            AuthenticationResult result = OAuthWebSecurity.VerifyAuthentication(Url.Action("ExternalLoginCallback", new { ReturnUrl = returnUrl }));
            if (!result.IsSuccessful)
            {
                return RedirectToAction("ExternalLoginFailure");
            }

            if (OAuthWebSecurity.Login(result.Provider, result.ProviderUserId, createPersistentCookie: false))
            {
                return RedirectToLocal(returnUrl);
            }

            if (User.Identity.IsAuthenticated)
            {
                // Se l'utente corrente ha eseguito l'accesso, aggiungere il nuovo account
                OAuthWebSecurity.CreateOrUpdateAccount(result.Provider, result.ProviderUserId, User.Identity.Name);
                return RedirectToLocal(returnUrl);
            }
            else
            {
                // L'utente è nuovo, chiedere di specificare il nome di appartenenza desiderato
                string loginData = OAuthWebSecurity.SerializeProviderUserId(result.Provider, result.ProviderUserId);
                ViewBag.ProviderDisplayName = OAuthWebSecurity.GetOAuthClientData(result.Provider).DisplayName;
                ViewBag.ReturnUrl = returnUrl;
                return View("ExternalLoginConfirmation", new RegisterExternalLoginModel { UserName = result.UserName, ExternalLoginData = loginData });
            }
        }

        //
        // POST: /Account/ExternalLoginConfirmation

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult ExternalLoginConfirmation(RegisterExternalLoginModel model, string returnUrl)
        {
            string provider = null;
            string providerUserId = null;

            if (User.Identity.IsAuthenticated || !OAuthWebSecurity.TryDeserializeProviderUserId(model.ExternalLoginData, out provider, out providerUserId))
            {
                return RedirectToAction("Manage");
            }

            if (ModelState.IsValid)
            {
                // Inserisce un nuovo utente nel database
                using (UsersContext db = new UsersContext())
                {
                    UserProfile user = db.UserProfiles.FirstOrDefault(u => u.UserName.ToLower() == model.UserName.ToLower());
                    // Verifica se l'utente esiste già
                    if (user == null)
                    {
                        // Inserire il nome nella tabella dei profili
                        db.UserProfiles.Add(new UserProfile { UserName = model.UserName });
                        db.SaveChanges();

                        OAuthWebSecurity.CreateOrUpdateAccount(provider, providerUserId, model.UserName);
                        OAuthWebSecurity.Login(provider, providerUserId, createPersistentCookie: false);

                        return RedirectToLocal(returnUrl);
                    }
                    else
                    {
                        ModelState.AddModelError("UserName", "Il nome utente esiste già. Immettere un nome utente differente.");
                    }
                }
            }

            ViewBag.ProviderDisplayName = OAuthWebSecurity.GetOAuthClientData(provider).DisplayName;
            ViewBag.ReturnUrl = returnUrl;
            return View(model);
        }

        //
        // GET: /Account/ExternalLoginFailure

        [AllowAnonymous]
        public ActionResult ExternalLoginFailure()
        {
            return View();
        }

        [AllowAnonymous]
        [ChildActionOnly]
        public ActionResult ExternalLoginsList(string returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            return PartialView("_ExternalLoginsListPartial", OAuthWebSecurity.RegisteredClientData);
        }

        [ChildActionOnly]
        public ActionResult RemoveExternalLogins()
        {
            ICollection<OAuthAccount> accounts = OAuthWebSecurity.GetAccountsFromUserName(User.Identity.Name);
            List<ExternalLogin> externalLogins = new List<ExternalLogin>();
            foreach (OAuthAccount account in accounts)
            {
                AuthenticationClientData clientData = OAuthWebSecurity.GetOAuthClientData(account.Provider);

                externalLogins.Add(new ExternalLogin
                {
                    Provider = account.Provider,
                    ProviderDisplayName = clientData.DisplayName,
                    ProviderUserId = account.ProviderUserId,
                });
            }

            ViewBag.ShowRemoveButton = externalLogins.Count > 1 || OAuthWebSecurity.HasLocalAccount(WebSecurity.GetUserId(User.Identity.Name));
            return PartialView("_RemoveExternalLoginsPartial", externalLogins);
        }
        
        #region Helper
        private ActionResult RedirectToLocal(string returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            else
            {
                return RedirectToAction("Index", "Home");
            }
        }

        public enum ManageMessageId
        {
            ChangePasswordSuccess,
            SetPasswordSuccess,
            RemoveLoginSuccess,
        }

        internal class ExternalLoginResult : ActionResult
        {
            public ExternalLoginResult(string provider, string returnUrl)
            {
                Provider = provider;
                ReturnUrl = returnUrl;
            }

            public string Provider { get; private set; }
            public string ReturnUrl { get; private set; }

            public override void ExecuteResult(ControllerContext context)
            {
                OAuthWebSecurity.RequestAuthentication(Provider, ReturnUrl);
            }
        }

        private static string ErrorCodeToString(MembershipCreateStatus createStatus)
        {
            // Vedere http://go.microsoft.com/fwlink/?LinkID=177550 per
            // un elenco completo di codici di stato.
            switch (createStatus)
            {
                case MembershipCreateStatus.DuplicateUserName:
                    return "Il nome utente esiste già. Immettere un nome utente differente.";

                case MembershipCreateStatus.DuplicateEmail:
                    return "Un nome utente per l'indirizzo di posta elettronica esiste già. Immettere un nome utente differente.";

                case MembershipCreateStatus.InvalidPassword:
                    return "La password fornita non è valida. Immettere un valore valido per la password.";

                case MembershipCreateStatus.InvalidEmail:
                    return "L'indirizzo di posta elettronica fornito non è valido. Controllare il valore e riprovare.";

                case MembershipCreateStatus.InvalidAnswer:
                    return "La risposa fornita per il recupero della password non è valida. Controllare il valore e riprovare.";

                case MembershipCreateStatus.InvalidQuestion:
                    return "La domanda fornita per il recupero della password non è valida. Controllare il valore e riprovare.";

                case MembershipCreateStatus.InvalidUserName:
                    return "Il nome utente fornito non è valido. Controllare il valore e riprovare.";

                case MembershipCreateStatus.ProviderError:
                    return "Il provider di autenticazione ha restituito un errore. Verificare l'immissione e riprovare. Se il problema persiste, contattare l'amministratore di sistema.";

                case MembershipCreateStatus.UserRejected:
                    return "La richiesta di creazione dell'utente è stata annullata. Verificare l'immissione e riprovare. Se il problema persiste, contattare l'amministratore di sistema.";

                default:
                    return "Si è verificato un errore sconosciuto. Verificare l'immissione e riprovare. Se il problema persiste, contattare l'amministratore di sistema.";
            }
        }
        #endregion
    }
    public class MessageUrl
    {
        public bool responseOk { get; set; }
        public string Url { get; set; }

        public string message { get; set; }
        public string color { get; set; }
    }
    public class RolesVM
    {
        public int IdRole { get; set; }

        public string Description { get; set; }

        public bool InRole { get; set; }
        public bool Main { get; set; }

    }
    public class DispatcherAccessTokenResponse
    {
        public string username { get; set; }
        public string token { get; set; }
    }

    public class DispatcherCreateUpdateRequest
    {
        public string firstName { get; set; }
        public string lastName { get; set; }
        public string username { get; set; }
        public string email { get; set; }
        public string rolesCommaListName { get; set; }
        public string landingCommaList { get; set; }
    }

    public class DispatcherUpdateEmailRequest
    {
        public string firstName { get; set; }
        public string lastName { get; set; }
        public string username { get; set; }
        public string fullname { get; set; }
        public string currentEmail { get; set; }
        public string newEmail { get; set; }
        public string rolesCommaListName { get; set; }
        public string landingCommaList { get; set; }
    }

    public class DispatcherActivateDeactivateRequest
    {
        public string email { get; set; }
        public string dispatcherRole { get; set; }
        public string landingCommaList { get; set; }
        public string disabled { get; set; }
    }
    public class DispatcherStandardResponse
    {
        public string Code { get; set; }
        public string Message { get; set; }
    }

}
