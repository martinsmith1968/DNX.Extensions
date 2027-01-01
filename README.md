# DNX.Extensions

[![CI Build](https://github.com/martinsmith1968/DNX.Extensions/actions/workflows/ci-build.yml/badge.svg?branch=main)](https://github.com/martinsmith1968/DNX.Extensions/actions/workflows/ci-build.yml)

A .NET package that contains the bits that are often found lacking or missing from the .NET
standard library. It has minimal dependencies on other packages and so is designed to be
included in your projects with little or no disruption.

It is designed around the premise that code should be as readable as possible at the highest
level possible.

E.g. Replaces code that would normally look something like:
```csharp
var escapedCode = string.Format("{0}{1}{2}",
    code != null && code.StartsWith("[") ? null : "[",
    code,
    code != null && code.EndsWith("]") ? null : "]"
    );
```

with

```csharp
var escapedCode = code.EnsureStartsAndEndsWith("[", "]");
```

Replaces the previous collection [DNX.Helpers](https://github.com/martinsmith1968/DNX.Helpers)

## Installation

From NuGet package explorer:

`Install-Package DNX.Extensions`

or via the .NET CLI:

`dotnet add package DNX.Extensions`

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
