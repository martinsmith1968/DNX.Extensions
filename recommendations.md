# DNX.Extensions — Codebase Recommendations

Analysis of the source, tests, docs, and packaging. CI workflow action versions and dependabot
configuration were already addressed separately and are not covered here.

This file was last reconciled against the actual codebase on 2027-01-01. Several items from the
original analysis have since been resolved (see "Resolved" below); the open items are what remain.

## Open

### Needs a decision

- **`MutexManager` deadlocks under the exact contention it exists to manage.** `Acquire` holds
  `MutexManagerLocker` for the whole of its body, and `new Mutex(name)` blocks inside that scope on
  `Monitor.Enter(LockObject)`. So a second thread waiting for a held name is holding the manager's
  lock while it waits - and the owner's `Dispose` calls `MutexManager.Release`, which needs that
  same lock. Neither side can proceed. Measured rather than reasoned about:

  ```
  blockedInitially=True  disposeCompleted=False  waiterGotThrough=False  waiterStatus=Running
  ```

  - `Dispose` never returns and the waiter never acquires; both threads are wedged for the life of
    the process. **`Acquire` is therefore unusable across threads**, which is the only situation a
    named mutex manager is for.
  - It survived because every existing test is single-threaded, which is also why the new
    `MutexManagerTests` leaves cross-thread contention uncovered: a test for it would hang the run
    rather than fail it.
  - The fix is threading design rather than a guard. The obvious move - construct the `Mutex`, and
    take the named lock, outside `MutexManagerLocker` - runs straight into the race the comment in
    `AcquireNoWait` says the single lock scope exists to prevent, where another thread registers the
    same name between the `ContainsKey` test and the `Acquire`. Resolving both at once probably
    means separating "reserve the name" from "wait for the lock", so the registry lock is only ever
    held briefly and never across a wait.
  - Held back rather than attempted, because it changes the concurrency contract of a public type.

- **`MutexManager.Acquire(name)` twice on one thread throws a dictionary error.** `Monitor` is
  reentrant, so the named lock is taken again without waiting, and the failure surfaces from
  `Dictionary.Add` inside `Register` as *"An item with the same key has already been added"* - an
  implementation detail, naming neither `name` nor the method the caller called. The XML docs say it
  waits for the name to become available; on one thread it neither waits nor returns.
  - Same shape as the four `NullReferenceException`s and the `ShiftLeft` / `ShiftRight` messages:
    the caller is handed an internal failure rather than a statement about their argument.
  - The first mutex is left intact, so the caller is not left in a broken state - verified, and
    pinned by a test.
  - What it *should* do is the same decision as the item above, and is best taken with it: return
    the existing mutex, throw something that names the problem, or reject reentrancy explicitly.

## Resolved

- **`MutexManager` has a dedicated test file** (3.5):
  `tests/DNX.Extensions.Tests/Threading/MutexManagerTests.cs`, 14 tests covering the registry and
  all three acquisition entry points, where before it was only exercised incidentally through
  `MutexTests`. Writing it is what turned up the two open items above - the deadlock and the
  reentrant-acquire error - neither of which the incidental coverage could have found, because all
  of it ran on one thread.
  - The file says in its own remarks why every test is single-threaded, so the gap is deliberate and
    legible rather than looking like an oversight.

- **`ArrayExtensions.ShiftLeft` / `ShiftRight` now validate `by`** (3.4). Neither used to, so an
  out-of-range value fell through to `Array.Copy` and surfaced as its complaint about parameters the
  caller never passed - and the two methods disagreed on the exception type for the identical
  mistake. Verified against the running code rather than read from the source: `ShiftLeft(-1)` threw
  `ArgumentOutOfRangeException` for `sourceIndex`, while `ShiftRight(-1)` threw `ArgumentException`
  saying *"Source array was not long enough"*, blaming the array for a bad argument.
  - Both now throw `ArgumentOutOfRangeException` naming `by`, from one shared implementation so they
    cannot drift apart again, and the message says which option would accept that value.
  - `NegativeAdjustmentType` and `OverflowWrapType` let a caller opt in: a negative `by` shifts the
    other way, and a `by` beyond the length wraps modulo the number of elements. Both default to
    `Reject`. A `by` of exactly the length is untouched by either - it is already meaningful, and is
    never wrapped.
  - **Kept binary compatible deliberately.** The options are a second overload, with
    `negativeAdjustment` required so it cannot be ambiguous with the original three argument form,
    which is unchanged. Adding optional parameters to the existing methods would have been a
    `MissingMethodException` for every assembly compiled against 3.3, because optional arguments are
    baked into the call site - confirmed by checking the metadata, where the three argument
    signature had disappeared entirely before this was corrected. A reflection test pins both
    overloads.
  - The coverage gap that let this survive is closed: there had been no test for a negative or
    oversized `by` at all. There are now 35 per target framework, including both signs, exact
    multiples of the length, `int.MinValue` (whose magnitude has no `int` representation, so `by` is
    resolved in `long`), the empty array, and an explicit test that the two directions agree.

- **The explicit `Microsoft.SourceLink.GitHub` reference is gone - the SDK provides it**
  (2027-01-01). SourceLink itself stays, and was never the question: it was already configured and
  already working, with `PublishRepositoryUrl`, `EmbedUntrackedSources`, `Deterministic`,
  `ContinuousIntegrationBuild` and `snupkg` all around it. The `PackageReference` pinned at
  `10.0.404` was the redundant part, because the .NET 8 SDK onwards bundles SourceLink.
  - Verified by removing it and rebuilding clean rather than by reading release notes: the
    `.sourcelink.json` is still generated for all three target frameworks in both Debug and
    Release, mapping the repo root to `raw.githubusercontent.com` at the exact commit SHA, and
    `dotnet pack` still produces the `.snupkg`. CI installs `8.0.x` and `10.0.x`, so nothing there
    depended on it either.
  - It was `PrivateAssets="all"`, so it never reached consumers and removing it changes no package
    dependency. What it removes is a pinned version that would rot and one more line for the weekly
    dependency report to carry.
  - Not verified, and worth a check against a real published package: that the `.snupkg` actually
    resolves from a symbol server. Only the generation side was tested here.

- **Stale `src/DNX.Extensions.Generators/`** - 11 build intermediates and an empty `bin`, left over
  from the abandoned `feature/converters-source-generation` branch, with no project file and
  nothing in the solution, the scripts or the docs referring to it. Deleted (2027-01-01). It was
  gitignored, so it had never been committed - this was local clutter only, and a clone would never
  have seen it.

- **The library is annotated for nullable reference types, end to end.** 124 of the 128 `.cs` files
  under `src` declare which arguments and results can be null, with 0 warnings on all three target
  frameworks: 72 hand-written files, all three generation templates, and all 49 generated files. The
  four without `#nullable enable` are the attribute polyfills under `Compatibility`, which declare
  attributes and have nothing to annotate.
  - **`<Nullable>enable</Nullable>` is the project setting, and no hand-written file carries a
    `#nullable` directive.** A new file is therefore annotated by default rather than silently
    unannotated, which is what the per-file route could never guarantee.
    - **The 49 generated files keep their `#nullable enable`, because the compiler requires it.**
      CS8669 - "auto-generated code requires an explicit `#nullable` directive in source" - makes
      the project-level setting not apply to a file Roslyn considers generated, which these are
      both by their `.generated.cs` name and by their `<auto-generated>` header. The directive
      lives in the three templates, so it is three lines rather than 49. Verified after the change
      that regeneration is still byte-identical across all 115 files.
    - `netstandard2.0` is where this was worth doing: enabling it project-wide turned up a genuine
      CS8602 in `StringInterpolation.FilterParameterValues` that three clean solution builds had
      missed, because `dotnet build` had been treating that target as up to date. It needs
      `--no-incremental` to be checked at all.
  - **`DNX.Extensions.Tests` stays `<Nullable>disable</Nullable>` (decided 2027-01-01)** - not as a
    loose end, but because **the test project has to be able to represent every form of caller**,
    and the default form is one built with `<Nullable>disable</Nullable>` that passes null wherever
    it likes. That is the caller
    [the never-null invariant](README.md#this-library-never-throws-nullreferenceexception) exists
    for, so a test passing null to a non-nullable parameter is the case under test rather than a
    defect in the test.
    - Enabling it was tried and measured: **506 warnings per target framework**, dominated by 320
      CS8600 and 204 CS8625 (null assigned to, or passed as, a non-nullable reference) and 240
      CS8604 (possible null argument) - which is simply what that coverage looks like when the
      compiler is asked to object to it.
    - The cost is not the 506 `null!` suffixes; it is what happens *next time*. Someone adding a
      test for a null input would meet a warning and be nudged into narrowing the test to silence
      it, which loses coverage of exactly the inputs this library promises to survive.
    - `DNX.Extensions.Benchmarks` has been `enable` all along and needs nothing: it measures call
      shapes rather than null handling.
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
