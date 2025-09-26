// --------------------------------------------------------------------------------------------------------------------
// <summary>
//   Base Server Object Expression Builder
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace BlogEngine.Core.Compilation
{
using System;
using System.CodeDom;
using System.ComponentModel;
using System.Reflection;
using System.Web;
using Microsoft.AspNetCore.SystemWebAdapters;

    /// <summary>
    /// A replacement for System.Web.Compilation.BoundPropertyEntry which is not available in .NET Core
    /// </summary>
    public class BoundPropertyEntry
    {
        /// <summary>
        /// Gets or sets the expression.
        /// </summary>
        public string Expression { get; set; }

        /// <summary>
        /// Gets or sets the declaring type.
        /// </summary>
        public Type DeclaringType { get; set; }

        /// <summary>
        /// Gets or sets the property info.
        /// </summary>
        public PropertyInfo PropertyInfo { get; set; }
    }

    /// <summary>
    /// Base Server Object Expression Builder
    /// </summary>
    public abstract class BaseServerObjectExpressionBuilder
    {
        #region Properties

        /// <summary>
        ///     Gets the name of the source object.
        /// </summary>
        /// <value>The name of the source object.</value>
        public abstract string SourceObjectName { get; }

        /// <summary>
        ///     Returns a value indicating whether the current expression builder object supports no-compile pages.
        /// </summary>
        /// <value></value>
        /// <returns>true if supports expression evaluation; otherwise, false.
        /// </returns>
        public bool SupportsEvaluate
        {
            get
            {
                return true;
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Returns an object that represents an evaluated expression.
        /// </summary>
        /// <param name="target">
        /// The object containing the expression.
        /// </param>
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
        /// An object that represents the evaluated expression.
        /// </returns>
        public object EvaluateExpression(
            object target, BoundPropertyEntry entry, object parsedData, object context)
        {
            return this.GetRequestedValue(entry.Expression.Trim(), target.GetType(), entry.PropertyInfo.Name);
        }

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
        /// A <see cref="T:System.CodeDom.CodeExpression"/> that is used for property assignment.
        /// </returns>
        public CodeExpression GetCodeExpression(
            BoundPropertyEntry entry, object parsedData, object context)
        {
            var inputParams = new CodeExpression[]
                {
                    new CodePrimitiveExpression(entry.Expression.Trim()), new CodeTypeOfExpression(entry.DeclaringType),
                    new CodePrimitiveExpression(entry.PropertyInfo.Name)
                };

            // Return a CodeMethodInvokeExpression that will invoke the GetRequestedValue method using the specified input parameters
            return new CodeMethodInvokeExpression(
                new CodeTypeReferenceExpression(this.GetType()), "Instance().GetRequestedValue", inputParams);
        }

        /// <summary>
        /// Gets the requested value.
        /// </summary>
        /// <param name="key">
        /// The key of the requested value.
        /// </param>
        /// <param name="targetType">
        /// Type of the target.
        /// </param>
        /// <param name="propertyName">
        /// Name of the property.
        /// </param>
        /// <returns>
        /// The requested value.
        /// </returns>
        public object GetRequestedValue(string key, Type targetType, string propertyName)
        {
            // First make sure that the server object will be available
            if (HttpContext.Current == null)
            {
                return null;
            }

            // Get the value
            var value = this.GetValue(key);

            // Make sure that the value exists
            if (value == null)
            {
                throw new InvalidOperationException(
                    $"{SourceObjectName} field '{key}' not found.");
            }

            // If the value is being assigned to a control property we may need to convert it
            if (targetType != null)
            {
                var propDesc = TypeDescriptor.GetProperties(targetType)[propertyName];

                // Type mismatch - make sure that the value can be converted
                if (propDesc != null && propDesc.PropertyType != value.GetType() && propDesc.Converter != null)
                {
                    if (propDesc.Converter.CanConvertFrom(value.GetType()) == false)
                    {
                        throw new InvalidOperationException(
                            $"{SourceObjectName} value '{key}' cannot be converted to type {propDesc.PropertyType}.");
                    }

                    return propDesc.Converter.ConvertFrom(value);
                }
            }

            // If we reach here, no type mismatch - return the value
            return value;
        }

        #endregion

        #region Methods

        /// <summary>
        /// Gets the value.
        /// </summary>
        /// <param name="key">
        /// The key of the value to retrieve.
        /// </param>
        /// <returns>
        /// The value.
        /// </returns>
        protected abstract object GetValue(string key);

        #endregion
    }
}
