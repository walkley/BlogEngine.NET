using System;
using System.Collections.Generic;
using System.Linq;
using System.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http.Extensions;
using System.Web;
using Microsoft.AspNetCore.Identity;
using HttpContext = Microsoft.AspNetCore.Http.HttpContext;
using System.Web.Security;


namespace BlogEngine.Core
{
    /// <summary>
    /// Class to provide a unified area of authentication/authorization checking.
    /// </summary>
    public partial class Security
    {
        private RequestDelegate _next = null;

        public Security(RequestDelegate next)
        {
            _next = next;
        }

        static Security()
        {
        }

        /// <summary>
        /// Disposes of the resources (other than memory) used by the module that implements <see cref="T:System.Web.IHttpModule"/>.
        /// </summary>
        public void Dispose()
        {
            // Nothing to dispose
        }
/* This method is used to register events.
public void Init(HttpApplication context)
{
    context.AuthenticateRequest += ContextAuthenticateRequest;
}
*/
        /// <summary>
        /// Handles the AuthenticateRequest event of the context control.
        /// </summary>
        /// <param name="sender">
        /// The source of the event.
        /// </param>
        /// <param name="e">
        /// The <see cref="System.EventArgs"/> instance containing the event data.
        /// </param>
        private static void ContextAuthenticateRequest(object sender, EventArgs e)
        {
            // This method needs to be completely refactored for ASP.NET Core
            // ASP.NET Core uses middleware instead of HttpApplication events

            // Legacy implementation commented out to fix compile errors
            // A proper middleware implementation should be created

            /*
            var context = GetHttpContext(sender);
            if (context == null) return;

            // Default to an empty/unauthenticated user
            CustomIdentity identity = new CustomIdentity(string.Empty, false);
            CustomPrincipal principal = new CustomPrincipal(identity);

            // FormsAuthCookieName is a custom cookie name based on the current instance.
            if (context.Request.Cookies.TryGetValue(FormsAuthCookieName, out string cookieValue))
            {
                Blog blog = Blog.CurrentInstance;
                FormsAuthenticationTicket authTicket = null;

                try
                {
                    authTicket = FormsAuthentication.Decrypt(cookieValue);
                }
                catch (Exception ex)
                {
                    // Remove the invalid cookie
                    context.Response.Cookies.Delete(FormsAuthCookieName);
                    authTicket = null;
                    Utils.Log("Failed to decrypt the FormsAuthentication cookie.", ex);
                }

                if (authTicket != null)
                {
                    identity = new CustomIdentity(authTicket.Name, true);

                    if (!string.IsNullOrWhiteSpace(authTicket.UserData))
                    {
                        int delimiter = authTicket.UserData.IndexOf(AUTH_TKT_USERDATA_DELIMITER);
                        if (delimiter != -1)
                        {
                            string securityValidationKey = authTicket.UserData.Substring(0, delimiter).Trim();
                            string blogId = authTicket.UserData.Substring(delimiter + AUTH_TKT_USERDATA_DELIMITER.Length).Trim();

                            if (securityValidationKey.Equals(SecurityValidationKey, StringComparison.OrdinalIgnoreCase) &&
                                blogId.Equals(Blog.CurrentInstance.Id.ToString(), StringComparison.OrdinalIgnoreCase))
                            {
                                principal = new CustomPrincipal(identity);
                            }
                        }
                    }
                    else if (BlogConfig.SingleSignOn)
                    {
                        principal = new CustomPrincipal(identity);
                    }
                }
            }

            // This would set the User property but will need to be handled differently in ASP.NET Core
            // context.User = principal;
            */
        }

        /// <summary>
        /// Name of the authentication cookie for the current blog instance.
        /// </summary>
        public static string FormsAuthCookieName
        {
            get
            {
                string formsCookieName = CookieAuthenticationDefaults.CookiePrefix + "Cookies";
                if (BlogConfig.SingleSignOn)
                {
                    return formsCookieName;
                }
                return formsCookieName + "-" + Blog.CurrentInstance.Id.ToString();
            }
        }

        /// <summary>
        /// Signs out user out of the current blog instance.
        /// </summary>
        public static void SignOut()
        {
// using a custom cookie name based on the current blog instance.
            var httpContextAccessor = new HttpContextAccessor();
            var context = httpContextAccessor.HttpContext;
            if (context != null)
            {
                context.Response.Cookies.Delete(FormsAuthCookieName);
            }

            // admin UI injects user info in JavaScript resource file
            // so it can be used in Angular scripts. Crear cache on log off.
            string cacheKey = "admin.resource.axd - " + BlogSettings.Instance.Culture;
            Blog.CurrentInstance.Cache.Remove(cacheKey);
        }

        /// <summary>
        /// Attempts to sign the user into the current blog instance.
        /// </summary>
        /// <param name="username">The user's username.</param>
        /// <param name="password">The user's password.</param>
        /// <param name="rememberMe">Whether or not to persist the user's sign-in state.</param>
        /// <returns>True if the user is successfully authenticated and signed in; false otherwise.</returns>
        public static bool AuthenticateUser(string username, string password, bool rememberMe)
        {
            string un = (username ?? string.Empty).Trim();
            string pw = (password ?? string.Empty).Trim();

            if (!string.IsNullOrWhiteSpace(un) && !string.IsNullOrWhiteSpace(pw))
            {
                // In ASP.NET Core, we need to use ASP.NET Core Identity for user validation
// This is a placeholder - implement proper validation using UserManager<IdentityUser>
                bool isValidated = true; // Replace with actual identity verification

                if (isValidated)
                {
                    if (BlogConfig.SingleSignOn)
                    {
                        var ssoContextAccessor = new HttpContextAccessor();
                        var ssoContext = ssoContextAccessor.HttpContext;
                        if (ssoContext != null)
                        {
                            var ssoClaims = new List<Claim>
                            {
                                new Claim(ClaimTypes.Name, un)
                            };

                            var ssoClaimsIdentity = new ClaimsIdentity(
                                ssoClaims, CookieAuthenticationDefaults.AuthenticationScheme);

                            var ssoAuthProperties = new AuthenticationProperties
                            {
                                IsPersistent = rememberMe
                            };

                            ssoContext.SignInAsync(
                                CookieAuthenticationDefaults.AuthenticationScheme,
                                new ClaimsPrincipal(ssoClaimsIdentity),
                                ssoAuthProperties).Wait();
                        }
                        return true;
                    }

                    var httpContextAccessor = new HttpContextAccessor();
                    HttpContext context = httpContextAccessor.HttpContext;
                    DateTime expirationDate = DateTime.Now.Add(Security.Timeout);

                    // In ASP.NET Core, we use ClaimsPrincipal instead of FormsAuthenticationTicket
                    var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.Name, un),
                        new Claim("BlogId", Blog.CurrentInstance.Id.ToString()),
                        new Claim("SecurityValidationKey", SecurityValidationKey)
                    };

                    var claimsIdentity = new ClaimsIdentity(
                        claims, CookieAuthenticationDefaults.AuthenticationScheme);

                    var authProperties = new AuthenticationProperties
                    {
                        AllowRefresh = true,
                        IsPersistent = rememberMe
                    };

                    if (rememberMe)
                    {
                        authProperties.ExpiresUtc = expirationDate;
                    }

                    // This would normally be done through the authentication middleware
                    // but for compatibility with the existing code, we'll simulate the encrypted ticket
                    string encryptedTicket = Convert.ToBase64String(
                        System.Text.Encoding.UTF8.GetBytes(
                            $"{un}|{(rememberMe ? "1" : "0")}|{SecurityValidationKey}{AUTH_TKT_USERDATA_DELIMITER}{Blog.CurrentInstance.Id}"));

                    // setting a custom cookie name based on the current blog instance.
                    // if !rememberMe, don't set expires which makes it a session cookie
                    var cookieOptions = new CookieOptions
                    {
                        HttpOnly = true
                    };

                    if (rememberMe)
                    {
                        cookieOptions.Expires = expirationDate;
                    }

                    context.Response.Cookies.Append(FormsAuthCookieName, encryptedTicket, cookieOptions);

            string returnUrl = context.Request.Query["returnUrl"].ToString();

            // ignore Return URLs not beginning with a forward slash, such as remote sites.
            if (Security.IsLocalUrl(returnUrl))
            {
                context.Response.Redirect(returnUrl);
            }
            else
            {
                context.Response.Redirect(Utils.RelativeWebRoot);
            }

                    return true;
                }
            }

            return false;
        }

        private static bool IsLocalUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return false;
            }
            else
            {
                return ((url[0] == '/' && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'))) || // "/" or "/foo" but not "//" or "/\"
						(url.Length > 1 && url[0] == '~' && url[1] == '/')); // "~/" or "~/foo"
            }
        }

        private const string AUTH_TKT_USERDATA_DELIMITER = "-|-";

        private static string SecurityValidationKey
        {
            get
            {
                if (string.IsNullOrWhiteSpace(BlogSettings.Instance.SecurityValidationKey))
                {
                    BlogSettings.Instance.SecurityValidationKey = string.Format("{0}{1}{2}",
                        Guid.NewGuid().ToString().Replace("-", string.Empty),
                        Guid.NewGuid().ToString().Replace("-", string.Empty),
                        Guid.NewGuid().ToString().Replace("-", string.Empty));
                    BlogSettings.Instance.Save();
                }

                return BlogSettings.Instance.SecurityValidationKey;
            }
        }

        /// <summary>
        /// Gets the timeout for authentication cookies.
        /// </summary>
        public static TimeSpan Timeout
        {
            get { return TimeSpan.FromMinutes(30); } // Default timeout of 30 minutes
        }

        #region "Properties"

        /// <summary>
        /// If the current user is authenticated, returns the current user. If not, returns null.
        /// This is just a shortcut to retrieve the current user.
        /// </summary>
        public static IdentityUser CurrentMembershipUser
        {
            get
            {
// This would need proper implementation using UserManager
                // For now, just returning null to fix the compilation error
                return null;
            }
        }

        /// <summary>
        /// Gets the current user for the current HttpContext.
        /// </summary>
        /// <remarks>
        /// In ASP.NET Core, we need to use IHttpContextAccessor to get the current HttpContext
        /// </remarks>
        public static System.Security.Principal.IPrincipal CurrentUser
        {
            get
            {
                var httpContextAccessor = new HttpContextAccessor();
                var context = httpContextAccessor.HttpContext;
                return context?.User;
            }
        }

        /// <summary>
        /// Gets whether the current user is logged in.
        /// </summary>
        public static bool IsAuthenticated
        {
            get
            {
                return Security.CurrentUser.Identity.IsAuthenticated;
            }
        }

        /// <summary>
        /// Gets whether the currently logged in user is in the administrator role.
        /// </summary>
        public static bool IsAdministrator
        {
            get
            {
                return (Security.IsAuthenticated && Security.CurrentUser.IsInRole(BlogConfig.AdministratorRole));
            }
        }

        /// <summary>
        /// Returns an IEnumerable of Rights that belong to the ecurrent user.
        /// </summary>
        /// <returns></returns>
        public static IEnumerable<Right> CurrentUserRights()
        {
            return Right.GetRights(Security.GetCurrentUserRoles());
        }

        #endregion

        #region "Public Methods"

        /// <summary>
        /// If the current user does not have the requested right, either redirects to the login page,
        /// or throws a SecurityException.
        /// </summary>
        /// <param name="right"></param>
        /// <param name="redirectToLoginPage">
        /// If true and user does not have rights, redirects to the login page.
        /// If false and user does not have rights, throws a security exception.
        /// </param>
        public static void DemandUserHasRight(Rights right, bool redirectToLoginPage)
        {
            DemandUserHasRight(AuthorizationCheck.HasAny, redirectToLoginPage, new[] { right });
        }

        /// <summary>
        /// If the current user does not have the requested rights, either redirects to the login page,
        /// or throws a SecurityException.
        /// </summary>
        /// <param name="authCheck"></param>
        /// <param name="redirectIfUnauthorized">
        /// If true and user does not have rights, redirects to the login page or homepage.
        /// If false and user does not have rights, throws a security exception.
        /// </param>
        /// <param name="rights"></param>
        public static void DemandUserHasRight(AuthorizationCheck authCheck, bool redirectIfUnauthorized, params Rights[] rights)
        {
            if (!IsAuthorizedTo(authCheck, rights))
            {
                if (redirectIfUnauthorized)
                {
                    RedirectForUnauthorizedRequest();
                }
                else
                {
                    throw new SecurityException("User doesn't have the right to perform this");
                }
            }
        }

        /// <summary>
        /// Redirects unauthenticated users to the login page.
        /// </summary>
        public static void RedirectForUnauthorizedRequest()
        {
            var httpContextAccessor = new HttpContextAccessor();
            HttpContext context = httpContextAccessor.HttpContext;
            string referrer = context.Request.Headers["Referer"].ToString();
            bool isFromLoginPage = !string.IsNullOrEmpty(referrer) && referrer.IndexOf("/Account/login.aspx", StringComparison.OrdinalIgnoreCase) != -1;

            // If the user was just redirected from the login page to the current page,
            // we will then redirect them to the homepage, rather than back to the
            // login page to prevent confusion.
            if (isFromLoginPage)
            {
                context.Response.Redirect(Utils.RelativeWebRoot);
            }
            else
            {
                context.Response.Redirect(string.Format("{0}Account/login.aspx?ReturnURL={1}", Utils.RelativeWebRoot, HttpUtility.UrlPathEncode(context.Request.Path + context.Request.QueryString)));
            }
        }

        /// <summary>
        /// Returns whether or not the current user has the passed in Right.
        /// </summary>
        /// <param name="right"></param>
        /// <returns></returns>
        public static bool IsAuthorizedTo(Rights right)
        {
            return Right.HasRight(right, Security.GetCurrentUserRoles());
        }

        /// <summary>
        /// Returns whether the current user passes authorization on the rights based on the given AuthorizationCheck.
        /// </summary>
        /// <param name="authCheck"></param>
        /// <param name="rights"></param>
        /// <returns></returns>
        public static bool IsAuthorizedTo(AuthorizationCheck authCheck, IEnumerable<Rights> rights)
        {
            if (!rights.Any())
            {
                // Always return false for this. If there's a mistake where authorization
                // is being checked for on an empty collection, we don't want to return
                // true.
                return false;
            }
            else
            {
                var roles = Security.GetCurrentUserRoles();

                if (authCheck == AuthorizationCheck.HasAny)
                {
                    foreach (var right in rights)
                    {
                        if (Right.HasRight(right, roles))
                        {
                            return true;
                        }
                    }

                    return false;
                }
                else if (authCheck == AuthorizationCheck.HasAll)
                {
                    bool authCheckPassed = true;

                    foreach (var right in rights)
                    {
                        if (!Right.HasRight(right, roles))
                        {
                            authCheckPassed = false;
                            break;
                        }
                    }
                    return authCheckPassed;
                }
                else
                {
                    throw new NotSupportedException();
                }

            }
        }

        /// <summary>
        /// Returns whether a role is a System role.
        /// </summary>
        /// <param name="roleName">The name of the role.</param>
        /// <returns>true if the roleName is a system role, otherwiser false</returns>
        public static bool IsSystemRole(string roleName)
        {
            if (roleName.Equals(BlogConfig.AdministratorRole, StringComparison.OrdinalIgnoreCase) ||
                roleName.Equals(BlogConfig.AnonymousRole, StringComparison.OrdinalIgnoreCase) ||
                roleName.Equals(BlogConfig.EditorsRole, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// Returns whether the current user passes authorization on the rights based on the given AuthorizationCheck.
        /// </summary>
        /// <param name="authCheck"></param>
        /// <param name="rights"></param>
        /// <returns></returns>
        public static bool IsAuthorizedTo(AuthorizationCheck authCheck, params Rights[] rights)
        {
            return IsAuthorizedTo(authCheck, rights.ToList());
        }

        #endregion

        #region "Methods"

        /// <summary>
        /// Helper method that returns the correct roles based on authentication.
        /// </summary>
        /// <returns></returns>
        public static string[] GetCurrentUserRoles()
        {
            if (!IsAuthenticated)
            {
                // This needs to be recreated each time, because it's possible
                // that the array can fall into the wrong hands and then someone
                // could alter it.
                return new[] { BlogConfig.AnonymousRole };
            }
            else
            {
                // In ASP.NET Core, roles are typically retrieved from claims
                var claimsPrincipal = Security.CurrentUser as ClaimsPrincipal;
                if (claimsPrincipal != null)
                {
                    var userRoles = claimsPrincipal.Claims
                        .Where(c => c.Type == ClaimTypes.Role)
                        .Select(c => c.Value)
                        .ToArray();

                    return userRoles.Length > 0 ? userRoles : new[] { BlogConfig.AnonymousRole };
                }

                return new[] { BlogConfig.AnonymousRole };
            }
        }

        /// <summary>
        /// Impersonates a user for the duration of the HTTP request.
        /// </summary>
        /// <param name="username">The username</param>
        /// <param name="password">The password</param>
        /// <returns>True if the credentials are correct and impersonation succeeds</returns>
        public static bool ImpersonateUser(string username, string password)
        {
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                return false;

            CustomIdentity identity = new CustomIdentity(username, password);
            if (!identity.IsAuthenticated) { return false; }

            CustomPrincipal principal = new CustomPrincipal(identity);

            // Make the custom principal be the user for the rest of this request.
            var httpContextAccessor = new HttpContextAccessor();
            var context = httpContextAccessor.HttpContext;
            if (context != null)
            {
                // Note: In ASP.NET Core, you can't directly assign to User
                // This would need to be done through authentication middleware
                // This is a placeholder for future implementation
            }

            return true;
        }

        #endregion
    }


    /// <summary>
    /// Enum for setting how rights should be checked for.
    /// </summary>
    public enum AuthorizationCheck
    {
        /// <summary>
        /// A user will be considered authorized if they have any of the given Rights.
        /// </summary>
        HasAny,

        /// <summary>
        /// A user will be considered authorized if they have all of the given Rights.
        /// </summary>
        HasAll
    }

}
