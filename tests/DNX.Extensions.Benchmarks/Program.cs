using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using BenchmarkDotNet.Running;

namespace DNX.Extensions.Benchmarks;

[ExcludeFromCodeCoverage]
public class Program
{
    // args are forwarded to BenchmarkDotNet so a single class or method can be run locally,
    // e.g. --filter *GuardBenchmarks*. CI passes none, so the default is to run everything.
    public static void Main(string[] args)
    {
        BenchmarkRunner.Run(
            Assembly.GetExecutingAssembly(),
#if DEBUG
            new DevelopmentConfig(),
#else
            null,
#endif
            args
            );
    }
}
