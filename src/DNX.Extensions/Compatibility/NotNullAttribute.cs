#if NETSTANDARD2_0
// ReSharper disable once CheckNamespace
namespace System.Diagnostics.CodeAnalysis;

/// <summary>
/// Polyfill of <c>System.Diagnostics.CodeAnalysis.NotNullAttribute</c>, which is in-box from
/// .NET Core 3.0 / netstandard2.1 onwards but absent from netstandard2.0.
/// </summary>
/// <remarks>
/// <para>
/// Applied to a parameter, this is a post-condition: whatever the caller passed in, it is not null
/// once the method has returned. That is exactly what a guard clause promises, and it is what lets
/// <c>Guard.IsNotNull(value)</c> clear the compiler's null state for <c>value</c> at the call site
/// instead of the caller needing a redundant check or a <c>!</c> afterwards.
/// </para>
/// <para>
/// As with <see cref="System.Runtime.CompilerServices.CallerArgumentExpressionAttribute"/>, the
/// compiler recognises this by its full name as it appears in metadata rather than by resolving the
/// type from the caller's own framework, so an <c>internal</c> declaration is enough for external
/// consumers of the netstandard2.0 asset and keeps the type out of the public API.
/// </para>
/// </remarks>
[AttributeUsage(
    AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.Property | AttributeTargets.ReturnValue,
    AllowMultiple = false,
    Inherited = false)]
internal sealed class NotNullAttribute : Attribute
{
}
#endif
