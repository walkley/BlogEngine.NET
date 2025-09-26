// --------------------------------------------------------------------------------------------------------------------
// <summary>
//   Linq Length Expression Builder
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace BlogEngine.Core.Compilation
{
using System;
using System.CodeDom;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Reflection;
using System.Web;

    /// <summary>
    /// Linq Length Expression Builder
    /// </summary>
    /// <remarks>
    /// The example usage below uses an Employee table with a Name column. Employee may need to be namespace referenced
    ///     like improvGroup.Manager.Data.Employee if the namespace of the page is different than the data entity namespace.
    /// </remarks>
    /// <example>
    /// &lt;asp:TextBox ID="TextBoxName" runat="server" MaxLength='&lt;%$LinqLength:Employee.Name%&gt;' /&gt;
    /// </example>
    [AttributeUsage(AttributeTargets.Class)]
    public class LinqLengthAttribute : Attribute
    {
        public string Prefix { get; }

        public LinqLengthAttribute(string prefix)
        {
            Prefix = prefix;
        }
    }

    [LinqLength("LinqLength")]
    public class LinqLengthExpressionBuilder
    {
        #region Public Methods

        /// <summary>
        /// Gets the length for an entity property.
        /// </summary>
        /// <param name="expression">The expression in format 'TypeName.PropertyName'</param>
        /// <returns>The length of the property.</returns>
        public static int GetLength(string expression)
        {
            var typeName = BeforeLast(expression, ".");
            var propertyName = AfterLast(expression, ".");

            return PropertyLength(typeName, propertyName);
        }

        #endregion

        #region Methods

        /// <summary>
        /// Gets the end of the string after the last instance of the last.
        /// </summary>
        /// <param name="value">
        /// The string value.
        /// </param>
        /// <param name="last">
        /// The value to search for.
        /// </param>
        /// <returns>
        /// The string after the last instance of last.
        /// </returns>
        private static string AfterLast(string value, string last)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            return value.Substring(value.LastIndexOf(last) + last.Length);
        }

        /// <summary>
        /// Get the string up to the last instance of last.
        /// </summary>
        /// <param name="value">
        /// The string value.
        /// </param>
        /// <param name="last">
        /// The instance to search for the last of.
        /// </param>
        /// <returns>
        /// The string up to the last instance of last.
        /// </returns>
        private static string BeforeLast(string value, string last)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            if (last == null)
            {
                throw new ArgumentNullException(nameof(last));
            }

            return value.Substring(0, value.LastIndexOf(last));
        }

        /// <summary>
        /// Gets the string value between the start and the end.
        /// </summary>
        /// <param name="value">
        /// The value to search.
        /// </param>
        /// <param name="startText">
        /// The start text to skip.
        /// </param>
        /// <param name="endText">
        /// The end text to skip.
        /// </param>
        /// <returns>
        /// The middle of the string between start and end.
        /// </returns>
        private static string BetweenFirst(string value, string startText, string endText)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            var start = value.IndexOf(startText, StringComparison.OrdinalIgnoreCase) + startText.Length;
            var end = value.IndexOf(endText, start, StringComparison.OrdinalIgnoreCase);

            return value.Substring(start, end - start);
        }

        /// <summary>
        /// Gets the length of the property.
        /// </summary>
        /// <param name="typeName">
        /// Name of the type.
        /// </param>
        /// <param name="propertyName">
        /// Name of the property.
        /// </param>
        /// <returns>
        /// The length of the property.
        /// </returns>
        private static int PropertyLength(string typeName, string propertyName)
        {
            var attribute =
                (ColumnAttribute)
                Type.GetType(typeName, true).GetProperty(propertyName).GetCustomAttributes(
                    typeof(ColumnAttribute), false).Single();

                // <-- look, I just had to use a tiny bit of LINQ in this code!
            return int.Parse(BetweenFirst(attribute.TypeName, "char(", ")"));
        }

        #endregion
    }
}
