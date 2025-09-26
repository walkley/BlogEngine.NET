using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;

namespace BlogEngine.Core.Web.Scripting
{
    /// <summary>
    /// Class to process links dynamically injected into page header
    /// </summary>
    public class PageHeader
    {
        // Store HTML as strings instead of UI controls
        List<string> HeaderLinks = new List<string>();

        /// <summary>
        /// Add link to collection
        /// </summary>
        /// <param name="type">Type</param>
        /// <param name="rel">Relation</param>
        /// <param name="title">Title</param>
        /// <param name="href">Href</param>
        public void AddLink(string type, string rel, string title, string href)
        {
            var ptrn = "\n\t<link rel=\"{0}\" title=\"{1}\" href=\"{2}\" />";
            string linkText;

            if (!string.IsNullOrEmpty(type))
            {
                ptrn = "\n\t<link type=\"{0}\" rel=\"{1}\" title=\"{2}\" href=\"{3}\" />";
                linkText = string.Format(ptrn, type, rel, title, href);
            }
            else
            {
                linkText = string.Format(ptrn, rel, title, href);
            }

            if (!HeaderLinks.Contains(linkText))
            {
                HeaderLinks.Add(linkText);
            }
        }

        /// <summary>
        /// Render links by adding them to the page header
        /// </summary>
        /// <param name="httpContext">Current HTTP context</param>
        public void Render(HttpContext httpContext)
        {
            // For ASP.NET Core, we'll need a different approach to inject headers
            // This is a stub implementation that would need to be completed with
            // proper ASP.NET Core techniques for header injection

            var items = new List<string>();
            items.AddRange(HeaderLinks);

            var styles = GetStyles();
            items.AddRange(styles);

            var scripts = GetScripts();
            items.AddRange(scripts);

            // Store these in a ViewData or similar mechanism that can be accessed by layout
            if (httpContext.Items["HeaderItems"] == null)
                httpContext.Items["HeaderItems"] = items;
            else
            {
                var existingItems = (List<string>)httpContext.Items["HeaderItems"];
                existingItems.AddRange(items);
            }
        }

        #region Private Methods

        List<string> GetStyles()
        {
            var headerStyles = new List<string>();
            var tmpl = "\n\t<link href=\"{0}\" rel=\"stylesheet\" type=\"text/css\" />";

            foreach (var f in GetFiles($"{Utils.ApplicationRelativeWebRoot}Content/Auto"))
            {
                var href = $"{Utils.ApplicationRelativeWebRoot}Content/Auto/{f}";
                headerStyles.Add(string.Format(tmpl, href));
            }
            return headerStyles;
        }

        List<string> GetScripts()
        {
            var headerScripts = new List<string>();
            var tmpl = "\n\t<script type=\"text/javascript\" src=\"{0}\"></script>";
            var lang = BlogSettings.Instance.Language;

            // if specific culture set in blog settings, use it instead
            if (BlogSettings.Instance.Culture.ToLower() != "auto")
                lang = BlogSettings.Instance.Culture;

            var rsrc = HttpHandlers.ResourceHandler.GetScriptPath(new CultureInfo(lang));
            headerScripts.Add(string.Format(tmpl, rsrc));

            foreach (var f in GetFiles($"{Utils.ApplicationRelativeWebRoot}Scripts/Auto"))
            {
                var href = $"{Utils.ApplicationRelativeWebRoot}Scripts/Auto/{f}";
                headerScripts.Add(string.Format(tmpl, href));
            }
            return headerScripts;
        }

        static List<string> GetFiles(string url)
        {
            List<string> files = new List<string>();
            // In ASP.NET Core, we use a different approach to map paths
            string path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", url.TrimStart('/'));

            var folder = new DirectoryInfo(path);
            if (folder.Exists)
            {
                foreach (var file in folder.GetFiles())
                {
                    files.Add(file.Name);
                }
            }
            return files;
        }

        #endregion
    }
}
