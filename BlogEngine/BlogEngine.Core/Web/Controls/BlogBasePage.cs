using System.IO;
using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;
using System.Text;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using System.Collections.Generic;

namespace BlogEngine.Core.Web.Controls
{
using System;
using System.Web;
using Microsoft.AspNetCore.Mvc;

    /// <summary>
    /// All pages in the custom themes as well as pre-defined pages in the root
    ///     must inherit from this class.
    /// </summary>
    /// <remarks>
    /// The class is responsible for assigning the theme to all
    ///     derived pages as well as adding RSS, RSD, tracking script
    ///     and a whole lot more.
    /// </remarks>
    public abstract class BlogBasePage : Controller {
        RequestDelegate _next = null;

        #region Public Methods

        /// <summary>
        /// Adds the generic link to the header.
        /// </summary>
        /// <param name="relation">
        /// The relation string.
        /// </param>
        /// <param name="title">
        /// The title string.
        /// </param>
        /// <param name="href">
        /// The href string.
        /// </param>
        public virtual void AddGenericLink(string relation, string title, string href)
        {
            AddGenericLink(null, relation, title, href);
        }

        /// <summary>
        /// Adds the generic link to the header.
        /// </summary>
        /// <param name="type">
        /// The type string.
        /// </param>
        /// <param name="relation">
        /// The relation string.
        /// </param>
        /// <param name="title">
        /// The title string.
        /// </param>
        /// <param name="href">
        /// The href string.
        /// </param>
        public virtual void AddGenericLink(string type, string relation, string title, string href)
        {
            Scripting.Helpers.AddGenericLink(this, type, relation, title, href);
        }

        #endregion

        #region Methods

        /// <summary>
        /// Adds the default stylesheet language
        /// </summary>
        protected virtual void AddDefaultLanguages()
        {
            /* Added by CTA: In this context, this is a Controller object */
this.Response.Headers.Add("Content-Style-Type", "text/css");
            /* Added by CTA: In this context, this is a Controller object */
this.Response.Headers.Add("Content-Script-Type", "text/javascript");
        }

        /// <summary>
        /// Adds the content-type meta tag to the header.
        /// </summary>
        protected virtual void AddMetaContentType()
        {
            // In ASP.NET Core, we use ViewData to store meta information
            // The actual rendering of meta tags would be handled in the _Layout.cshtml
            ViewData["ContentType"] = Response.ContentType;
            ViewData["ContentEncoding"] = Response.ContentEncoding?.HeaderName ?? "utf-8";
        }

        /// <summary>
        /// Add a meta tag to the page's header.
        /// </summary>
        /// <param name="name">
        /// The tag name.
        /// </param>
        /// <param name="value">
        /// The tag value.
        /// </param>
        protected virtual void AddMetaTag(string name, string value)
        {
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(value))
                return;

            // Store meta tags in ViewData to be rendered in the layout
            if (ViewData["MetaTags"] == null)
            {
                ViewData["MetaTags"] = new List<(string, string)>();
            }

            var metaTags = (List<(string, string)>)ViewData["MetaTags"];
            metaTags.Add((name, value));
        }

        /// <summary>
        /// Handles errors that occur during processing.
        /// </summary>
        /// <param name="e">
        /// An <see cref="T:System.EventArgs"></see> that contains the event data.
        /// </param>
        protected void OnError(EventArgs e)
        {
            var exception = HttpContext.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;

            if (exception != null && exception.Message.Contains("callback"))
            {
                // This is a robot spam attack so we send it a 404 status to make it go away.
                Response.StatusCode = 404;
                Comment.OnSpamAttack();
            }

            if (exception != null && exception.Message.Contains("site.master"))
            {
                // In ASP.NET Core MVC, we use layouts instead of master pages
                ViewData["AlternateLayout"] = $"{Utils.ApplicationRelativeWebRoot}Custom/Themes/RazorHost/_Layout.cshtml";
            }
        }

        /// <summary>
        /// Adds links and javascript to the HTML header tag.
        /// This replaces the Web Forms OnLoad event in ASP.NET Core.
        /// </summary>
        /// <param name="e">The <see cref="T:System.EventArgs"/> object that contains the event data.</param>
        protected virtual void InitializePage(EventArgs e)
        {

            string relativeWebRoot = Utils.RelativeWebRoot;
            Uri absoluteWebRoot = Utils.AbsoluteWebRoot;
            string instanceName = BlogSettings.Instance.Name;

            if (!HttpContext.Request.Headers.ContainsKey("X-Requested-With") ||
                !HttpContext.Request.Headers["X-Requested-With"].Equals("XMLHttpRequest"))
            {
                var header = new Scripting.PageHeader();

                AddDefaultLanguages();

                header.AddLink("", "contents", "Archive", $"{relativeWebRoot}archive{BlogConfig.FileExtension}");
                header.AddLink("", "start", instanceName, relativeWebRoot);
                header.AddLink("application/rsd+xml", "edituri", "RSD", $"{absoluteWebRoot}rsd.axd");
                header.AddLink("application/rdf+xml", "meta", "SIOC", $"{absoluteWebRoot}sioc.axd");
                header.AddLink("application/apml+xml", "meta", "APML", $"{absoluteWebRoot}apml.axd");
                header.AddLink("application/rdf+xml", "meta", "FOAF", $"{absoluteWebRoot}foaf.axd");

                if (string.IsNullOrEmpty(BlogSettings.Instance.AlternateFeedUrl))
                {
                    header.AddLink("application/rss+xml", "alternate", $"{instanceName} (RSS)", $"{Utils.FeedUrl}");
                    header.AddLink("application/atom+xml", "alternate", $"{instanceName} (ATOM)", $"{Utils.FeedUrl}?format=atom");
                }
                else
                {
                    header.AddLink("application/rss+xml", "alternate", instanceName, Utils.FeedUrl);
                }
                if (BlogSettings.Instance.EnableOpenSearch)
                {
                    header.AddLink("application/opensearchdescription+xml", "search", instanceName, $"{absoluteWebRoot}opensearch.axd");
                }
                header.Render(this);

                AddMetaContentType();

                Scripting.Helpers.AddCustomCodeToHead(this);
                Scripting.Helpers.AddTrackingScript(this);
            }
        }

        /// <summary>
        /// Initializes the page. This replaces the PreInit event in ASP.NET Core.
        /// Assigns the selected theme to the pages.
        /// </summary>
        /// <param name="e">An <see cref="T:System.EventArgs"/> that contains the event data.</param>
        protected virtual void InitializeTheme(EventArgs e)
        {
            bool allowViewing = false;

            // - To prevent authenticated users from accessing the site, you would assign
            //   that user to a role that does not have the right to ViewPublicPosts.
            // - To prevent unauthenticated users from accessing the site, remove
            //   the ViewPublicPosts from the Anonymous role.
            // - If the user is authenticated, but hasn't been assigned to any roles, allow
            //   them to access the site.
            // - Even though we allow authenticated users without any roles to access the
            //   site, the user will still usually not be able to view any published posts.
            //   It is ideal that all users are assigned to a role, even if that role has
            //   minimal rights such as ViewPublicPosts.

            if (Security.IsAuthorizedTo(Rights.ViewPublicPosts))
                allowViewing = true;
            else if (Security.IsAuthenticated && Security.GetCurrentUserRoles().Length == 0)
                allowViewing = true;

            if (!allowViewing)
                Response.Redirect($"{Utils.RelativeWebRoot}Account/login.aspx");

            // Set the layout in ViewData for ASP.NET Core MVC
            ViewData["Layout"] = GetSiteMaster();

            // There's no direct equivalent of OnPreInit in ASP.NET Core

            if (HttpContext.Request.Method == "POST" || !Request.Query.ContainsKey("deletepost") || string.IsNullOrEmpty(Request.Query["deletepost"]))
                return;

            var post = Post.GetPost(new Guid(Request.Query["deletepost"]));
            if (post == null || !post.CanUserDelete)
                return;

            post.Delete();
            post.Save();
            Response.Redirect(Utils.RelativeWebRoot);
        }

        /// <summary>
        /// Finalizes page rendering. This replaces the PreRenderComplete event in ASP.NET Core.
        /// </summary>
        /// <param name="e">
        /// An <see cref="T:System.EventArgs"></see> that contains the event data.
        /// </param>
        protected virtual void FinalizePageRendering(EventArgs e)
        {
            if (BlogSettings.Instance.UseBlogNameInPageTitles)
            {
                ViewData["Title"] = $"{BlogSettings.Instance.Name} | {ViewData["Title"]}";
            }
        }

        /// <summary>
        /// Initializes the TextWriter object and calls on the child
        ///     controls to render.
        /// </summary>
        /// <param name="writer">
        /// The TextWriter that receives the page content.
        /// </param>
        protected virtual void Render(TextWriter writer)
        {
            // This method will need to be reimplemented for ASP.NET Core
        }

        #endregion

        /// <summary>
        /// Allows custom layout for a single post or page
        /// </summary>
        /// <returns>Path to the layout</returns>
        string GetSiteMaster()
        {
            if(FilePathContains("post.aspx"))
            {
                string path = $"{Utils.ApplicationRelativeWebRoot}Custom/Themes/{BlogSettings.Instance.Theme}/_PostLayout.cshtml";
                if (System.IO.File.Exists(Path.Combine(HttpContext.Request.PathBase.Value, path)))
                    return path;
            }

            // if page.master exists, use it for all common pages
            // and site.master only for post list
            if (PageMasterExists)
            {
                string path = $"{Utils.ApplicationRelativeWebRoot}Custom/Themes/{BlogSettings.Instance.Theme}/_PageLayout.cshtml";
                if (System.IO.File.Exists(Path.Combine(HttpContext.Request.PathBase.Value, path)))
                    return path;
            }

            var layoutPath = $"{Utils.ApplicationRelativeWebRoot}Custom/Themes/{BlogSettings.Instance.GetThemeWithAdjustments(null)}/_Layout.cshtml";

            return System.IO.File.Exists(Path.Combine(HttpContext.Request.PathBase.Value, layoutPath))
                ? layoutPath
                : $"{Utils.ApplicationRelativeWebRoot}Custom/Themes/Standard/_Layout.cshtml";
        }

        private bool PageMasterExists => FilePathContains("page.aspx") ||
                                FilePathContains("archive.aspx") ||
                                FilePathContains("contact.aspx") ||
                                FilePathContains("error.aspx") ||
                                FilePathContains("error404.aspx") ||
                                FilePathContains("search.aspx");

        private bool FilePathContains(string path)
        {
            return Request.FilePath.Contains(path, StringComparison.InvariantCultureIgnoreCase);
        }
        public BlogBasePage(RequestDelegate next) { _next = next; }
    }
}
