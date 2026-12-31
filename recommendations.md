# DNX.Extensions — Codebase Recommendations

Analysis of the source, tests, docs, and packaging. CI workflow action versions and dependabot
configuration were already addressed separately and are not covered here.

This file was last reconciled against the actual codebase on 2026-12-30. Several items from the
original analysis have since been resolved (see "Resolved" below); the open items are what remain.

## Open

### Needs a decision

- **`StringExtensions.IsValidNumber()` throws `NullReferenceException` in any process that has not
  set `CultureInfo.DefaultThreadCurrentCulture`** - which is every process by default, since that
  property starts out null. The parameterless overload passes it straight to
  `BuildNumberValidationRegexForCulture`, which dereferences `cultureInfo.NumberFormat` six times.
  Verified by running it:

  ```
  DefaultThreadCurrentCulture is null: True
  THREW "123".IsValidNumber()  [no culture set]                        -> NullReferenceException
  OK    "123".IsValidNumber()  [after setting DefaultThreadCurrentCulture] -> True
  ```

  - **This is the most serious of the findings**: it is not an edge case but the default state, so
    the parameterless overload is unusable as shipped unless the consumer happens to have set a
    thread culture.
  - It survived because the test masks it. `Test_IsValidNumber_default_culture` assigns
    `CultureInfo.DefaultThreadCurrentCulture` in its own `try` before calling, so the one case it is
    named for - no culture set - is the one case it never exercises. The `null` and `""` rows pass
    only because the empty-text check returns before the culture is read.
  - The fix is a fallback (`cultureInfo ?? CultureInfo.CurrentCulture`, which is what
    `DefaultThreadCurrentCulture` is a deliberate override *of*), plus a test that does not set the
    property. Both are behaviour changes, hence recorded rather than applied. The call site carries a
    comment pointing here.

- **`ProducerConsumerQueue.Dispose()` throws `NullReferenceException` when called twice.** Verified
  by running it: one `Dispose()` is fine, a second throws. `Dispose` enqueues a null item as the
  consumer's exit signal, which reaches `EnqueueItems(null)`, which calls `_queuedItems.Clear()` -
  and `_queuedItems` was already set to null by the first shutdown. The `else` branch immediately
  below guards for precisely this (`if (_queuedItems != null)`), so again the test is present on one
  path and missing on the other.
  - This one is worth more than the invariant: `IDisposable.Dispose` is required to be callable more
    than once without throwing, so a `using` block plus an explicit `Dispose()`, or any
    double-disposal in a finaliser path, hits it.
  - A one-line `?.` fixes it, but it is still a behaviour change, so it is recorded rather than
    applied. The call site is marked with a comment pointing here.

- **`DictionaryExtensions` cannot be annotated without a `where TK : notnull` constraint.**
  `MergeUnique`, `MergeFirst` and `MergeLast` all build a `Dictionary<TK, TV>`, and
  `Dictionary<TKey, TValue>` requires `TKey : notnull`, so an unconstrained `TK` raises CS8714. The
  constraint is honest - a `Dictionary` throws `ArgumentNullException` for a null key at run time
  regardless - but it lands in metadata as a *constraint* rather than an annotation, and a
  nullable-enabled caller instantiating with `string?` would start seeing CS8714 of their own.
  - Not hard-breaking: CS8714 is a warning, and a caller with nullable disabled sees nothing. But it
    is a bigger step than the annotations elsewhere in this pass, so the whole namespace is left for
    now rather than annotated halfway.
  - The rest of the file is straightforward - `GetValue`'s `defaultValue` and return are nullable,
    and the `(object)key` casts become `(object?)key` now that `Guard.IsNotNull` accepts one.
  - `ToStringDictionary` has a smaller version of the same thing: its key selector is
    `x.Split(...).FirstOrDefault()`, typed `string?`. `Split` on a non-empty element always yields at
    least one entry, so indexing `[0]` is equivalent for every reachable input, but that is a code
    change rather than an annotation.
  - **Two more files are blocked behind it**, found while annotating Strings:
    `RegexStringExtensions` (a capture group that did not participate has no value, so
    `ParseToKeyValuePair` wants `KeyValuePair<string?, string?>`, which then needs `ToDictionary`
    over a nullable key - the same CS8714) and `Strings/Interpolation/*`
    (`StringInterpolation.InterpolateWithAll` calls `DictionaryExtensions.MergeFirst` directly, and
    `NamedInstance.ToDictionary` has to return `IDictionary<string, object?>` because
    `AsDictionary` does). Both are otherwise ready and waiting on this one answer.

- **`ReflectionExtensions.GetNestedPropertyValueByName` throws `NullReferenceException`**, which
  [the library's own invariant](README.md#this-library-never-throws-nullreferenceexception) forbids.
  It dereferences `instance` with no null check, and recurses with a value that is null whenever the
  property was not found, so a nested path through a null or missing link throws. Confirmed by
  running it:
  - `outer.GetNestedPropertyValueByName("Child.Name")` with `Child == null` -> `NullReferenceException`
  - `outer.GetNestedPropertyValueByName("Missing.Name")` -> `NullReferenceException`
  - its sibling `GetPropertyInfoByName("Child.Name")` returns `null` for the same input, because that
    one does test for null - so the two disagree on the same shape of input
  The fix is a *behaviour* decision rather than an annotation one: return `null` for an unresolvable
  path (matching `GetPropertyInfoByName`, and what the null check already does one branch over), or
  throw `ArgumentNullException` for a null `instance` and `null` for a missing link. Until that is
  decided the method is deliberately held outside the nullable context with `#nullable disable`, so
  the annotation pass stayed behaviour-preserving.

### Low impact

- **`EnumerableExtensions.GetAt` throws `NullReferenceException` for a negative index on a null
  list**, also against [the invariant](README.md#this-library-never-throws-nullreferenceexception).
  The method clearly means to tolerate a null list - its `return` tests `list != null` - but the
  negative-index branch above it dereferences `list.Count` first:

  ```csharp
  if (index < 0)
      index = list.Count + index;     // null list dereferenced here

  return list != null && index >= 0 && index < list.Count ? list[index] : default;
  ```

  Confirmed by running it: `GetAt(null, 0)` returns `null`, `GetAt(null, -1)` throws. The null test
  is simply in the wrong place; hoisting it above the index adjustment fixes it with no change for
  any non-null input. Left for the same reason as the item above - it is a behaviour change, however
  small. `GetItemAt(null, -1)` happens to be safe, because it resolves the index through
  `GetAbsoluteIndex` / `IsIndexValid` before indexing.


- `ArrayExtensions.ShiftLeft` / `ShiftRight` do not validate `by`. A value above the array length,
  or below zero, falls through to `Array.Copy` and surfaces as its exception, naming `length`,
  `sourceIndex` or `sourceArray` rather than `by` - and the two methods do not even agree on the
  type (`ShiftLeft(-1)` throws `ArgumentOutOfRangeException`, `ShiftRight(-1)` throws
  `ArgumentException`). Every other array method in the file guards its arguments with `Guard`.
  Documented as-is in the XML docs for now, rather than changed - tightening it would alter which
  exception callers see.
- **Nullable annotations: in progress on `feature/nullable-annotations`.** The project-level
  `<Nullable>disable</Nullable>` is still in place and stays there until the item above is answered -
  the per-file `#nullable enable` route is what is being used, so the flag can only be flipped once
  every file is covered. 75 of the 79 hand-written source files are annotated, plus all 49 generated
  ones via their templates, with 0 warnings on all three target frameworks throughout. The four
  outstanding files are `DictionaryExtensions`, `RegexStringExtensions` and the two under
  `Strings/Interpolation`, all behind the `where TK : notnull` question.
  - The rule the pass follows is now recorded in
    [README.md](README.md#this-library-never-throws-nullreferenceexception): a nullable parameter is
    one the code already checks, and a non-nullable reference parameter leaves null as the caller's
    risk. Annotation has been behaviour-preserving throughout; anything needing a behaviour change
    is recorded above rather than applied.
- `MutexManager` (`src/DNX.Extensions/Threading/Mutexes/MutexManager.cs`) has no dedicated test
  file of its own - it's exercised via `tests/DNX.Extensions.Tests/Threading/MutexTests.cs`
  instead (`Acquire`, `AcquireNoWait`, `CanAcquire` are all covered there). Cosmetic at most; not
  an actual coverage gap.

## Resolved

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
