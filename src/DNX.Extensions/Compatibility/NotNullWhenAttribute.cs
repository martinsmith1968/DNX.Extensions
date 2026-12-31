#if NETSTANDARD2_0
// ReSharper disable once CheckNamespace
namespace System.Diagnostics.CodeAnalysis;

/// <summary>
/// Polyfill of <c>System.Diagnostics.CodeAnalysis.NotNullWhenAttribute</c>, which is in-box from
/// .NET Core 3.0 / netstandard2.1 onwards but absent from netstandard2.0.
/// </summary>
/// <remarks>
/// Applied to a parameter of a method returning <c>bool</c>, this says the argument is not null
/// whenever the method returns <see cref="ReturnValue"/> - the shape of every "does this have
/// anything in it" helper. Without it the compiler cannot carry the result of such a check into the
/// null state of the thing checked, which is what makes <c>Guard</c>'s own
/// <c>[NotNull]</c> promises unprovable. See
/// <see cref="System.Runtime.CompilerServices.CallerArgumentExpressionAttribute"/> for why an
/// <c>internal</c> declaration suffices.
/// </remarks>
[AttributeUsage(AttributeTargets.Parameter, AllowMultiple = false, Inherited = false)]
internal sealed class NotNullWhenAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NotNullWhenAttribute"/> class.
    /// </summary>
    /// <param name="returnValue">The return value for which the argument is guaranteed not null.</param>
    public NotNullWhenAttribute(bool returnValue)
    {
        ReturnValue = returnValue;
    }

    /// <summary>
    /// Gets the return value for which the argument is guaranteed not null.
    /// </summary>
    public bool ReturnValue { get; }
}
#endif
