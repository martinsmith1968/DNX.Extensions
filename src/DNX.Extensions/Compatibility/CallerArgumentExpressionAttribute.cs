#if NETSTANDARD2_0
// ReSharper disable once CheckNamespace
namespace System.Runtime.CompilerServices;

/// <summary>
/// Polyfill of <c>System.Runtime.CompilerServices.CallerArgumentExpressionAttribute</c>, which is
/// in-box from .NET 6 onwards but absent from netstandard2.0.
/// </summary>
/// <remarks>
/// <para>
/// The C# compiler recognises this attribute by its full name as it appears on the parameter in
/// metadata, not by resolving the attribute type from the caller's own framework. An
/// <c>internal</c> declaration is therefore enough for external consumers of the netstandard2.0
/// asset to get the argument expression filled in, and keeps the type out of the public API.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Parameter, AllowMultiple = false, Inherited = false)]
internal sealed class CallerArgumentExpressionAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CallerArgumentExpressionAttribute"/> class.
    /// </summary>
    /// <param name="parameterName">The name of the parameter whose argument expression should be captured.</param>
    public CallerArgumentExpressionAttribute(string parameterName)
    {
        ParameterName = parameterName;
    }

    /// <summary>
    /// Gets the name of the parameter whose argument expression should be captured.
    /// </summary>
    public string ParameterName { get; }
}
#endif
