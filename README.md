# DNX.Extensions

[![CI Build](https://github.com/martinsmith1968/DNX.Extensions/actions/workflows/ci-build.yml/badge.svg?branch=main)](https://github.com/martinsmith1968/DNX.Extensions/actions/workflows/ci-build.yml)

The bits that are often found lacking or missing from the .NET base class library - as extension
methods, so your code reads at the level you are thinking at.

```csharp
// Instead of this
var escapedCode = string.Format("{0}{1}{2}",
    code != null && code.StartsWith("[") ? null : "[",
    code,
    code != null && code.EndsWith("]") ? null : "]"
    );

// write this
var escapedCode = code.EnsureStartsAndEndsWith("[", "]");
```

```csharp
"2024-03-15".ToDateTime();                 // parse, with an Is/To pair for 17 built-in types
status.GetDescription();                   // the [Description] off an enum value
age.IsBetween(18, 65);                     // inclusive or exclusive bounds, 16 types
Guard.IsNotNull(customer);                 // clears the compiler's null state at the call site
settings.MergeWith(overrides);             // dictionary merge - unique, first or last wins
await RunSafely.ExecuteAsync(SendAsync()); // no try/catch at the call site
```

**Three things worth knowing up front:**

- **It never throws `NullReferenceException`** - a nullable parameter is one the code checks, and a
  non-nullable reference parameter leaves null as the caller's risk. Annotated for nullable
  reference types throughout. [More on the rule](#this-library-never-throws-nullreferenceexception)
- **Next to no dependencies** - none at all on `net8.0` and `net10.0`; `netstandard2.0` adds
  `Microsoft.CSharp`, for the DLR support that is in-box on modern .NET
- **`netstandard2.0`, `net8.0` and `net10.0`**, so .NET Framework consumers are included

## Installation

From NuGet package explorer:

`Install-Package DNX.Extensions`

or via the .NET CLI:

`dotnet add package DNX.Extensions`

Replaces the previous collection [DNX.Helpers](https://github.com/martinsmith1968/DNX.Helpers)

## Namespaces

| Namespace | Purpose |
|---|---|
| `Arrays` ([docs](docs/Arrays.md)) | Array/byte-array helpers - null/empty checks, padding, shifting, reducing, hex/ASCII conversion |
| `Assemblies` ([docs](docs/Assemblies.md)) | Assembly metadata (`AssemblyDetails`) and type-discovery helpers |
| `Collections` ([docs](docs/Collections.md)) | `HashSet<T>`/`Queue<T>`/`Stack<T>` helpers - null/empty checks and bulk add/enqueue/push |
| `Comparers` ([docs](docs/Comparers.md)) | Functional `IComparer<T>`/`IEqualityComparer<T>` adapters built from delegates |
| `Conversion` ([docs](docs/Conversion.md)) | String-to-type parsing (`To{Type}`/`Is{Type}`) for 17 built-in types (including BigInteger), plus Guid conversion |
| `DateTimes` ([docs](docs/DateTimes.md)) | DateTime manipulation - set/reset date and time parts, quarters, month spans |
| `Dictionaries` ([docs](docs/Dictionaries.md)) | `IDictionary` merging, key renaming, dictionary/`ExpandoObject` conversion |
| `Enumerations` ([docs](docs/Enumerations.md)) | Enum parsing, attribute/description lookup, flag manipulation |
| `Exceptions` ([docs](docs/Exceptions.md)) | Custom exception types and exception-chain helpers |
| `Execution` ([docs](docs/Execution.md)) | `RunSafely` - safe execution wrappers (sync and async) with optional exception handling; `Retry` - retry with configurable backoff |
| `IO` ([docs](docs/IO.md)) | `DirectoryInfo`/`FileInfo`/path helpers - searching, relative paths, friendly file sizes, ensuring directories exist |
| `Linq` ([docs](docs/Linq.md)) | `IEnumerable`/`IList` helpers, tuple lists, `NameValueCollection` conversion |
| `Maths` ([docs](docs/Maths.md)) | Numeric/comparable range checks (`IsBetween`, bounds) for 16 built-in types (including BigInteger) |
| `Objects` ([docs](docs/Objects.md)) | Generic object helpers - type conversion, dictionary projection, null-coalescing |
| `Providers` ([docs](docs/Providers.md)) | Functional `IFormatProvider` adapter built from a delegate |
| `Reflection` ([docs](docs/Reflection.md)) | Attribute, expression, property/field, and type-default reflection helpers |
| `Services` ([docs](docs/Services.md)) | `ServiceResult<T>` - lightweight success/failure result wrapper |
| `Streams` ([docs](docs/Streams.md)) | `Stream` read/write helpers |
| `Strings` ([docs](docs/Strings.md)) | Case conversion, substring extraction, masking, splitting, regex parsing, interpolation |
| `Threading` ([docs](docs/Threading.md)) | Thread-start helpers, producer/consumer queue, named mutexes, `Task` helpers (timeout, fire-and-forget, aggregated `WhenAll` failures) |
| `Validation` ([docs](docs/Validation.md)) | `Guard` - parameter guard clauses, capturing the argument name automatically |

## Versioning

The major and minor numbers are set in one place - `VersionMajor` and `VersionMinor` in
[Directory.Build.props](Directory.Build.props) - which is also where the CI build
([ci-build.yml](.github/workflows/ci-build.yml)) reads them from. Local builds are
`<major>.<minor>.0.0-dev`; CI builds the assembly version as
`<major>.<minor>.<yyddd>.<run><attempt>`, and the package version from that plus a suffix off
the primary branch.

Three branch conventions publish to NuGet, and nothing else does:

| Branch | Package |
| ------ | ------- |
| `main` | the release package |
| `rc/**` | `-rc` prerelease |
| `beta/**` | `-beta` prerelease |

Every other branch, and every ordinary pull request, still packs and uploads the `.nupkg` as a
build artifact (suffixed `-beta`), but does not publish it.

The published package is the release - there is no GitHub Release here. A build of `main` does
tag the commit `v<assembly version>`.

## Repository conventions

### This library never throws `NullReferenceException`

A library-wide invariant, and the rule that governs how arguments are annotated and checked.

- Where a parameter is annotated nullable (`?`), the code **checks it before use**. A `?` parameter
  that is dereferenced unguarded is a defect, not a caller error.
- Where a reference-type parameter is left non-nullable, the library is relying on nullable
  annotations to warn the caller, and **passing null there is at the caller's own risk** - no check
  is promised.
- Throwing `ArgumentNullException`, normally through `Guard`, is the usual way of honouring this.
  What the invariant forbids is the unguarded dereference that surfaces to a caller as
  `NullReferenceException`.

The reason is diagnosability. Consumers come from any setup, including ones with nullable disabled,
where the compiler warns them about nothing. An `ArgumentNullException` naming the offending
parameter can be acted on; an `NullReferenceException` thrown from inside somebody else's library
cannot.

Generated C# files are checked in alongside their source templates and are marked with an
`<auto-generated>` header. Edit the corresponding `*.Template.cs` file, then run `BuildAll.ps1`
from the repository root to regenerate the `.generated.cs` files. CI verifies that generation
does not leave tracked or untracked generated-file changes.

A template is itself a valid C# file, excluded from compilation, so an editor highlights and
resolves it. Its placeholders are `__Type__` and `__Name__`, and the `using` aliases that make them
resolve live in a `// <template-only>` block that `BuildAll.ps1` strips during generation.
[docs/CodeGeneration.md](docs/CodeGeneration.md) covers why it is built this way, and which
alternatives were considered and rejected.

The Conversion extension sources are stored under `src/DNX.Extensions/Conversion`, but their
public namespace is `DNX.Extensions.Converters.BuiltInTypes`. This directory/namespace
difference is intentional and preserves the existing public API; new Conversion extensions
should follow that namespace.

## Changelog

See [CHANGELOG.md](CHANGELOG.md) - breaking changes, deprecations and what each release carries.

## To Do

See [To Do.md](To%20Do.md)

## Contributing

Contributions welcome. All code must be comprehensively covered by unit tests using [xUnit](https://xunit.net).

## Credits

By Martin Smith, 2001 onwards

## Licence

[Licence](LICENSE)
