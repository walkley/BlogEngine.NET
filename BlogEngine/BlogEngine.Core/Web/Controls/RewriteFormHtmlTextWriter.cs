namespace BlogEngine.Core.Web.Controls
{
using System.IO;
using System.Web;

    /// <summary>
    /// The RewriteFormHtmlTextWriter class implements Form action tag rewriting for rewritten pages
    ///     on Mono.
    /// </summary>
    public class RewriteFormHtmlTextWriter : System.IO.TextWriter
    {
        #region Private Fields

        private readonly TextWriter _writer;

        #endregion

        #region Constructors and Destructors

        /// <summary>
        /// Initializes a new instance of the <see cref="RewriteFormHtmlTextWriter"/> class.
        /// </summary>
        /// <param name="writer">
        /// The writer.
        /// </param>
        public RewriteFormHtmlTextWriter(TextWriter writer)
            : base()
        {
            _writer = writer;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Gets the character encoding to use.
        /// </summary>
        public override System.Text.Encoding Encoding => _writer?.Encoding ?? System.Text.Encoding.UTF8;

        /// <summary>
        /// Writes a character to the text string or stream.
        /// </summary>
        /// <param name="value">The character to write.</param>
        public override void Write(char value)
        {
            _writer?.Write(value);
        }

        /// <summary>
        /// Writes a string to the text string or stream.
        /// </summary>
        /// <param name="value">The string to write.</param>
        public override void Write(string value)
        {
            _writer?.Write(value);
        }

        /// <summary>
        /// Writes the specified markup attribute and value to the output stream, and, if specified, writes the value encoded.
        /// </summary>
        /// <param name="name">
        /// The markup attribute to write to the output stream.
        /// </param>
        /// <param name="value">
        /// The value assigned to the attribute.
        /// </param>
        /// <param name="encode">
        /// true to encode the attribute and its assigned value; otherwise, false.
        /// </param>
        public void WriteAttribute(string name, string value, bool encode)
        {
            // Mono has issues identifying relative paths when the url is rewritten,
            // so we need to place the full path in the form tag's action attribute
            // or postbacks won't work in rewritten pages.
            if (Utils.IsMono)
            {
                if (name == "action")
                {
                    if (HttpContext.Current.Items["ActionAlreadyWritten"] == null)
                    {
                        value = Utils.AbsoluteWebRoot + value;
                        HttpContext.Current.Items["ActionAlreadyWritten"] = true;
                    }
                }
            }
            else
            {
                if (name == "action")
                {
                    if (HttpContext.Current.Items["ActionAlreadyWritten"] == null)
                    {
                        value = HttpContext.Current.Request.RawUrl;
                        HttpContext.Current.Items["ActionAlreadyWritten"] = true;
                    }
                }
            }

            this.Write($" {name}=\"{(encode ? System.Net.WebUtility.HtmlEncode(value) : value)}\"");
        }

        #endregion
    }
}
