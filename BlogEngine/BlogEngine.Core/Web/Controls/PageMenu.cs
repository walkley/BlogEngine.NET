using System;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.IO;
using System.Linq;
using System.Web;

namespace BlogEngine.Core.Web.Controls
{
    /// <summary>
    /// The PageMenu class.
    /// </summary>
    public class PageMenu
    {
        #region Properties

        private bool _ulIdSet = false;
        string _curPage = HttpUtility.UrlEncode(GetPageName(HttpContext.Current.Request.RawUrl.ToLower()));

        /// <summary>
        /// Home label.
        /// </summary>
        public string Home { get; set; }

        /// <summary>
        /// Contact label.
        /// </summary>
        public string Contact { get; set; }

        /// <summary>
        /// Archive label.
        /// </summary>
        public string Archive { get; set; }

        /// <summary>
        /// Logon label.
        /// </summary>
        public string Logon { get; set; }

        /// <summary>
        /// Logoff label.
        /// </summary>
        public string Logoff { get; set; }

        /// <summary>
        /// The HTML for the control to display on the page.
        /// </summary>
        public string Html
        {
            get
            {
                TagBuilder ul = BindPages();
using (var sw = new StringWriter())
                {
                    ul.WriteTo(sw, System.Text.Encodings.Web.HtmlEncoder.Default);
                    return sw.ToString();
                }
            }
        }

        #endregion

        private TagBuilder BindPages()
        {
            // recursivly get all children of the root page
            TagBuilder ul = GetChildren(Guid.Empty);

            // items that will be appended to the end of menu list
            AddMenuItem(ul, Contact, Utils.RelativeWebRoot + "contact.aspx");

            if (Security.IsAuthenticated)
            {
                AddMenuItem(ul, Logoff, Utils.RelativeWebRoot + "Account/login.aspx?logoff");
            }
            else
            {
                AddMenuItem(ul, Logon, Utils.RelativeWebRoot + "Account/login.aspx");
            }

            return ul;
        }

        bool HasChildren(Guid pageId)
        {
            bool returnValue = false;

            foreach (BlogEngine.Core.Page page in BlogEngine.Core.Page.Pages.OrderBy(page => page.SortOrder))
            {
                if (page.ShowInList && page.IsPublished)
                {
                    if (page.Parent == pageId)
                    {
                        returnValue = true;
                        break;
                    }
                }
            }

            return returnValue;
        }

        TagBuilder GetChildren(Guid parentId)
        {
            TagBuilder ul = new TagBuilder("ul");

            if (!_ulIdSet)
            {
                ul.Attributes.Add("id", "menu-topmenu");
                ul.Attributes.Add("class", "menu");
                _ulIdSet = true;

                AddMenuItem(ul, Home, Utils.RelativeWebRoot + "default.aspx");
                AddMenuItem(ul, Archive, Utils.RelativeWebRoot + "archive.aspx");
            }

            foreach (BlogEngine.Core.Page page in BlogEngine.Core.Page.Pages)
            {
                if (page.ShowInList && page.IsPublished)
                {
                    if (page.Parent == parentId)
                    {
                        TagBuilder li = new TagBuilder("li");
                        string pageName = HttpUtility.UrlEncode(GetPageName(page.RelativeLink.ToString().ToLower()));

                        TagBuilder anc = new TagBuilder("a");
                        anc.Attributes.Add("href", page.RelativeLink.ToString());
                        anc.InnerHtml.SetContent(page.Title);
                        anc.Attributes.Add("title", page.Description);

                        if (pageName == _curPage)
                        {
                            anc.Attributes.Add("class", "current");
                        }

                        li.InnerHtml.AppendHtml(anc);

                        if (HasChildren(page.Id))
                        {
                            TagBuilder subUl = GetChildren(page.Id);
                            li.InnerHtml.AppendHtml(subUl);
                        }
                        ul.InnerHtml.AppendHtml(li);
                    }
                }
            }

            return ul;
        }

        private void AddMenuItem(TagBuilder ul, string pageName, string pageUrl)
        {
            TagBuilder li = new TagBuilder("li");
            TagBuilder anc = new TagBuilder("a");

            anc.Attributes.Add("href", pageUrl);
            anc.InnerHtml.SetContent(pageName);
            anc.Attributes.Add("title", pageName);

            if (GetPageName(pageUrl).ToLower() == _curPage.ToLower())
            {
                anc.Attributes.Add("class", "current");
            }

            li.InnerHtml.AppendHtml(anc);
            ul.InnerHtml.AppendHtml(li);
        }

        static string GetPageName(string requestPath)
        {
            if (requestPath.IndexOf('?') != -1)
                requestPath = requestPath.Substring(0, requestPath.IndexOf('?'));
            return requestPath.Remove(0, requestPath.LastIndexOf("/") + 1).ToLower();
        }
    }
}
