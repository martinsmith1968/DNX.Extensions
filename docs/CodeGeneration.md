# Code generation

Several families of near-identical source files are generated per type rather than written out by
hand - the `Convert{Type}` / `Maths{Type}` / `Guard{Type}` extensions, and their test-data
counterparts. This page records how that works, what the current pipeline does well and badly, and
which alternatives were weighed up and rejected, so the question does not get re-opened from
scratch.

Reviewed 2026-12-28.

## How it works today

`BuildAll.ps1`, at the repository root, finds every `*.template` file, loads the `BuildData.ps1`
sitting beside it, and writes one output file per entry in that script's `$build_data` hashtable.

| Template | Generates | Files |
| --- | --- | ---: |
| `src/.../Conversion/BuiltInTypes/ConvertExtensions.cs.template` | `Convert{Type}Extensions.generated.cs` | 17 |
| `src/.../Maths/BuiltInTypes/MathsExtensions.cs.template` | `Maths{Type}Extensions.generated.cs` | 16 |
| `src/.../Validation/BuiltInTypes/GuardBuiltInTypes.cs.template` | `Guard{Type}Extensions.generated.cs` | 16 |
| `tests/.../Conversion/BuiltInTypes/ConvertExtensionsTests.cs.template` | `Convert{Type}ExtensionsTests.generated.cs` | 17 |
| `tests/.../Conversion/BuiltInTypes/TestsDataSource/...` | `Convert{Type}ExtensionsTestsDataSource.generated.cs` | 17 |
| `tests/.../Maths/BuiltInTypes/MathsExtensionsTests.cs.template` | `Maths{Type}ExtensionsTests.generated.cs` | 16 |
| `tests/.../Maths/BuiltInTypes/TestsDataSource/...` | `Maths{Type}ExtensionsTestsDataSource.generated.cs` | 16 |

115 files and roughly 21,700 lines in total - 9,479 under `src`, 12,263 under `tests`.

The engine is `Update-TagsInText`: a regex replace of `#Key#` with the matching value from the
hashtable. That is the whole of it. There are no expressions, no conditionals and no loops.

Generated files are checked in, and `ci-build.yml` runs `BuildAll.ps1` and then fails the build if
any `*.generated.cs` is modified or untracked afterwards, on both the Windows and Linux runners.

## What works, and has to survive any change

Worth stating plainly, because most proposals to re-platform code generation quietly give these up:

1. **There is no drift.** The CI check means a template edit without a regeneration cannot ship.
   This is the correctness guarantee that source generators are usually adopted to obtain, and it is
   already in place.
2. **The output is reviewable.** 304 of the 329 public methods on `Guard` are generated; because
   they are checked in, a pull request that changes the public API shows it as a diff.
3. **No tooling dependency.** No IDE, no `dotnet tool`, no build-time package. `pwsh` and nothing
   else, behaving identically on both CI runners.
4. **Any generated file can just be read**, by anyone, for the type they care about.

## What does not work

All three symptoms trace back to the engine having no logic.

### Dead branches in every generated file

Per-type variation has to be smuggled past a substitution-only engine, so each template opens with
`#define SomeTag#Name#` and then branches on it. The branch *for every type* lands in the file *for
every type*. The worst case is
`tests/.../TestsDataSource/ConvertExtensionsTestsDataSource.cs.template`: 252 lines carrying 34
preprocessor directives, generating 17 files that each contain all 17 types' data blocks, 16 of
them inert.

### Generation-time facts deferred to runtime

The sharper symptom. Because a template cannot evaluate anything, facts that are settled while
generating end up as runtime string comparisons against the type's own name:

```csharp
// ConvertExtensionsTestsDataSource.cs.template
private static readonly bool IsSigned = !(
    "#Type#".StartsWith("U", StringComparison.OrdinalIgnoreCase)
    || "#Type#".Equals("byte", StringComparison.OrdinalIgnoreCase)
    );
```

Whether `uint` is signed is known before a single line is written.

### No syntax highlighting while editing a template

A `.cs.template` file is not a `.cs` file, so the editor treats it as plain text. This is the
day-to-day irritation, and the one that has driven past attempts to change engine.

## Direction

In priority order. The first item is worth more than any change of engine.

### 1. Generate less

Much of the generated surface does not need generating at all. A single generic method constrained
to `IComparable<T>` replaces the whole comparison family:

```csharp
public static void IsGreaterThan<T>(T val, T min, [CallerArgumentExpression(nameof(val))] string paramName = null)
    where T : IComparable<T>
```

Verified to compile against all 16 generated types - `Guid` and `BigInteger` included - on
`netstandard2.0`, `net8.0` and `net10.0` with `TreatWarningsAsErrors`. `IComparable<T>` is in
netstandard2.0, so this needs no generic math, no `INumber<T>` and no per-target API split.

That collapses 192 generated `Guard` comparison methods into 4, and the same applies to the `Maths`
`IsBetween` / `GetLowerBound` / `GetUpperBound` family. Three consequences:

- `Guid` ordering moves to `Guid.CompareTo` - which is the change already proposed in `To Do.md` on
  its own merits. The two decisions should be taken together, and the benchmarking below turned up
  a reason to take them sooner rather than later.
- `float` / `double` `NaN` handling moves to `CompareTo` semantics, which removes the divergence
  documented under DNXE002 in [Validation.md](Validation.md).
- It is binary breaking, which suits 3.0.

#### The Guid ordering is not merely unusual, it rejects valid arguments

Found while writing the benchmark below, not by reading the code. `Guard.IsGreaterThan` on

```csharp
Guard.IsGreaterThan(Guid.Parse("ffffffff-ffff-ffff-ffff-fffffffffffe"), Guid.Empty);
```

**throws `ArgumentOutOfRangeException`**, although every other ordering in .NET - `OrderBy`,
`SortedSet<Guid>`, `Guid.CompareTo`, the BCL `ThrowIf*` family - puts that value above
`Guid.Empty`. `ToBigInteger()` reads `Guid.ToByteArray()` as a *signed* little-endian integer, so
a Guid whose final byte has its high bit set comes out negative; this one is -2.

`Guid.NewGuid()` fills that byte at random, so approximately half of all random Guids are ordered
below `Guid.Empty` by these guards. The first benchmark run reported `NA` for the generated Guid
case precisely because the benchmark for the *passing* path threw on every iteration.

#### Measured cost

Measured rather than assumed - a constrained call on a value-type generic does not box and is
usually inlined, but that is exactly the sort of assumption the expression-tree benchmarks already
disproved once. `GuardComparisonBenchmarks` in `tests/DNX.Extensions.Benchmarks` holds the
prototype; it is `internal` to that project, so no library API moves until the numbers justify it.

BenchmarkDotNet v0.15.8, .NET 10.0.16, Intel Core i9-10885H CPU 2.40GHz:

| Comparison | Generated, operators | Generic, `IComparable<T>` |
| --- | ---: | ---: |
| `int` | 2.4105 ns | 0.4524 ns |
| `DateTime` | 0.4997 ns | 0.7477 ns |
| `decimal` | 7.2393 ns | 7.5198 ns |
| `Guid` | 37.0042 ns, **80 B** | 2.3234 ns, 0 B |

**`Guid` is the only row to draw a conclusion from, and it is emphatic**: the generic form is about
16x faster and allocates nothing, where the generated form allocates on every call because
`ToBigInteger()` goes through `Guid.ToByteArray()`. The `Guid_OrderingsDisagree` benchmark, which
performs the conversion twice, costs 49 ns and 120 B.

The other three rows are at or below what BenchmarkDotNet can resolve, and should not be read as
results. An earlier run of the same code put `int` at 0.0117 ns generated against 0.3862 ns generic
- the opposite ordering to the table above, from the same source on the same machine. At this scale
the JIT either elides the call or does not, and which way it falls moves the number by more than the
difference being measured. The honest summary for `int`, `DateTime` and `decimal` is that the two
forms are indistinguishable.

So there is no measured performance argument against the change, and a clear one for it on `Guid`.
Set against the 104,000 ns the expression overloads cost for years, nothing here is the deciding
factor anyway; deleting 192 generated methods and fixing a guard that rejects half of all random
Guids is.

This does not remove generation altogether: `Conversion` genuinely needs per-type code, because the
parse APIs differ per type, and the test data sources need per-type data.

### 2. Snippet values, for small per-type differences

The engine already substitutes any key from the hashtable, and a value may perfectly well be a
fragment of C# rather than a type name. Nothing in `BuildAll.ps1` has to change.

```powershell
# BuildData.ps1
"Int32" = @{ "Name" = "Int32"; "Type" = "int";  "CompareAs" = "" }
"Guid"  = @{ "Name" = "Guid";  "Type" = "Guid"; "CompareAs" = ".ToBigInteger()" }
```

```csharp
// template - replaces a four-line #if / #else / #endif block
        if (val#CompareAs# > min#CompareAs#)
```

Each generated file then contains only its own comparison, and the `#define` line at the top of
every file goes away with it.

This suits single-expression differences. It is a poor fit for large per-type *blocks*: a PowerShell
here-string can hold one, but that moves 200 lines of C# into string literals in a data file, where
there is no highlighting and no indentation help at all. That is worse than the status quo.

### 3. Generation-time conditionals, for large per-type blocks

For the test data sources, keep the branches but stop emitting the dead ones: teach `BuildAll.ps1`
to evaluate `#if` / `#elif` / `#else` / `#endif` itself against the type being generated, and write
out only the matching branch. Templates keep exactly the shape they have now, generated files shrink
to their own data, and it is a small amount of PowerShell rather than a new dependency.

### 4. Templates as valid C#, for highlighting

Rename `GuardBuiltInTypes.cs.template` to `GuardBuiltInTypes.Template.cs`, exclude it from
compilation with `<Compile Remove="**/*.Template.cs" />`, and express the placeholders as valid C#
identifiers resolved by `using` aliases in a header block at the top of the template, rather than as
`#Tag#` markers that break the parser:

```csharp
// --- template header: stripped during generation ---
using TYPE = System.Int32;
using MathsNAMEExtensions = DNX.Extensions.Maths.BuiltInTypes.MathsInt32Extensions;
// --- end template header ---

public static void IsGreaterThan(TYPE val, TYPE min, string paramName = null)
```

Generation then replaces `TYPE` with `int` and `NAME` with `Int32` on a word boundary, and drops the
header block. Both halves verified: `<Compile Remove="**/*.Template.cs" />` excludes the file from
the build cleanly, and a template in this shape compiles as real C# with no errors or warnings - so
any editor parses and highlights it, and the aliases make even the cross-references to *other*
generated classes resolve while editing.

This is strictly better than the T4 route for the same problem: a `.tt` file is never valid C#.

## Rejected

### Roslyn source generators

**Rejected 2026-12-28.** `feature/converters-source-generation` is to be abandoned.

A working `ConversionGenerator` exists on that branch and does the job. Two things were checked
before rejecting the approach rather than after:

- XML doc comments emitted by a generator **do** reach the generated `.xml` documentation file, on
  both `netstandard2.0` and `net10.0` - verified with a scratch generator. IntelliSense and the
  packaged documentation would not have suffered.
- The branch uses `ISourceGenerator`, the v1 API, which is effectively legacy; it would have needed
  migrating to `IIncrementalGenerator`.

Rejected because the checked-in output is wanted, not merely tolerated: it is what makes a public
API change show up as a diff in a pull request, across a surface where 304 of the 329 methods on
`Guard` are generated. The drift correctness that generators buy is already covered by the CI check.
Against that, a generator adds a Roslyn version to pin, `EmitCompilerGeneratedFiles` to debug
through, and a public API that exists nowhere in the repository.

### T4

**Rejected 2026-12-28**, and the reasons are worth recording so it does not come round again.

Past experience was with Visual-Studio-hosted T4: a custom tool that does not run under
`dotnet build` and cannot run on a Linux CI runner. The modern story is genuinely different -
`dotnet-t4` 3.0.0 is a cross-platform `DotnetTool` package wrapping the maintained
`Mono.TextTemplating` engine, invoked as `t4 file.tt -o out.cs`, and it would run fine in CI. One
claim to be careful of: the `Mono.TextTemplating` NuGet package itself ships no build integration -
its only MSBuild target is a target-framework compatibility warning - so the invocation would still
have to be wired into `BuildAll.ps1` by hand, exactly as now.

Rejected because, once items 2-4 above are in place, T4 adds a tool dependency and a `.tt` dialect
and buys nothing the current engine would not have. Its one genuine advantage over the status quo is
tooling support while editing, which item 4 delivers without it.

### Scriban, Handlebars and similar

Not pursued. A real template language driven from a small MSBuild task or console app would work,
but it offers nothing over items 2-4 while adding a dependency and a second language inside the
templates.
