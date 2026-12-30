# DNX.Extensions — Codebase Recommendations

Analysis of the source, tests, docs, and packaging. CI workflow action versions and dependabot
configuration were already addressed separately and are not covered here.

This file was last reconciled against the actual codebase on 2026-12-28. Several items from the
original analysis have since been resolved (see "Resolved" below); the open items are what remain.

## Open

### Low impact

- `ArrayExtensions.ShiftLeft` / `ShiftRight` do not validate `by`. A value above the array length,
  or below zero, falls through to `Array.Copy` and surfaces as its exception, naming `length`,
  `sourceIndex` or `sourceArray` rather than `by` - and the two methods do not even agree on the
  type (`ShiftLeft(-1)` throws `ArgumentOutOfRangeException`, `ShiftRight(-1)` throws
  `ArgumentException`). Every other array method in the file guards its arguments with `Guard`.
  Documented as-is in the XML docs for now, rather than changed - tightening it would alter which
  exception callers see.
- The `BuildData.ps1` → `*.Template.cs` → `*.generated.cs` pipeline (Convert/Maths/Guard built-in-type
  families, plus their test-data counterparts) generates files that each carry **every** type's
  dead `#if`/`#elif` branches, not just their own - adding a type means touching a shared template
  and N generated files. Reviewed in full on 2026-12-28; see
  [docs/CodeGeneration.md](docs/CodeGeneration.md) for how the pipeline works, what it gets right
  (no drift, reviewable output, no tooling dependency), the four agreed improvements, and why
  Roslyn source generators and T4 were both rejected. The dead branches are no longer treated as
  an accepted pattern - they are item 3 of that direction.
- Library targets `netstandard2.0;net8.0;net10.0` with `Nullable` disabled project-wide, despite
  `LangVersion=Latest`. Several recently-added methods (`StreamExtensions.WriteAllText`,
  `IO.PathExtensions.CombineWith`, `Guard.IsNotNullOrEmpty`, the `Retry` delegates) have
  null-handling behavior that nullable annotations would make self-documenting at the call site.
  A bigger, cross-cutting change - not a quick win.
- The `IsSigned` / `HasDecimalPlaces` / `UsesExponentApproximations` flags in
  `ConvertExtensionsTestsDataSource.Template.cs` are still computed at *runtime*, by comparing the
  type's own name as a string (`"__Type__".StartsWith("U", ...)`). Whether `uint` is signed is
  settled before a line is generated. Now that `BuildAll.ps1` can resolve conditionals, these could
  become generation-time values, but they are test-data flags only and nothing depends on the
  distinction being cheap.
- Two tests assert that something has *not* happened after a fixed wait, so on a slow runner they
  pass without exercising the behaviour at all - `ProducerConsumerQueueTests.cs:242`
  (`Thread.Sleep(50)` then `processed.IsSet.ShouldBeFalse()`) and `TaskExtensionsTests.cs:123`
  (`await Task.Delay(50)` then `caught.ShouldBeNull()`). Neither can fail spuriously, so this is
  about coverage rather than flakiness; fixing means asserting something positive about the
  deferral instead of the absence of an effect.
- `MutexManager` (`src/DNX.Extensions/Threading/Mutexes/MutexManager.cs`) has no dedicated test
  file of its own - it's exercised via `tests/DNX.Extensions.Tests/Threading/MutexTests.cs`
  instead (`Acquire`, `AcquireNoWait`, `CanAcquire` are all covered there). Cosmetic at most; not
  an actual coverage gap.

## Resolved

- **`BuildAll.ps1` had unexplained fixed `Start-Sleep` calls** - two of them, 100ms each, run once
  per template and once per generated file: 122 sleeps, 12.2 of the 16.1 seconds a full run took.
  They were added to work around generated files occasionally being written as zero bytes. The cause
  was never identified, and could not be reproduced now: 10 full runs with the sleeps removed, plus
  2,000 iterations each of reading a template straight after deleting the generated files beside it,
  writing and immediately re-measuring, and deleting then recreating the same path - no failures.
  Note also that one of the sleeps sat *after* the template read, where it could not have prevented a
  bad read, and that the issue reportedly survived two different write APIs.
  Rather than keep a timing-based hope, the failure is now detected: the template read is checked for
  emptiness, which is the one thing that silently produces a directory of zero byte files, and every
  write is verified against its expected byte count, retried once, then raised with the path and both
  counts. A full run is 2.7 seconds. Bare-string `throw`s became typed exceptions at the same time.
- **`ArrayExtensions` shipped with no XML docs**, behind a file-level `#pragma warning disable 1591`
  - the only file in `src/` that did this, and invisible to CI because `CS1591` is suppressed
  project-wide. All five methods are now documented (including the `ArgumentNullException` that
  `PadLeft` and `Reduce` throw, and the `by` behaviour noted under Open above) and the pragma is
  gone.
- **`Guard` compiled an `Expression<Func<T>>` on every call** just to recover a parameter name.
  Measured at ~104,000 ns and 4,351 B *per guard clause*
  (`tests/DNX.Extensions.Benchmarks/Validation/GuardBenchmarks.cs`) - the original note called this
  "relatively expensive", which undersold it by about five orders of magnitude. Every check now
  also has a value overload that takes the argument directly and gets its name from
  `[CallerArgumentExpression]` at compile time, with no expression tree involved: sub-nanosecond
  and zero allocation. The expression overloads are kept (they delegate to the value ones, so
  the checking logic exists once) and the library's own ~38 call sites were moved to the value
  form. An `internal` `CallerArgumentExpressionAttribute` polyfill covers `netstandard2.0`.
  See `docs/Validation.md` for the two call shapes and how they differ.
- **Inconsistent / missing null-guarding** - `DictionaryExtensions` and `ArrayExtensions.PadLeft`/`Reduce`
  now consistently use `Guard.IsNotNull`/`Guard.IsNotNullOrEmpty`.
- **Silent, undiagnosable exception swallowing** - `ObjectExtensions.To<T>`/`ChangeType<T>` and
  `DateTimeExtensions.ParseDateAsUtc` (both default-value overloads) now delegate to
  `RunSafely.Execute` and accept an optional `exceptionHandler`, matching the pattern already used
  elsewhere in the codebase instead of a bare `catch { return defaultValue; }`.
- **README doesn't document the API** - expanded with a full namespace table, installation
  instructions, and project background; every namespace now links to a `docs/*.md` reference page
  (property/method tables + runnable examples), verified against current source and tests.
- **No symbols package (`.snupkg`)** - `IncludeSymbols`/`SymbolPackageFormat=snupkg` added to
  `DNX.Extensions.csproj`; verified via `dotnet pack` that both a `.nupkg` and `.snupkg` are produced.
- **Stale `PackageReleaseNotes`** ("Migration from DNX.Helpers") - now points to a URL rather than
  embedding static text that goes stale every release. Repointed at `CHANGELOG.md` once the GitHub
  Releases were deleted, which had left it aimed at an empty page.
- **Dead lock/null-check in `MutexManager`/`Mutex` static constructors** - removed; the CLR
  already guarantees a type's static constructor runs exactly once.
- **Stale copyright year (2019)** - updated to the correct range.
- **Single-target `netstandard2.0`** - now multi-targets `netstandard2.0;net8.0;net10.0`.
- **`PackageReadmeFile` not set** - this claim in the original analysis was already inaccurate at
  the time it was written; it is set (`README.md`).
