// --------------------------------------------------------------------------------------------------------------------
// <summary>
//   Code Expression Builder
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace BlogEngine.Core.Compilation
{
using System;
using System.CodeDom;

    /// <summary>
    /// Code Expression Builder
    /// </summary>
    /// <summary>
    /// This is a placeholder implementation that replaces the ASP.NET Framework's ExpressionBuilder functionality
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class ExpressionPrefixAttribute : Attribute
    {
        public ExpressionPrefixAttribute(string prefix)
        {
            Prefix = prefix;
        }

        public string Prefix { get; }
    }

    /// <summary>
    /// Attribute to specify expression editor (compatibility attribute)
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class ExpressionEditorAttribute : Attribute
    {
        public ExpressionEditorAttribute(string editorTypeName)
        {
            EditorTypeName = editorTypeName;
        }

        public string EditorTypeName { get; }
    }

    /// <summary>
    /// Base class for expression builders in .NET Core
    /// </summary>
    public abstract class ExpressionBuilder
    {
        public abstract CodeExpression GetCodeExpression(
            BoundPropertyEntry entry, object parsedData, ExpressionBuilderContext context);
    }

    /// <summary>
    /// Context class for expression builders
    /// </summary>
    public class ExpressionBuilderContext
    {
        public string VirtualPath { get; set; }
    }

    /// <summary>
    /// Property entry information
    /// </summary>
    public class BoundPropertyEntry
    {
        public string Expression { get; set; }
        public Type PropertyType { get; set; }
    }

    /// <summary>
    /// Code Expression Builder implementation
    /// </summary>
    [ExpressionPrefix("Code")]
    [ExpressionEditor("BlogEngine.Core.Compilation.Design.CodeExpressionEditor, BlogEngine.Core")]
    public class CodeExpressionBuilder : ExpressionBuilder
    {
        #region Public Methods

        /// <summary>
        /// Returns code that is used during page execution to obtain the evaluated expression.
        /// </summary>
        /// <param name="entry">
        /// The object that represents information about the property bound to by the expression.
        /// </param>
        /// <param name="parsedData">
        /// The object containing parsed data.
        /// </param>
        /// <param name="context">
        /// Contextual information for the evaluation of the expression.
        /// </param>
        /// <returns>
        /// A CodeExpression that is used for property assignment.
        /// </returns>
        public override CodeExpression GetCodeExpression(
            BoundPropertyEntry entry, object parsedData, ExpressionBuilderContext context)
        {
            return new CodeSnippetExpression(entry.Expression.Trim());
        }

        #endregion
    }
}
