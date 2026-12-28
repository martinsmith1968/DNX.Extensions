using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using DNX.Extensions.Conversion;
using DNX.Extensions.Validation.BuiltInTypes;

namespace DNX.Extensions.Benchmarks.Validation;

/// <summary>
/// A prototype of the generic comparison guard proposed in <c>docs/CodeGeneration.md</c>, kept here
/// rather than in the library so that it can be measured before any API is committed to.
/// </summary>
/// <remarks>
/// One method constrained to <see cref="IComparable{T}"/> would replace the 192 generated
/// comparison overloads, on every target framework including <c>netstandard2.0</c>. The question is
/// what a constrained interface call costs against the generated code, which compares with the
/// type's own operators.
/// </remarks>
[ExcludeFromCodeCoverage]
internal static class GenericGuardPrototype
{
    // string? here only because this project enables nullable; the library does not
    public static void IsGreaterThan<T>(T val, T min, [CallerArgumentExpression(nameof(val))] string? paramName = null)
        where T : IComparable<T>
    {
        if (val.CompareTo(min) > 0)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(
            paramName,
            val,
            $"{paramName} must be greater than {min}"
        );
    }
}

/// <summary>
/// Compares the generated per-type <see cref="Guard"/> comparison checks against a single generic
/// method constrained to <see cref="IComparable{T}"/>, which would replace all 192 of them.
/// </summary>
/// <remarks>
/// Four representative types: <c>int</c> for the cheapest possible operator comparison,
/// <c>DateTime</c> for a struct wrapping one field, <c>decimal</c> for an operator that is itself a
/// call, and <c>Guid</c> for the pathological case - the generated code routes it through
/// <c>ToBigInteger()</c>, which allocates, where <c>CompareTo</c> does not.
/// </remarks>
[ExcludeFromCodeCoverage]
[MemoryDiagnoser]
[MarkdownExporterAttribute.GitHub]
public class GuardComparisonBenchmarks
{
    private readonly int _int = 7;
    private readonly DateTime _dateTime = new(2026, 12, 28);
    private readonly decimal _decimal = 7.5m;

    // Greater than Guid.Empty under both orderings, so both benchmarks below measure the passing
    // path. Picking a Guid that only the BCL ordering calls greater makes the generated check throw
    // on every iteration - see Guid_OrderingsDisagree, and the note in docs/CodeGeneration.md.
    private readonly Guid _guid = Guid.Parse("00000005-0000-0000-0000-000000000000");

    // Greater than Guid.Empty under IComparable<Guid>, and *less* than it through ToBigInteger,
    // which reads the little-endian bytes as a signed integer and so makes this -2.
    private static readonly Guid GuidDisagreeing = Guid.Parse("ffffffff-ffff-ffff-ffff-fffffffffffe");

    private static readonly DateTime DateTimeMin = new(2020, 1, 1);
    private static readonly Guid GuidMin = Guid.Empty;

    [Benchmark]
    public void Int32_Generated() => Guard.IsGreaterThan(_int, 5);

    [Benchmark]
    public void Int32_Generic() => GenericGuardPrototype.IsGreaterThan(_int, 5);

    [Benchmark]
    public void DateTime_Generated() => Guard.IsGreaterThan(_dateTime, DateTimeMin);

    [Benchmark]
    public void DateTime_Generic() => GenericGuardPrototype.IsGreaterThan(_dateTime, DateTimeMin);

    [Benchmark]
    public void Decimal_Generated() => Guard.IsGreaterThan(_decimal, 5m);

    [Benchmark]
    public void Decimal_Generic() => GenericGuardPrototype.IsGreaterThan(_decimal, 5m);

    [Benchmark]
    public void Guid_Generated() => Guard.IsGreaterThan(_guid, GuidMin);

    [Benchmark]
    public void Guid_Generic() => GenericGuardPrototype.IsGreaterThan(_guid, GuidMin);

    /// <summary>
    /// The behavioural half of the decision rather than the performance half, and the cost of the
    /// conversion the generated code performs twice per comparison.
    /// </summary>
    /// <remarks>
    /// Returns <c>true</c>: the two orderings really do disagree for this value. Feeding it to
    /// <c>Guard.IsGreaterThan</c> throws, which is how the first run of these benchmarks reported
    /// <c>NA</c> for the generated Guid case.
    /// </remarks>
    [Benchmark]
    public bool Guid_OrderingsDisagree() =>
        (GuidDisagreeing.ToBigInteger() > GuidMin.ToBigInteger()) != (GuidDisagreeing.CompareTo(GuidMin) > 0);
}
