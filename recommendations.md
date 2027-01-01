# DNX.Extensions — Codebase Recommendations

Analysis of the source, tests, docs, and packaging. CI workflow action versions and dependabot
configuration were already addressed separately and are not covered here.

This file was last reconciled against the actual codebase on 2027-01-01. Several items from the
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
- **The project-level `<Nullable>` flag is still `disable` in both `DNX.Extensions.csproj` and
  `DNX.Extensions.Tests.csproj`**, now that every source file carries its own `#nullable enable` (see
  Resolved). Flipping it to `enable` and deleting the 124 per-file directives is the tidier end
  state - and it would make a *new* file annotated by default rather than silently unannotated - but
  it is a change of its own: the test project is not annotated at all, so enabling it there would
  raise warnings across the test suite. Left as a follow-up rather than folded into the annotation
  pass.
- `MutexManager` (`src/DNX.Extensions/Threading/Mutexes/MutexManager.cs`) has no dedicated test
  file of its own - it's exercised via `tests/DNX.Extensions.Tests/Threading/MutexTests.cs`
  instead (`Acquire`, `AcquireNoWait`, `CanAcquire` are all covered there). Cosmetic at most; not
  an actual coverage gap.

## Resolved

- **The library is annotated for nullable reference types, end to end.** 124 of the 128 `.cs` files
  under `src` declare which arguments and results can be null, with 0 warnings on all three target
  frameworks: 72 hand-written files, all three generation templates, and all 49 generated files. The
  four without `#nullable enable` are the attribute polyfills under `Compatibility`, which declare
  attributes and have nothing to annotate.
  - The rule the pass follows is recorded in
    [README.md](README.md#this-library-never-throws-nullreferenceexception): a nullable parameter is
    one the code already checks, and a non-nullable reference parameter leaves null as the caller's
    risk. Annotation was behaviour-preserving throughout - the four exceptions it turned up were
    fixed deliberately and separately, as the item below records.
  - **`DictionaryExtensions` takes the `where TK : notnull` constraint** (decided 2027-01-01). This
    was the one open question of the pass, and it unblocked the last four files. `MergeUnique`,
    `MergeFirst` and `MergeLast` all build a `Dictionary<TK, TV>`, which requires `TKey : notnull`,
    so an unconstrained `TK` raised CS8714 - and the constraint is honest either way, because a
    `Dictionary` throws `ArgumentNullException` for a null key at run time regardless. It lands in
    metadata as a constraint rather than an annotation, so a nullable-enabled caller instantiating
    with `string?` now sees CS8714 of its own; that is a warning, and a caller with nullable
    disabled sees nothing.
    - `RegexStringExtensions` and `Strings/Interpolation/*` were blocked behind it and are annotated
      with it: a capture group that did not participate has no value, so the regex parsers now
      return `string?` *values* (the keys stay non-null), and `StringInterpolation` calls
      `MergeFirst` directly while `NamedInstance.ToDictionary` returns `IDictionary<string, object?>`
      because `AsDictionary` does.
    - `ToStringDictionary`'s key selector was `x.Split(...).FirstOrDefault()`, typed `string?`;
      it indexes `[0]` instead, which `Split` guarantees for every reachable input.

- **Four `NullReferenceException`s, all found by annotating for nullable and all now fixed.** Each
  was the same shape - a null test present on one path and missing on another - and each is pinned
  by a regression test that fails against the old behaviour.
  - **`StringExtensions.IsValidNumber()`** threw for any non-empty text in a process that had not set
    `CultureInfo.DefaultThreadCurrentCulture`, which is every process by default. The worst of the
    four: the parameterless overload was unusable as shipped.
    `BuildNumberValidationRegexForCulture` now falls back to `CultureInfo.CurrentCulture`, which is
    what `DefaultThreadCurrentCulture` is an override *of*, so the explicit-null culture overload is
    covered by the same fallback.
    - It survived because the test masked it: `Test_IsValidNumber_default_culture` assigns the
      property in its own `try` before calling, so the one state it is named for was never
      exercised. The new test sets it to `null` explicitly.
  - **`ProducerConsumerQueue.Dispose()`** threw when called twice, breaking the `IDisposable`
    contract as well as the invariant. Fixing it needed more than the null guard it first appeared
    to: with `_queuedItems?.Clear()` in place the second call got further and then threw
    `ObjectDisposedException` from `_waitHandle.Set()` instead. `Dispose` now uses the standard
    disposed flag, checked and set under the queue lock while the shutdown itself runs outside it -
    holding the lock across `WaitForConsumersToComplete` would deadlock against the consumer thread.
  - **`ReflectionExtensions.GetNestedPropertyValueByName`** threw for a nested path through a null or
    absent link. It now returns `null`, matching its sibling `GetPropertyInfoByName`, which already
    returned `null` for the same input, and matching the `propertyInfo == null` branch one line over.
  - **`EnumerableExtensions.GetAt`** threw for a negative index on a null list, while returning
    `null` for index 0 on the same list - the null test sat below the negative-index branch that
    dereferenced `list.Count`. The test is hoisted; the theory covers both signs.

- **Generated files each carried every type's dead `#if`/`#elif` branches** - adding a type meant
  touching a shared template and N generated files. `Resolve-TemplateConditionals` in `BuildAll.ps1`
  now evaluates the type conditionals at generation time and emits only the branch that applies
  (PR #36): 18,494 lines of generated output down to 14,642, with the same 12,630 tests passing. The
  pipeline review that set this out is [docs/CodeGeneration.md](docs/CodeGeneration.md) (2026-12-28),
  including why Roslyn source generators and T4 were both rejected.
- **Test-data flags were computed at runtime** - `IsSigned` / `HasDecimalPlaces` /
  `UsesExponentApproximations` in `ConvertExtensionsTestsDataSource.Template.cs` decided whether, say,
  `uint` is signed by comparing the type's own name as a string (`"__Type__".StartsWith("U", ...)`)
  in the generated code, although it is settled long before a line is generated. They are now
  derived in `BuildData.ps1` and substituted in as `private const bool` literals. No engine change
  was needed: `Update-TagsInText` already turns every key of a `$build_data` entry into a `__Tag__`.
  - Verified the generated values match the old rules for all 17 types, one by one.
  - `Resolve-TemplateConditionals` was the other candidate, and is the wrong tool here - it matches a
    single symbol per `#if`, so "unsigned" would have taken a four-branch `#elif` chain repeating the
    same line. Facts about a type belong in the data file; conditionals are for differences in
    *shape*.
  - `UsesExponentApproximations` was inverted - defined as `!(float || double)` and used as
    `!UsesExponentApproximations`, so the name claimed the opposite of what the flag held. It now
    reads in the positive sense, true for the two types that do approximate.
- **Two tests asserted that something had *not* happened after a fixed wait**, so on a slow runner
  they passed without exercising the behaviour at all. Neither could fail spuriously, so this was
  coverage rather than flakiness. Both now wait on a positive signal instead:
  - `ProducerConsumerQueueTests.Queue_can_defer_items_until_the_can_handle_hook_allows_them` slept
    50ms and then asserted the item had not been processed - which held equally if the consumer
    thread had not yet looked at it. The `canHandle` hook now signals when it turns the item down,
    and the test waits for that before asserting. The wait is load-bearing: if the hook were ever
    bypassed it would time out rather than the assertion passing vacuously.
  - `TaskExtensionsTests.Swallows_a_cancelled_task_without_invoking_the_exception_handler` delayed
    50ms and then asserted nothing was reported. It now runs an already-faulted task through the
    identical path first, as a control, and asserts that *did* report - which is sound because
    awaiting an already-completed task never yields, so `FireAndForget`'s pipeline finishes before
    the call returns. Confirmed by mutation: routing `OperationCanceledException` to the handler in
    `RunSafely` fails the test on both target frameworks.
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
