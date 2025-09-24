namespace BlogEngine.Core.Web.Controls
{
using System;
using System.Linq;
using System.Collections.Generic;

    /// <summary>
    /// A custom site map node implementation for BlogEngine.
    /// </summary>
    public class CustomSiteMapNode
    {
        public string Key { get; set; }
        public string Url { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }

        public CustomSiteMapNode(string key, string url, string title, string description = null)
        {
            Key = key;
            Url = url;
            Title = title;
            Description = description;
        }
    }

    /// <summary>
    /// A custom site map node collection implementation for BlogEngine.
    /// </summary>
    public class CustomSiteMapNodeCollection : List<CustomSiteMapNode>
    {
    }

    /// <summary>
    /// A site map provider for the Pages in BlogEngine.
    /// </summary>
    public class PageSiteMap
    {
        #region Public Methods

        /// <summary>
        /// Retrieves a SiteMapNode object that represents the page at the specified URL.
        /// </summary>
        /// <param name="rawUrl">
        /// A URL that identifies the page for which to retrieve a SiteMapNode.
        /// </param>
        /// <returns>
        /// A SiteMapNode that represents the page identified by rawURL; otherwise, null, if no corresponding SiteMapNode is found or if security trimming is enabled and the SiteMapNode cannot be returned for the current user.
        /// </returns>
        public CustomSiteMapNode FindSiteMapNode(string rawUrl)
        {
            var i = rawUrl.IndexOf('?');
            var url = rawUrl;
            if (i > 0)
            {
                url = rawUrl.Substring(0, i);
            }

            var start = url.LastIndexOf('/') + 1;
            var stop = url.LastIndexOf('.');
            url = url.Substring(start, stop - start);

            return Page.Pages
                .Where(page => page.IsVisible && url.Equals(Utils.RemoveIllegalCharacters(page.Title), StringComparison.OrdinalIgnoreCase))
                .Select(page => new CustomSiteMapNode(page.Id.ToString(), page.RelativeLink, page.Title, page.Description)).FirstOrDefault();
        }

        /// <summary>
        /// Retrieves the child nodes of a specific SiteMapNode.
        /// </summary>
        /// <param name="node">
        /// The SiteMapNode for which to retrieve all child nodes.
        /// </param>
        /// <returns>
        /// A collection that contains the immediate child nodes of the specified SiteMapNode; otherwise, null or an empty collection, if no child nodes exist.
        /// </returns>
        public CustomSiteMapNodeCollection GetChildNodes(CustomSiteMapNode node)
        {
            var col = new CustomSiteMapNodeCollection();
            var id = new Guid(node.Key);
            foreach (var page in Page.Pages.Where(page => page.IsVisible && page.Parent == id && page.ShowInList))
            {
                col.Add(new CustomSiteMapNode(page.Id.ToString(), page.RelativeLink, page.Title, page.Description));
            }

            return col;
        }

        /// <summary>
        /// Retrieves the parent node of a specific SiteMapNode object.
        /// </summary>
        /// <param name="node">
        /// The SiteMapNode for which to retrieve the parent node.
        /// </param>
        /// <returns>
        /// A SiteMapNode that represents the parent of node; otherwise, null, if the SiteMapNode has no parent or the parent node is not accessible.
        /// </returns>
        public CustomSiteMapNode GetParentNode(CustomSiteMapNode node)
        {
            var id = new Guid(node.Key);
            var parentId = Page.GetPage(id).Parent;
            if (parentId != Guid.Empty && parentId != id)
            {
                var parent = Page.GetPage(parentId);
                if (parent.IsVisible)
                {
                    return new CustomSiteMapNode(
                        parent.Id.ToString(), parent.RelativeLink, parent.Title, parent.Description);
                }
            }

            return null;
        }

        #endregion

        #region Methods

        /// <summary>
        /// Retrieves the root node of all the nodes that are currently managed by the current provider.
        /// </summary>
        /// <returns>
        /// A SiteMapNode that represents the root node of the set of nodes that the current provider manages.
        /// </returns>
        public CustomSiteMapNode GetRootNodeCore()
        {
            var page = Page.GetFrontPage();
            return page != null ? new CustomSiteMapNode(page.Id.ToString(), page.RelativeLink, page.Title) : new CustomSiteMapNode(Guid.Empty.ToString(), "~/", "Home");
        }

        #endregion
    }
}
