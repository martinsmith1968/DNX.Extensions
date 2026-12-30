# Code generation

Several families of near-identical source files are generated per type rather than written out by
hand - the `Convert{Type}` / `Maths{Type}` / `Guard{Type}` extensions, and their test-data
counterparts. This page records how that works, what the current pipeline does well and badly, and
which alternatives were weighed up and rejected, so the question does not get re-opened from
scratch.

Reviewed 2026-12-28.

## How it works today

`BuildAll.ps1`, at the repository root, finds every `*.Template.cs` file, loads the `BuildData.ps1`
sitting beside it, and writes one output file per entry in that script's `$build_data` hashtable.

| Template | Generates | Files |
| --- | --- | ---: |
| `src/.../Conversion/BuiltInTypes/ConvertExtensions.Template.cs` | `Convert{Type}Extensions.generated.cs` | 17 |
| `src/.../Maths/BuiltInTypes/MathsExtensions.Template.cs` | `Maths{Type}Extensions.generated.cs` | 16 |
| `src/.../Validation/BuiltInTypes/GuardBuiltInTypes.Template.cs` | `Guard{Type}Extensions.generated.cs` | 16 |
| `tests/.../Conversion/BuiltInTypes/ConvertExtensionsTests.Template.cs` | `Convert{Type}ExtensionsTests.generated.cs` | 17 |
| `tests/.../Conversion/BuiltInTypes/TestsDataSource/ConvertExtensionsTestsDataSource.Template.cs` | `Convert{Type}ExtensionsTestsDataSource.generated.cs` | 17 |
| `tests/.../Maths/BuiltInTypes/MathsExtensionsTests.Template.cs` | `Maths{Type}ExtensionsTests.generated.cs` | 16 |
| `tests/.../Maths/BuiltInTypes/TestsDataSource/MathsExtensionsTestsDataSource.Template.cs` | `Maths{Type}ExtensionsTestsDataSource.generated.cs` | 16 |

115 files and roughly 15,400 lines in total - 6,351 under `src`, 9,011 under `tests`. Both figures
have come down a long way: `src` was 10,103 before item 1 removed the generated comparison families,
and the total was 18,494 before item 3 stopped emitting the branches that do not apply. `src` has
since gone back up by 720 lines, from deprecating the expression overloads as DNXE003 - a
conditional `[Obsolete]` and a `<remarks>` on each of the four generated `IsBetween` expression
overloads, times 16 types.

The engine is `Update-TagsInText`: a regex replace of `#Key#` with the matching value from the
hashtable. That is the whole of it. There are no expressions, no conditionals and no loops.

Generated files are checked in, and `ci-build.yml` runs `BuildAll.ps1` and then fails the build if
any `*.generated.cs` is modified or untracked afterwards, on both the Windows and Linux runners.

## What works, and has to survive any change

Worth stating plainly, because most proposals to re-platform code generation quietly give these up:

1. **There is no drift.** The CI check means a template edit without a regeneration cannot ship.
   This is the correctness guarantee that source generators are usually adopted to obtain, and it is
   already in place.
2. **The output is reviewable.** 112 of the 149 public methods on `Guard` are generated - it was
   304 of 329 before item 1 - and because they are checked in, a pull request that changes the
   public API shows it as a diff.
3. **No tooling dependency.** No IDE, no `dotnet tool`, no build-time package. `pwsh` and nothing
   else, behaving identically on both CI runners.
4. **Any generated file can just be read**, by anyone, for the type they care about.

## What does not work

All three symptoms trace back to the engine having no logic.

### Dead branches in every generated file - fixed

Per-type variation had to be smuggled past a substitution-only engine, so each template opens with
`#define SomeTag__Name__` and branches on it - and the branch *for every type* landed in the file
*for every type*. The worst case was
`tests/.../TestsDataSource/ConvertExtensionsTestsDataSource.Template.cs`: a 257 line template
generating 17 files that each carried all 17 types' data blocks, 16 of them inert.

Fixed by item 3 below. The templates still branch, which is the right place for it; the generated
files no longer do. That same worst-case file is now 84 lines.

### Generation-time facts deferred to runtime

The sharper symptom. Because a template cannot evaluate anything, facts that are settled while
generating end up as runtime string comparisons against the type's own name:

```csharp
// ConvertExtensionsTestsDataSource.Template.cs
private static readonly bool IsSigned = !(
    "__Type__".StartsWith("U", StringComparison.OrdinalIgnoreCase)
    || "__Type__".Equals("byte", StringComparison.OrdinalIgnoreCase)
    );
```

Whether `uint` is signed is known before a single line is written.

### No syntax highlighting while editing a template - fixed

A `.cs.template` file was not a `.cs` file, so the editor treated it as plain text. This was the
day-to-day irritation, and the one that had driven past attempts to change engine. Fixed by item 4
below.

## Direction

In priority order. The first item is worth more than any change of engine.

### 1. Generate less - DONE

Implemented. `Guard`'s four comparison checks are now one generic method each; the per-type
generation of them is gone. Measured effect:

| | Before | After |
| --- | ---: | ---: |
| `Guard` public static methods | 329 | 149 |
| of which generated | 304 | 112 (all `IsBetween`) |
| Generated lines under `src` | 10,103 | 6,231 |

`IsBetween` stays generated: it has no BCL equivalent, and its message text needs
`Maths{Type}Extensions.GetLowerBound` / `GetUpperBound` per type.

Much of the generated surface did not need generating at all. A single generic method constrained
to `IComparable<T>` replaces the whole comparison family:

```csharp
public static void IsGreaterThan<T>(T val, T min, [CallerArgumentExpression(nameof(val))] string paramName = null)
    where T : IComparable<T>
```

Verified to compile against all 16 generated types - `Guid` and `BigInteger` included - on
`netstandard2.0`, `net8.0` and `net10.0` with `TreatWarningsAsErrors`. `IComparable<T>` is in
netstandard2.0, so this needs no generic math, no `INumber<T>` and no per-target API split.

That collapses the 192 generated `Guard` comparison methods - 4 checks x 3 call shapes x 16 types -
into 12. Three consequences:

- `Guid` ordering moves to `Guid.CompareTo`. This has **already happened**, separately: the
  benchmarking below turned up a defect in the old ordering, and it was fixed on its own merits in
  PR #31. The collapse no longer depends on it.
- `float` / `double` `NaN` handling moves to `CompareTo` semantics, which removes the divergence
  documented under DNXE002 in [Validation.md](Validation.md).
- It is binary breaking, which suits 3.0.

#### Aside: the benchmark found a defect (since fixed)

Worth recording, because it is the clearest argument for measuring a thing before re-tooling around
it. Until PR #31, `Guard.IsGreaterThan` on

```csharp
Guard.IsGreaterThan(Guid.Parse("ffffffff-ffff-ffff-ffff-fffffffffffe"), Guid.Empty);
```

**threw `ArgumentOutOfRangeException`**, although every other ordering in .NET - `OrderBy`,
`SortedSet<Guid>`, `Guid.CompareTo`, the BCL `ThrowIf*` family - puts that value above `Guid.Empty`.
`ToBigInteger()` reads `Guid.ToByteArray()` as a *signed* little-endian integer, so a Guid whose
final byte has its high bit set came out negative.

`Guid.NewGuid()` fills that byte at random, so approximately half of all random Guids were ordered
below `Guid.Empty` by these guards. The first benchmark run reported `NA` for the generated Guid
case precisely because the benchmark for the *passing* path threw on every iteration. `Guard` and
`Maths` now compare Guids through `IComparable<Guid>`.

#### Measured cost

Measured rather than assumed - a constrained call on a value-type generic does not box and is
usually inlined, but that is exactly the sort of assumption the expression-tree benchmarks already
disproved once. `GuardComparisonBenchmarks` in `tests/DNX.Extensions.Benchmarks` holds the
prototype; it is `internal` to that project, so no library API moves until the numbers justify it.

BenchmarkDotNet v0.15.8, .NET 10.0.16, Intel Core i9-10885H CPU 2.40GHz, measured against `main`
after PR #31:

| Comparison | Generated | Generic, `IComparable<T>` |
| --- | ---: | ---: |
| `int` | 0.2734 ns | 0.4395 ns |
| `DateTime` | 0.4667 ns | 0.3819 ns |
| `decimal` | 7.5980 ns | 7.9877 ns |
| `Guid` | 1.8627 ns | 2.0711 ns |

**There is no performance argument either way.** Every row is a wash, and the three cheap ones are
at or below what BenchmarkDotNet can resolve - an earlier run of the identical code put `int` at
0.0117 ns generated against 0.3862 ns generic, the opposite ordering, from the same source on the
same machine. At this scale the JIT either elides the call or does not, and which way it falls moves
the number by more than the difference being measured.

The `Guid` row used to be the exception, and is worth recording because it shows what PR #31 bought.
Before it, the generated code compared Guids by converting through `ToBigInteger()`:

| `Guid` comparison | Mean | Allocated |
| --- | ---: | ---: |
| Generated, before PR #31 (`ToBigInteger`) | 37.0042 ns | 80 B |
| Generated, after PR #31 (`CompareTo`) | 1.8627 ns | - |
| Generic, `IComparable<Guid>` | 2.0711 ns | - |

Fixing the ordering defect also removed the allocation, and with it the one measurable advantage the
generic form had. The case for the collapse was therefore **entirely about deleting 192 methods**,
not about speed - and on that basis it was done. See the status note at the top of item 1.

This does not remove generation altogether: `Conversion` genuinely needs per-type code, because the
parse APIs differ per type, and the test data sources need per-type data.

### 2. Snippet values, for small per-type differences - NO LONGER APPLICABLE

**Item 1 consumed the only candidate.** The illustration below was the `Guard` comparison branch,
and those methods no longer exist. Of the two per-type branches left in the templates, neither is a
small expression difference:

- `MathsExtensions.Template.cs` - `Guid` has no comparison *operators*, so the difference is the
  *shape* of eight comparisons plus two bound selections (`value.CompareTo(x) >= 0` against
  `value >= x`), not a substitutable fragment. Expressing it as snippet values would take ten tags
  carrying hard-coded variable names. The better answer is to drop the branch and use `CompareTo`
  for every type, which is item 1's principle rather than this one - see the note under item 3.
- `ConvertExtensions.Template.cs` - the `DateTime` branch is a different parse implementation
  altogether (nine lines against four), which is squarely item 3.

The technique is still right for what it describes, so it is kept on record below for the next time
a small per-type difference appears.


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

### 3. Generation-time conditionals, for large per-type blocks - DONE

Implemented as `Resolve-TemplateConditionals` in `BuildAll.ps1`. The templates keep their `#if` /
`#elif` / `#else` / `#endif` blocks; the generator evaluates them against the type being generated
and emits only the branch that applies.

How it tells a generation-time condition from a compile-time one: a template declares its symbol on
the first line as `#define <something>__Name__`, so substituting that line with every `Name` in the
build data gives the complete set of generation-time symbols. A condition naming one of those is
resolved and removed; anything else - `NET8_0_OR_GREATER` and the like - is emitted untouched, since
the C# compiler evaluates it per target framework. The `#define` itself is dropped, having existed
only to drive the conditionals.

Measured effect: generated output falls from 18,494 lines to 14,642, a 21% reduction, with the
behaviour unchanged - the same 12,630 tests pass, and regeneration remains idempotent.

The remaining per-type branches are in the templates where they belong: the `DateTime` parse in
`ConvertExtensions.Template.cs` and the `Guid` comparisons in `MathsExtensions.Template.cs`.

For `Maths` there is a second option worth deciding between first: make the comparison uniform by
using `CompareTo` for all 16 types, which removes the branch rather than hiding it. Verified cost of
doing so - it changes behaviour only where `NaN` is used as a *bound*, not as the value:

| Call | Operators (today) | `CompareTo` |
| --- | --- | --- |
| `double.NaN.IsBetween(1, 10)` | `false` | `false` |
| `5.0.IsBetween(double.NaN, 10)` | `false` | **`true`** |
| `5.0.IsBetween(1, double.NaN)` | `false` | `false` |
| `GetLowerBound(double.NaN, 10, true)` | `10` | **`NaN`** |
| `GetUpperBound(double.NaN, 10, true)` | `10` | `10` |


For the test data sources, keep the branches but stop emitting the dead ones: teach `BuildAll.ps1`
to evaluate `#if` / `#elif` / `#else` / `#endif` itself against the type being generated, and write
out only the matching branch. Templates keep exactly the shape they have now, generated files shrink
to their own data, and it is a small amount of PowerShell rather than a new dependency.

### 4. Templates as valid C#, for highlighting - DONE

Implemented, and the reason the symptom above is marked fixed. Each template was renamed from
`X.cs.template` to `X.Template.cs` and excluded from compilation with
`<Compile Remove="**/*.Template.cs" />`, so MSBuild ignores it while the editor sees C#.

Placeholders moved from `#Type#` / `#Name#` to `__Type__` / `__Name__`, which are valid C# identifier
fragments - `Maths__Name__Extensions` parses as an identifier where `Maths#Name#Extensions` did not.
The engine needed no change for that: `BuildData.ps1` already chose the delimiters, and now sets them
to `__`.

Each template opens with a block of `using` aliases that give the placeholders something to resolve
to while editing, including the cross-references between generated families:

```csharp
// <template-only>
using __Type__ = System.Int32;
using Maths__Name__Extensions = DNX.Extensions.Maths.BuiltInTypes.MathsInt32Extensions;
// </template-only>

public static void IsGreaterThan(__Type__ val, __Type__ min, string paramName = null)
```

`Remove-TemplateOnlyBlocks` in `BuildAll.ps1` strips that block during generation, since after
substitution it would read `using int = System.Int32;`.

One latent bug had to be fixed first: the output-filename substitution was the only call not passing
the configured delimiters, so it silently used the `#` defaults. With `__` delimiters that would have
left the "remove previous generated files" wildcard unexpanded, quietly deleting nothing - harmless
until the first time a type is removed from `BuildData.ps1`.

Verified by the check that makes a change of this shape safe: generated output is **byte-identical**
across all 115 files.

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
API change show up as a diff in a pull request, across a surface where 112 of the 149 methods on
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
