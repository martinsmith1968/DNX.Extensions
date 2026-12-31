#if NETSTANDARD2_0
// ReSharper disable once CheckNamespace
namespace System.Diagnostics.CodeAnalysis;

/// <summary>
/// Polyfill of <c>System.Diagnostics.CodeAnalysis.NotNullIfNotNullAttribute</c>, which is in-box
/// from .NET Core 3.0 / netstandard2.1 onwards but absent from netstandard2.0.
/// </summary>
/// <remarks>
/// Applied to a return value, this says the result is not null whenever the named argument was not
/// null - the shape of every "returns null only for a null input" method. Several of the reflection
/// helpers behave exactly that way, and without this the caller has to re-check a result that
/// cannot be null, or suppress the warning with <c>!</c>.
/// See <see cref="System.Runtime.CompilerServices.CallerArgumentExpressionAttribute"/> for why an
/// <c>internal</c> declaration suffices.
/// </remarks>
[AttributeUsage(
    AttributeTargets.Parameter | AttributeTargets.Property | AttributeTargets.ReturnValue,
    AllowMultiple = true,
    Inherited = false)]
internal sealed class NotNullIfNotNullAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NotNullIfNotNullAttribute"/> class.
    /// </summary>
    /// <param name="parameterName">The name of the argument whose nullness decides the result's.</param>
    public NotNullIfNotNullAttribute(string parameterName)
    {
        ParameterName = parameterName;
    }

    /// <summary>
    /// Gets the name of the argument whose nullness decides the result's.
    /// </summary>
    public string ParameterName { get; }
}
#endif
