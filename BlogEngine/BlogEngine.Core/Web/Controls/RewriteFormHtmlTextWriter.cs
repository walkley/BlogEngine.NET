namespace BlogEngine.Core.Web.Controls
{
using System.IO;
using System.Web;
using Microsoft.AspNetCore.SystemWebAdapters;
using System.Text;

    /// <summary>
    /// The RewriteFormHtmlTextWriter class implements Form action tag rewriting for rewritten pages
    ///     on Mono.
    /// </summary>
    public class RewriteFormHtmlTextWriter : TextWriter
    {
        #region Constructors and Destructors

        /// <summary>
        /// Initializes a new instance of the <see cref="RewriteFormHtmlTextWriter"/> class.
        /// </summary>
        /// <param name="writer">
        /// The writer.
        /// </param>
        public RewriteFormHtmlTextWriter(TextWriter writer)
        {
            this.writer = writer;
        }

        private readonly TextWriter writer;

        /// <summary>
        /// Gets the encoding used by this TextWriter.
        /// </summary>
        public override Encoding Encoding => writer.Encoding;

        #endregion

        #region Public Methods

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

            // Write the attribute directly to the inner writer
            if (encode)
            {
                writer.Write(" {0}=\"{1}\"", name, HttpUtility.HtmlAttributeEncode(value));
            }
            else
            {
                writer.Write(" {0}=\"{1}\"", name, value);
            }
        }

        #endregion

        /// <summary>
        /// Forwards all write operations to the underlying TextWriter
        /// </summary>
        /// <param name="value">The character to write</param>
        public override void Write(char value)
        {
            writer.Write(value);
        }

        /// <summary>
        /// Forwards all write operations to the underlying TextWriter
        /// </summary>
        /// <param name="buffer">Character array to write</param>
        /// <param name="index">Starting index</param>
        /// <param name="count">Number of characters to write</param>
        public override void Write(char[] buffer, int index, int count)
        {
            writer.Write(buffer, index, count);
        }

        /// <summary>
        /// Forwards all write operations to the underlying TextWriter
        /// </summary>
        /// <param name="value">String to write</param>
        public override void Write(string value)
        {
            writer.Write(value);
        }
    }
}
