using BlogEngine.Core.Data.Contracts;
using BlogEngine.Core.Data.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace BlogEngine.Core.Data
{
    /// <summary>
    /// Lookups repository
    /// </summary>
    public class LookupsRepository : ILookupsRepository
    {
        private Lookups lookups = new Lookups();
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IServiceProvider _serviceProvider;

        /// <summary>
        /// Constructor for LookupsRepository
        /// </summary>
        /// <param name="webHostEnvironment">The web host environment</param>
        /// <param name="serviceProvider">The service provider</param>
        public LookupsRepository(IWebHostEnvironment webHostEnvironment, IServiceProvider serviceProvider = null)
        {
            _webHostEnvironment = webHostEnvironment;
            _serviceProvider = serviceProvider;
            if (_serviceProvider != null)
            {
                _userManager = _serviceProvider.GetService<UserManager<IdentityUser>>();
            }
        }

        /// <summary>
        /// Default constructor
        /// </summary>
        public LookupsRepository()
        {
            // For backward compatibility
        }

        /// <summary>
        /// List of available cultures
        /// </summary>
        /// <returns>List of cultures</returns>
        public Lookups GetLookups()
        {
            if (!Security.IsAuthorizedTo(Rights.AccessAdminPages))
                throw new UnauthorizedAccessException();

            LoadCultures();

            LoadSelfRegisterRoles();

            LoadPages();

            LoadAuthors();

            LoadCategories();

            LoadThemes();

            LoadEditorOptions();

            return lookups;
        }

        void LoadCultures()
        {
            var items = new List<SelectOption>();

            items.Add(new SelectOption { OptionName = "Auto", OptionValue = "Auto" });
            items.Add(new SelectOption { OptionName = "English", OptionValue = "en" });

            if (File.Exists(Path.Combine(AppContext.BaseDirectory, "PrecompiledApp.config")))
            {
                var precompiledDir = AppContext.BaseDirectory;
                var translations = Directory.GetFiles(
                    precompiledDir, "App_GlobalResources.resources.dll", SearchOption.AllDirectories);
                foreach (var translation in translations)
                {
                    var path = Path.GetDirectoryName(translation);
                    if (path == null)
                        continue;

                    var resourceDir = path.Remove(0, precompiledDir.Length);
                    if (String.IsNullOrEmpty(resourceDir))
                        continue;

                    var info = CultureInfo.GetCultureInfoByIetfLanguageTag(resourceDir);
                    items.Add(new SelectOption { OptionName = info.NativeName, OptionValue = resourceDir, IsSelected = false });
                }
            }
            else
            {
                var path = _webHostEnvironment != null
                    ? Path.Combine(_webHostEnvironment.WebRootPath, "App_GlobalResources/")
                    : Path.Combine(AppContext.BaseDirectory, "App_GlobalResources/");
                foreach (var file in Directory.GetFiles(path, "labels.*.resx"))
                {
                    var index = file.LastIndexOf(Path.DirectorySeparatorChar) + 1;
                    var filename = file.Substring(index);
                    filename = filename.Replace("labels.", string.Empty).Replace(".resx", string.Empty);
                    var info = CultureInfo.GetCultureInfoByIetfLanguageTag(filename);
                    items.Add(new SelectOption { OptionName = info.NativeName, OptionValue = filename, IsSelected = false });
                }
            }
            lookups.Cultures = items;
        }

        void LoadSelfRegisterRoles()
        {
            var roles = new List<SelectOption>();
            // In .NET 8, System.Web.Security.Roles is not available
            // Using the Rights approach to get role information from the current security context
            var availableRoles = new List<string>();

            // This is a placeholder until proper role management can be implemented
            // You may need to inject a RoleManager and use it here
            availableRoles.Add("Administrators");
            availableRoles.Add("Editors");
            availableRoles.Add("Users");

            foreach (var role in availableRoles.Where(r => !r.Equals(BlogConfig.AnonymousRole, StringComparison.OrdinalIgnoreCase)))
            {
                roles.Add(new SelectOption { OptionName = role, OptionValue = role });
            }
            lookups.SelfRegisterRoles = roles;
        }

        void LoadAuthors()
        {
            var items = new List<SelectOption>();

            if (!Security.IsAuthorizedTo(Rights.EditOtherUsersPosts))
            {
                items.Add(new SelectOption { OptionName = Security.CurrentUser.Identity.Name, OptionValue = Security.CurrentUser.Identity.Name });
            }
            else
            {
                // Using ASP.NET Core Identity instead of Membership API
                if (_userManager != null)
                {
                    // Get users from UserManager
                    var users = _userManager.Users.ToList();

                    foreach (var user in users.OrderBy(u => u.UserName))
                    {
                        items.Add(new SelectOption { OptionName = user.UserName, OptionValue = user.UserName });
                    }
                }
                else
                {
                    // Fallback if _userManager is not available
                    items.Add(new SelectOption { OptionName = "Admin", OptionValue = "Admin" });
                }
            }
            lookups.AuthorList = items;
        }

        void LoadPages()
        {
            var pages = new List<SelectOption>();
            foreach (var page in Page.Pages)
            {
                if (!page.IsDeleted)
                {
                    pages.Add(new SelectOption { OptionName = page.Title, OptionValue = page.Id.ToString() });
                }
            }
            lookups.PageList = pages;
        }

        void LoadCategories()
        {
            var cats = new List<SelectOption>();
            foreach (var cat in Category.Categories)
            {
                cats.Add(new SelectOption { OptionName = cat.Title, OptionValue = cat.Id.ToString() });
            }
            lookups.CategoryList = cats;
        }

        void LoadThemes()
        {
            var items = new List<SelectOption>();
            var packages = Packaging.FileSystem.LoadThemes();

            foreach (var pkg in packages)
            {
                items.Add(new SelectOption { OptionName = pkg.Title, OptionValue = pkg.Id.ToString() });
            }
            lookups.InstalledThemes = items;
        }

        void LoadEditorOptions()
        {
            var bs = BlogSettings.Instance;

            lookups.PostOptions = new EditorOptions {
                OptionType ="Post",
                ShowSlug = bs.PostOptionsSlug,
                ShowDescription = bs.PostOptionsDescription,
                ShowCustomFields = bs.PostOptionsCustomFields
            };

            lookups.PageOptions = new EditorOptions {
                OptionType = "Page",
                ShowSlug = bs.PageOptionsSlug,
                ShowDescription = bs.PageOptionsDescription,
                ShowCustomFields = bs.PageOptionsCustomFields
            };
        }

        /// <summary>
        /// Editor options
        /// </summary>
        /// <param name="options">Options</param>
        public void SaveEditorOptions(EditorOptions options)
        {
            if (!Security.IsAuthorizedTo(Rights.AccessAdminPages))
                throw new UnauthorizedAccessException();

            var bs = BlogSettings.Instance;
            if (options.OptionType == "Post")
            {
                bs.PostOptionsSlug = options.ShowSlug;
                bs.PostOptionsDescription = options.ShowDescription;
                bs.PostOptionsCustomFields = options.ShowCustomFields;
            }
            if (options.OptionType == "Page")
            {
                bs.PageOptionsSlug = options.ShowSlug;
                bs.PageOptionsDescription = options.ShowDescription;
                bs.PageOptionsCustomFields = options.ShowCustomFields;
            }
            bs.Save();
        }
    }
}
