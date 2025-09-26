using System.IO;
using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;
using System.Text;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Hosting;

namespace BlogEngine.Core.Web.Controls
{
using System;
using Microsoft.AspNetCore.Http;

    /// <summary>
    /// All pages in the custom themes as well as pre-defined pages in the root
    ///     must inherit from this class.
    /// </summary>
    /// <remarks>
    /// The class is responsible for assigning the theme to all
    ///     derived pages as well as adding RSS, RSD, tracking script
    ///     and a whole lot more.
    /// </remarks>
    public abstract class BlogBasePage : PageModel
    {
        private RequestDelegate _next = null;
        protected HttpContext HttpContext => _httpContextAccessor.HttpContext;
        protected HttpRequest Request => HttpContext?.Request;
        protected HttpResponse Response => HttpContext?.Response;
        protected PageModel Page => this;
        protected IHtmlContentBuilder Header { get; } = new HtmlContentBuilder();
        protected string MasterPageFile { get; set; }
        protected Encoding ContentEncoding => Encoding.UTF8;
        protected IHttpContextAccessor _httpContextAccessor;
        protected IWebHostEnvironment _webHostEnvironment;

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
            this.Response.Headers.Add("Content-Style-Type", "text/css");
            this.Response.Headers.Add("Content-Script-Type", "text/javascript");
        }

        /// <summary>
        /// Adds the content-type meta tag to the header.
        /// </summary>
        protected virtual void AddMetaContentType()
        {
            // ASP.NET Core handles content type automatically in Response headers
            // This method is kept for compatibility but doesn't need to add meta tag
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

            const string tag = "\n\t<meta name=\"{0}\" content=\"{1}\" />";
            Header.AppendHtml(string.Format(tag, name, value));
        }

        /// <summary>
        /// Handles errors in ASP.NET Core
        /// </summary>
        /// <param name="exception">The exception that occurred</param>
        protected virtual void OnError(Exception exception)
        {
            if (exception != null && exception.Message.Contains("callback"))
            {
                // This is a robot spam attack so we send it a 404 status to make it go away.
                HttpContext.Response.StatusCode = 404;
                Comment.OnSpamAttack();
            }

            if (exception != null && exception.Message.Contains("site.master"))
            {
                this.MasterPageFile = $"{Utils.ApplicationRelativeWebRoot}Custom/Themes/RazorHost/site.master";
            }
        }

        /// <summary>
        /// Loads the page in ASP.NET Core
        /// </summary>
        protected virtual void OnLoad()
        {
            string relativeWebRoot = Utils.RelativeWebRoot;
            Uri absoluteWebRoot = Utils.AbsoluteWebRoot;
            string instanceName = BlogSettings.Instance.Name;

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
            header.Render(HttpContext);

            AddMetaContentType();

            Scripting.Helpers.AddCustomCodeToHead(this);
            Scripting.Helpers.AddTrackingScript(this);
        }

        /// <summary>
        /// Initializes the page
        /// </summary>
        protected virtual void OnPreInit()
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
                Response.Redirect($"{Utils.RelativeWebRoot}Account/login");

            MasterPageFile = GetSiteMaster();

            string deletePostId = Request.Query["deletepost"];
            if (string.IsNullOrEmpty(deletePostId))
                return;

            var post = Post.GetPost(new Guid(deletePostId));
            if (post == null || !post.CanUserDelete)
                return;

            post.Delete();
            post.Save();
            Response.Redirect(Utils.RelativeWebRoot);
        }

        /// <summary>
        /// Completes rendering of the page
        /// </summary>
        protected virtual void OnPreRenderComplete()
        {
            if (BlogSettings.Instance.UseBlogNameInPageTitles)
            {
                ViewData["Title"] = $"{BlogSettings.Instance.Name} | {ViewData["Title"]}";
            }
        }

        /// <summary>
        /// Renders the page content
        /// </summary>
        /// <param name="writer">The writer to write to</param>
        protected virtual void Render(TextWriter writer)
        {
            // ASP.NET Core handles rendering differently
        }

        #endregion

        /// <summary>
        /// Allows custom master page for a single post or page
        /// </summary>
        /// <returns>Path to the master page</returns>
        string GetSiteMaster()
        {
            if(FilePathContains("post.aspx"))
            {
                string path = $"{Utils.ApplicationRelativeWebRoot}Custom/Themes/{BlogSettings.Instance.Theme}/post.master";
                if (System.IO.File.Exists(Path.Combine(_webHostEnvironment.WebRootPath, path.TrimStart('/'))))
                    return path;
            }

            // if page.master exists, use it for all common pages
            // and site.master only for post list
            if (PageMasterExists)
            {
                string path = $"{Utils.ApplicationRelativeWebRoot}Custom/Themes/{BlogSettings.Instance.Theme}/page.master";
                if (System.IO.File.Exists(Path.Combine(_webHostEnvironment.WebRootPath, path.TrimStart('/'))))
                    return path;
            }

            var siteMaster = $"{Utils.ApplicationRelativeWebRoot}Custom/Themes/{BlogSettings.Instance.GetThemeWithAdjustments(null)}/site.master";

            return System.IO.File.Exists(Path.Combine(_webHostEnvironment.WebRootPath, siteMaster.TrimStart('/')))
                ? siteMaster
                : $"{Utils.ApplicationRelativeWebRoot}Custom/Themes/Standard/site.master";
        }

        private bool PageMasterExists => FilePathContains("page.aspx") ||
                                FilePathContains("archive.aspx") ||
                                FilePathContains("contact.aspx") ||
                                FilePathContains("error.aspx") ||
                                FilePathContains("error404.aspx") ||
                                FilePathContains("search.aspx");

        private bool FilePathContains(string path)
        {
            return Request.Path.Value.Contains(path, StringComparison.InvariantCultureIgnoreCase);
        }
        public BlogBasePage(RequestDelegate next, IHttpContextAccessor httpContextAccessor, IWebHostEnvironment webHostEnvironment)
        {
            _next = next;
            _httpContextAccessor = httpContextAccessor;
            _webHostEnvironment = webHostEnvironment;
        }
    }
}
