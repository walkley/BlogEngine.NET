using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;
using System;
using System.IO;
using System.IO.Compression;
using Microsoft.AspNetCore.Components;
using System.Net;
using BlogEngine.Core.Web.Scripting;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;

namespace BlogEngine.Core.Web.HttpModules
{
    /// <summary>
/// Compresses the output using standard gzip/deflate.
    /// </summary>
    public sealed class CompressionModule
    {
        private readonly RequestDelegate _next = null;
        #region Constants and Fields

        /// <summary>
        /// The deflate string.
        /// </summary>
        private const string Deflate = "deflate";

        /// <summary>
        /// The gzip string.
        /// </summary>
        private const string Gzip = "gzip";

        #endregion

        #region Public Methods

        /// <summary>
/// Compresses the response stream using either deflate or gzip depending on the client.
        /// </summary>
        /// <param name="context">
        /// The HTTP context to compress.
        /// </param>
        public static void CompressResponse(HttpContext context)
        {
            if (!BlogSettings.Instance.EnableHttpCompression)
            {
                WillCompressResponse = false;
                return;
            }

            // In ASP.NET Core, compression is handled differently
            // We'll set a flag that can be used to enable response compression middleware
            if (IsEncodingAccepted(Deflate))
            {
                WillCompressResponse = true;
                SetEncoding(Deflate);
            }
            else if (IsEncodingAccepted(Gzip))
            {
                WillCompressResponse = true;
                SetEncoding(Gzip);
            }
        }

        #endregion

        #region Private Methods

        private static bool WillCompressResponse
        {
            get
            {
                var accessor = new HttpContextAccessor();
                HttpContext context = accessor.HttpContext;
                if (context == null) { return false; }
                return context.Items["will-compress-resource"] != null && (bool)context.Items["will-compress-resource"];
            }
            set
            {
                var accessor = new HttpContextAccessor();
                HttpContext context = accessor.HttpContext;
                if (context == null) { return; }
                context.Items["will-compress-resource"] = value;
            }
        }

        #endregion

        #region Implemented Interfaces

        #region IHttpModule

        /// <summary>
        /// Disposes of the resources (other than memory) used by the module.
        /// </summary>
        public void Dispose()
        {
            // Nothing to dispose;
        }

        /* This method is used to register events.
        public void Init(HttpApplication context)
        {
            context.PreRequestHandlerExecute += ContextPostReleaseRequestState;
            context.Error += new EventHandler(context_Error);
        }
        */
        void context_Error(object sender, EventArgs e)
        {
            // In ASP.NET Core, error handling is different
            // We just need to reset the compression flag
            if (WillCompressResponse)
            {
                WillCompressResponse = false;
            }
        }

        #endregion

        #endregion

        #region Methods

        /// <summary>
        /// Checks the request headers to see if the specified
        ///     encoding is accepted by the client.
        /// </summary>
        /// <param name="encoding">
        /// The encoding.
        /// </param>
        /// <returns>
        /// The is encoding accepted.
        /// </returns>
        private static bool IsEncodingAccepted(string encoding)
        {
            var accessor = new HttpContextAccessor();
            var context = accessor.HttpContext;
            return context.Request.Headers["Accept-encoding"].ToString() != "" &&
                   context.Request.Headers["Accept-encoding"].ToString().Contains(encoding);
        }

        /// <summary>
        /// Adds the specified encoding to the response headers.
        /// </summary>
        /// <param name="encoding">The encoding.</param>
        private static void SetEncoding(string encoding)
        {
            /* Added by CTA: In this context, this is a Controller object */
            var accessor = new HttpContextAccessor();
            accessor.HttpContext.Response.Headers.Add("Content-encoding", encoding);
        }

        /// <summary>
        /// Handles the request processing.
        /// </summary>
        /// <param name="context">The HTTP context.</param>
        public static async Task ProcessRequestAsync(HttpContext context)
        {
            // bundled javacripts and styles
            if (context.Request.Path.Value.Contains("/Scripts/") ||
                context.Request.Path.Value.Contains("/Styles/") ||
                context.Request.Path.Value.EndsWith(".js.axd"))
            {
                if (!context.Request.Path.Value.EndsWith(".js", StringComparison.OrdinalIgnoreCase) &&
                    !context.Request.Path.Value.EndsWith(".css", StringComparison.OrdinalIgnoreCase) &&
                    !context.Request.Path.Value.EndsWith(".png", StringComparison.OrdinalIgnoreCase) &&
                    !context.Request.Path.Value.EndsWith(".swf", StringComparison.OrdinalIgnoreCase))
                {
                    SetHeaders(context);
                    CompressResponse(context);
                }
            }

            // only when standard page is requested
            if ((context.Request.Method == "GET" || context.Request.Method == "POST") &&
                !context.Request.Headers.ContainsKey("X-MicrosoftAjax"))
            {
                CompressResponse(context);

                if (!context.Request.Path.Value.Contains("/admin/", StringComparison.OrdinalIgnoreCase))
                {
                    WillCompressResponse = true;
                    // Note: WebResourceFilter not needed in ASP.NET Core as we use middleware
                }
            }
        }

        private static void SetHeaders(HttpContext context)
        {
            var response = context.Response;

            // Set cache headers
            response.Headers[HeaderNames.Vary] = "Accept-Encoding";
            response.Headers[HeaderNames.Expires] = DateTime.UtcNow.AddDays(30).ToString("R");
            response.Headers[HeaderNames.CacheControl] = "public, max-age=31536000";

            var etag = $"\"{context.Request.Path.Value.GetHashCode()}\"";
            StringValues incomingEtag = context.Request.Headers[HeaderNames.IfNoneMatch];

            response.Headers[HeaderNames.ETag] = etag;

            if (!StringValues.IsNullOrEmpty(incomingEtag) && incomingEtag.ToString() == etag)
            {
                context.Response.Clear();
                context.Response.StatusCode = (int)HttpStatusCode.NotModified;
                var responseFeaturesFeature = context.Features.Get<IHttpResponseFeature>();
                if (responseFeaturesFeature != null)
                {
                    responseFeaturesFeature.ReasonPhrase = "Not Modified";
                }
            }
        }
        public CompressionModule(RequestDelegate next)
        {
            _next = next;
        }

        /// <summary>
        /// Invoke the middleware
        /// </summary>
        /// <param name="context">The HTTP context</param>
        /// <returns>A task representing the asynchronous operation</returns>
        public async Task InvokeAsync(HttpContext context)
        {
            await ProcessRequestAsync(context);
            await _next(context);
        }
        #endregion
    }
}
