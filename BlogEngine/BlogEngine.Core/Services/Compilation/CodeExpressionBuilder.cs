// --------------------------------------------------------------------------------------------------------------------
// <summary>
//   Code Expression Builder
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace BlogEngine.Core.Compilation
{
using System.CodeDom;

    /// <summary>
    /// Code Expression Builder
    /// </summary>
    /// <example>
    /// page.aspx:
    ///     &lt;asp:CheckBox id="chk1" runat="server" Text='&lt;%$ code: DateTime.Now %&gt;' /&gt;
    /// web.config:
    ///     &lt;compilation debug="true"&gt;
    ///         &lt;expressionBuilders&gt;
    ///             &lt;add expressionPrefix="code" type="WebApp.Compilation.CodeExpressionBuilder, WebApp" /&gt;
    ///         &lt;/expressionBuilders&gt;
    ///     &lt;/compilation&gt;
    /// </example>
    public class CodeExpressionBuilder
    {
        #region Public Methods

        /// <summary>
        /// Returns code that is used during page execution to obtain the evaluated expression.
        /// </summary>
        /// <param name="expression">The expression to evaluate</param>
        /// <returns>A CodeExpression that is used for property assignment.</returns>
        public CodeExpression GetCodeExpression(string expression)
        {
            return new CodeSnippetExpression(expression.Trim());
        }

        #endregion
    }
}
