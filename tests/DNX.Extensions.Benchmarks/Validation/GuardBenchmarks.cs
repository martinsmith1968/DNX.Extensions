using System.Diagnostics.CodeAnalysis;
using BenchmarkDotNet.Attributes;
using DNX.Extensions.Validation.BuiltInTypes;

namespace DNX.Extensions.Benchmarks.Validation;

/// <summary>
/// Compares the two ways of calling a <see cref="Guard"/> check: the original
/// <c>Expression&lt;Func&lt;T&gt;&gt;</c> overloads, which compile and invoke a lambda on every
/// call to recover the argument name, against the overloads that take the value directly and get
/// the name from <c>[CallerArgumentExpression]</c> at compile time.
/// </summary>
[ExcludeFromCodeCoverage]
[MemoryDiagnoser]
[MarkdownExporterAttribute.GitHub]
public class GuardBenchmarks
{
    private readonly object _reference = new();
    private readonly string _text = "hello";
    private int _score = 7;

    [Benchmark(Baseline = true)]
    public void IsNotNull_Expression() => Guard.IsNotNull(() => _reference);

    [Benchmark]
    public void IsNotNull_Value() => Guard.IsNotNull(_reference);

    [Benchmark]
    public void IsNotNullOrEmpty_Expression() => Guard.IsNotNullOrEmpty(() => _text);

    [Benchmark]
    public void IsNotNullOrEmpty_Value() => Guard.IsNotNullOrEmpty(_text);

    [Benchmark]
    public void IsGreaterThan_Expression() => Guard.IsGreaterThan(() => _score, 5);

    [Benchmark]
    public void IsGreaterThan_Value() => Guard.IsGreaterThan(_score, 5);

    [Benchmark]
    public void IsBetween_Expression() => Guard.IsBetween(() => _score, 5, 10);

    [Benchmark]
    public void IsBetween_Value() => Guard.IsBetween(_score, 5, 10);
}
