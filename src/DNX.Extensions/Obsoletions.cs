namespace DNX.Extensions;

/// <summary>
/// Diagnostic ids and message text for the APIs this library has deprecated.
/// </summary>
/// <remarks>
/// <para>
/// Each deprecation carries a <c>DiagnosticId</c> so that a consumer can suppress one group of
/// warnings (<c>&lt;NoWarn&gt;DNXE001&lt;/NoWarn&gt;</c>, or <c>#pragma warning disable DNXE001</c>)
/// without blanket-suppressing <c>CS0618</c> and losing every other obsoletion warning with it.
/// This mirrors how the BCL marks its own deprecations (<c>SYSLIB0001</c> and friends).
/// </para>
/// <para>
/// The deprecated members are not going to be removed: <c>netstandard2.0</c> is still a target and
/// has no framework replacement for any of them. Every <c>[Obsolete]</c> here is applied under
/// <c>#if NET8_0_OR_GREATER</c>, so it appears only on the targets where the replacement exists.
/// </para>
/// </remarks>
internal static class Obsoletions
{
    /// <summary>
    /// Resolves a diagnostic id to its section in the Validation reference page.
    /// </summary>
    internal const string UrlFormat = "https://github.com/martinsmith1968/DNX.Extensions/blob/main/docs/Validation.md#{0}";

    /// <summary>
    /// Guard null / empty / whitespace checks superseded by the BCL from .NET 8 onwards.
    /// </summary>
    internal const string GuardNullChecksDiagId = "DNXE001";

    /// <summary>
    /// Guard comparison checks superseded by the BCL from .NET 8 onwards.
    /// </summary>
    internal const string GuardComparisonsDiagId = "DNXE002";

    private const string Retained = " Guard keeps this check for netstandard2.0 consumers; it will not be removed.";

    internal const string GuardIsNotNull = "Use ArgumentNullException.ThrowIfNull instead." + Retained;

    internal const string GuardIsNotNullOrEmpty = "Use ArgumentException.ThrowIfNullOrEmpty instead." + Retained;

    internal const string GuardIsNotNullOrWhitespace = "Use ArgumentException.ThrowIfNullOrWhiteSpace instead." + Retained;

    internal const string GuardIsGreaterThan = "Use ArgumentOutOfRangeException.ThrowIfLessThanOrEqual instead - the BCL names the failure condition where Guard names the required state." + Retained;

    internal const string GuardIsGreaterThanOrEqualTo = "Use ArgumentOutOfRangeException.ThrowIfLessThan instead - the BCL names the failure condition where Guard names the required state." + Retained;

    internal const string GuardIsLessThan = "Use ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual instead - the BCL names the failure condition where Guard names the required state." + Retained;

    internal const string GuardIsLessThanOrEqualTo = "Use ArgumentOutOfRangeException.ThrowIfGreaterThan instead - the BCL names the failure condition where Guard names the required state." + Retained;
}
