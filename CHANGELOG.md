# Changelog

Notable changes per release. Versions are published as `<major>.<minor>.<yyddd>.<run><attempt>`, so
every build of `main` produces a package - this file records the changes worth knowing about rather
than every published version.

## 3.5

### Fixed

- **`MutexManager` deadlocked under the contention it exists to manage.** `Acquire` held the
  manager's registry lock for the whole of its body, and constructing the `Mutex` blocks inside that
  scope on `Monitor.Enter` - so a thread waiting for a held name was holding the registry lock while
  it waited, and the owner's `Dispose` needs that same lock to deregister. Neither side could move,
  and both threads wedged for the life of the process. **`Acquire` was effectively unusable across
  threads**, which is the only situation a named mutex manager is for.
  - `Acquire` no longer takes the registry lock at all. Every path now takes the named lock first
    and the registry lock second, and only ever briefly - never across a wait.
  - `AcquireNoWait` now asks `Monitor.TryEnter` rather than looking in the registry. The old lookup
    was racy in its own right: a mutex takes its lock before it registers, so a name could be held
    without yet appearing, and the lookup had to be held across the wait it was trying to avoid.
  - Covered by cross-thread tests that could not be written before, including one that counts
    concurrent occupancy across eight threads. Every wait in them is bounded and asserted on, so a
    regression fails the run rather than hanging it.
  - Both defects were found by giving `MutexManager` a dedicated test file, where it had only been
    exercised incidentally through `MutexTests` before. Neither was reachable by that earlier
    coverage, because all of it ran on a single thread.
- **Reacquiring a name on the thread already holding it reported a dictionary error.** `Monitor` is
  reentrant, so the lock was handed straight back and the failure surfaced from `Dictionary.Add` as
  *"An item with the same key has already been added"* - naming neither the mutex nor the method
  called. `Acquire` now throws `InvalidOperationException` naming the mutex, the holding thread and
  what to do instead; `AcquireNoWait` returns `null`, since the name genuinely cannot be taken.
  Waiting was never an option: a thread cannot be given a lock it already holds, so it would wait
  for ever.

### Notes for consumers

**`Mutex` must be disposed on the thread that acquired it.** This was always true -
`Monitor.Exit` throws `SynchronizationLockException` from any other thread - but it was not
written down, and is now in [docs/Threading.md](docs/Threading.md#mutexes). It was found by writing
a test that disposed from a different thread.

**`CanAcquire` is documented as advisory.** It always was in effect: the answer can be stale before
the caller reads it, and a name can be held without yet appearing in `Mutexes`. Behaviour is
unchanged - use `AcquireNoWait` to test and take in one step.

**The exception for reacquiring on one thread changed type**, from `ArgumentException` (raised by
`Dictionary.Add`) to `InvalidOperationException`. Code that caught the former - rather than relying
on the deadlock or the dictionary message - would stop catching it. No other behaviour changed for
any caller that was not already deadlocking.

## 3.4

### Fixed

**`ShiftLeft` and `ShiftRight` disagreed with each other about a bad `by`, and neither named it.**
Neither validated `by` before handing it to `Array.Copy`, so the caller got that method's complaint
about parameters they never passed:

- `ShiftLeft(by: -1)` threw `ArgumentOutOfRangeException` for `sourceIndex`
- `ShiftRight(by: -1)` threw `ArgumentException` claiming *"Source array was not long enough"* -
  blaming the array for what was wrong with the argument
- `by` beyond the length threw `ArgumentOutOfRangeException` reporting a negative `length`

Both now throw `ArgumentOutOfRangeException` naming `by`, with the same message for the same
mistake, and the message says which option accepts that value instead. The two directions share one
implementation, so they cannot drift apart again.

An empty array now returns an empty array for any `by`, as a null input already did; it used to
throw for any `by` above zero.

### Added

- **`NegativeAdjustmentType` and `OverflowWrapType` let a caller opt into the values that are
  otherwise rejected.**
  - `NegativeAdjustmentType.Allow` shifts the other way instead, so `ShiftLeft(by: -2)` behaves as
    `ShiftRight(by: 2)`.
  - `OverflowWrapType.Allow` wraps `by` modulo the number of elements.
  - Both default to `Reject`, which is the behaviour described under Fixed. A `by` of exactly the
    length is not affected by either: every element leaves and every slot takes the fill value,
    which is already meaningful, so it is never wrapped.
  - See [docs/Arrays.md](docs/Arrays.md#shifting-outside-the-array) for the combinations, including
    the two consequences of modulo and why a negative `by` beyond the length needs both options.

### Notes for consumers

**Nothing is binary breaking.** The options are a second overload; the original three argument
`ShiftLeft(T[], int, T)` and `ShiftRight(T[], int, T)` are unchanged, so an assembly compiled
against 3.3 keeps binding to them without recompiling. Adding the parameters to the existing methods
instead would have been a `MissingMethodException` for every such caller, because optional arguments
are baked into the call site. A test pins both overloads by reflection.

`negativeAdjustment` is required on that second overload rather than optional, so the two cannot be
ambiguous. The cost is that `by` and `fillValue` have to be passed explicitly to reach either
option.

**The exception type changes for one input.** `ShiftRight(by: -1)` threw `ArgumentException` and now
throws `ArgumentOutOfRangeException`. Code catching the former specifically - rather than
`ArgumentException`, which the latter derives from - would stop catching it.

## 3.3

### Fixed

Four `NullReferenceException`s, all found by annotating the library for nullable reference types,
and all pinned by a regression test. Each was the same shape: a null test present on one code path
and missing on another.

- **`IsValidNumber()` threw for any non-empty text** in a process that had not set
  `CultureInfo.DefaultThreadCurrentCulture` - which is every process by default, since that property
  starts out null. **The parameterless overload was unusable as shipped.** It now falls back to
  `CultureInfo.CurrentCulture`, which is what `DefaultThreadCurrentCulture` is an override *of*;
  passing a null `CultureInfo` explicitly is covered by the same fallback.
  - It survived this long because the test masked it: `Test_IsValidNumber_default_culture` set the
    property before every call, so the one state it was named for was never exercised.
- **`ProducerConsumerQueue.Dispose()` threw when called twice**, so a `using` block plus an explicit
  `Dispose()` was enough to hit it - a breach of the `IDisposable` contract as much as of the
  never-null rule. `Dispose` is now idempotent via the standard disposed flag.
- **`ReflectionExtensions.GetNestedPropertyValueByName` threw for a nested path through a null or
  absent link** - `outer.GetNestedPropertyValueByName("Child.Name")` with `Child` null. It now
  returns `null`, matching its sibling `GetPropertyInfoByName`, which always did.
- **`EnumerableExtensions.GetAt` threw for a negative index on a null list**, while returning `null`
  for index `0` on that same list. The null test is hoisted above the negative-index branch that
  dereferenced the list.

### Added

- **Nullable reference type annotations across the library.** Every hand-written and generated
  source file now declares which of its arguments and results can be null, and what the guard
  clauses promise. `Guard`'s null checks carry `[NotNull]`, so
  `Guard.IsNotNull(value)` clears the compiler's null state for `value` at the call site - no
  redundant check and no `!` afterwards.
  - `netstandard2.0` consumers are included: `NotNullAttribute`, `NotNullWhenAttribute` and
    `NotNullIfNotNullAttribute` are polyfilled the same way `CallerArgumentExpressionAttribute`
    already was.
  - The rule the annotations follow is now written down in
    [README.md](README.md#this-library-never-throws-nullreferenceexception): **the library never
    throws `NullReferenceException`.** A nullable parameter is one the code checks; a non-nullable
    reference parameter leaves null as the caller's risk.
  - `DictionaryExtensions` gains a `where TK : notnull` constraint on the methods that build a
    `Dictionary<TK, TV>` - see "Notes for consumers". `RegexStringExtensions` and
    `Strings/Interpolation` were blocked behind that and are annotated with it.
  - `<Nullable>enable</Nullable>` is the project setting rather than a `#nullable` directive per
    file, so a file added from here on is annotated by default. The generated files keep an
    explicit directive because the compiler requires one in auto-generated code (CS8669).

### Notes for consumers

**Nothing is removed, renamed or re-typed, and nothing is binary breaking.** `string?` and `string`
are the same IL signature, so an assembly compiled against 3.2 keeps working against 3.3 without
recompiling.

If you build with `<Nullable>disable</Nullable>` - the default - **you will see no change at all**,
verified against a consumer that passes nulls throughout.

If you build with `<Nullable>enable</Nullable>`, you may see new warnings where the annotations now
describe nulls your code was not accounting for. They are warnings, not errors, unless you also use
`TreatWarningsAsErrors`. The five worth knowing about:

- **Results that can be absent are now `string?`, `T?` and so on** - `Before`, `After`, `Left`,
  `Truncate`, `GetAt`, `GetDescription` and the rest. Assigning one to a non-nullable local warns;
  add the `?`.
- **`ProducerConsumerQueue.ProcessItem(T item)` is now `ProcessItem(T? item)`**, because the queue
  uses a null item as its consumer exit signal. It is abstract, so every subclass overrides it, and
  every override will warn `CS8765` until its parameter takes the `?` too.
- **`DictionaryExtensions.GetValue`, `SetValue`, `MergeWith`, `MergeAll`, `MergeUnique`,
  `MergeFirst` and `MergeLast` now constrain `where TK : notnull`**, because each of them builds or
  reads a `Dictionary<TK, TV>`, which requires it. Any concrete key type you already pass satisfies
  it; instantiating with `string?`, or calling from your own generic method with an unconstrained
  `TK`, warns `CS8714`. The constraint only states what was already true - a `Dictionary` throws
  `ArgumentNullException` for a null key at run time regardless.
- **The regex parsers return nullable *values***: `ParseToKeyValuePair` is now
  `KeyValuePair<string, string?>`, `ParseToDictionary` / `ParseFirstMatchToDictionary` return
  `Dictionary<string, string?>` and `ParseToDictionaryList` a list of them. A capture group that did
  not participate in the match has no value. The keys are group names and stay non-null.
- **The dictionary-shaped reflection APIs return `IDictionary<string, object?>`** - a property value
  really can be null, and `AsDictionary` stores it. `var` callers and the
  `AsDictionary` -> `AsInstance` / `PopulateFrom` round-trip are unaffected. Declaring the variable
  explicitly as `IDictionary<string, object>`, or hand-building a `Dictionary<string, object>` to
  pass in, warns `CS8619` / `CS8620`; add the `?` to your own generic argument.
  `IDictionary<TKey, TValue>` is invariant, so this cannot be smoothed over by the library - whichever
  annotation it picks, one call style has to adapt.

## 3.2

### Added

- **`DayOverflowType`**, the last parameter of `SetYear`, `SetMonth` and `SetDay`, controls what
  happens when the requested day does not exist in the month the change lands in - 31 April, or
  29 February in a non-leap year.
  - `Constrain` (the default, and the only behaviour available before) clamps to the last day of the
    resulting month.
  - `OverflowFull` rolls into the following month by however many days fell outside it.
  - `OverflowMinimal` rolls into the following month by as few days as possible, landing on its
    first day.
  - Taking 31 March 2026 into February, an overshoot of three days: `Constrain` gives 28 February,
    `OverflowFull` gives 3 March, `OverflowMinimal` gives 1 March. See
    [docs/DateTimes.md](docs/DateTimes.md), which spells out when the policies agree, and the fact
    that overflow always rolls *forward* even when the adjustment itself goes backwards.

### Breaking

- **The boolean parameters on `SetMonth` and `SetDay` are gone**, replaced by `DayOverflowType`.
  `maintainYear`, `maintainDay` and `maintainMonth` no longer exist.
  - *Source and binary breaking*, though only for callers who passed them. They had **no callers and
    no tests anywhere in this repository**, which is how the defect below survived.
  - `SetMonth(month, maintainDay: false)` set the day to the 1st of the target month; it has no
    direct equivalent, because that is a choice of day rather than an overflow policy. Use
    `.SetMonth(month).SetDay(1)`.
  - `SetDay(day, maintainMonth: false)` rolled over, and is now `OverflowFull`.

### Fixed

- **`SetDay` could return a date nine months in the past.** With `maintainMonth: false` and
  `maintainYear: true`, 31 December 2026 set to day 32 rolled forward into January 2027 and then had
  its year forced back to 2026, landing on 1 January 2026. The combination cannot be expressed any
  more, so the defect is gone by construction.

### Deprecated

- **`Guard`'s expression overloads are `[Obsolete]`**, as **DNXE003**, in favour of the value form
  that takes the argument directly. All 89 of them - 25 hand-written, plus four `IsBetween` overloads
  for each of the 16 built-in types.
  - **On every target framework**, unlike DNXE001 / DNXE002. Those are about the *check* being in the
    BCL from .NET 8; this is about the *call shape*, and the value form supersedes the expression
    form on `netstandard2.0` just as it does on `net10.0`.
  - The cost is the reason: the single-argument overloads call `exp.Compile()` on every call with no
    caching, measured at ~104,000 ns and ~4,351 B per guard clause against sub-nanosecond and zero
    allocation for the value form. The `(exp, val)` overloads do not compile the expression, so they
    carry a different message saying so, but the caller still allocates the tree.
  - **Nothing is removed.** `Guard.IsNotNull(() => value)` still compiles and still behaves
    identically; it warns.
  - The two deprecations are deliberately **not stacked** - `[Obsolete]` is not `AllowMultiple`, and
    the migration is a ladder. An expression overload of a BCL-covered check carries DNXE003 only, so
    `Guard.IsNotNull(() => x)` points at `Guard.IsNotNull(x)`, which on `net8.0`+ then points at
    `ArgumentNullException.ThrowIfNull`.
  - **`netstandard2.0` reports this as `CS0618`, not `DNXE003`.** Its `ObsoleteAttribute` predates
    `DiagnosticId` and `UrlFormat` (added in .NET 5), so the attribute takes its plain form there -
    same deprecation, same message, no id to suppress by. Suppress `CS0618` on that target if you
    mean to keep the expression form.
  - Migrating changes the reported `ParamName`, for the better:
    `Guard.IsNotNull(() => order.Quantity)` reports `"Quantity"`, where
    `Guard.IsNotNull(order.Quantity)` reports the whole argument expression, `"order.Quantity"`.
  - Every expression overload also carries the measured cost in its own XML docs now, rather than
    relying on the class-level `<remarks>` on `Guard`.
  - See [docs/Validation.md](docs/Validation.md#DNXE003).

## 3.1

### Breaking

- **`Guard`'s four comparison checks are now a single generic method each**, constrained to
  `where T : struct, IComparable<T>`, replacing 192 generated per-type methods with 12.
  - *Binary breaking.* An assembly compiled against 3.0.x that calls, say,
    `Guard.IsGreaterThan(Int32, Int32, String)` will throw `MissingMethodException` until it is
    recompiled. Recompiling is enough; no source change is needed in almost every case.
  - *Source breaking, narrowly.* A call passing two **variables** of types where neither converts
    implicitly to the other no longer compiles - in practice the signed/unsigned pairs, such as
    `Guard.IsGreaterThan(someUint, someInt)`, which previously resolved to the `(long, long)`
    overload. Cast one argument. Calls mixing a variable with an integer literal are unaffected, as
    are `long`/`uint`, `double`/`float`, `decimal`/`int` and `double`/`long`.
- **`float` and `double` comparisons changed for `NaN`.** The checks now compare with `CompareTo`
  rather than the type's own operators, and `CompareTo` sorts `NaN` below every other value where the
  operators return false for every comparison involving it. So `Guard.IsLessThan(double.NaN, 5)` used
  to throw and no longer does. This is a *silent* change - it produces no compiler diagnostic - but it
  brings `Guard` into line with `ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual`, which behaves
  the same way.

### Changed

- `Guard`'s public surface drops from 329 methods to 149. `IsBetween` is unaffected and remains
  generated per type.

### Fixed

- Several `DateTime` setter tests asserted an unclamped day against a randomly chosen month, year or
  day, contradicting the clamping those methods document and perform. They failed intermittently on
  the 29th to 31st of a month. Test-only; no library behaviour changed.

## 3.0

### Breaking

- **`Guid` ordering changed** in `Guard` and `Maths`. Both now order Guids through
  `IComparable<Guid>` - the ordering `OrderBy`, `Array.Sort` and `SortedSet<Guid>` give - rather than
  by converting through `ToBigInteger()`, which read `Guid.ToByteArray()` as a *signed* little-endian
  integer. A Guid whose final byte had its high bit set therefore sorted below `Guid.Empty`, so
  `Guard.IsGreaterThan(someGuid, Guid.Empty)` threw for roughly half of all values from
  `Guid.NewGuid()`. `ToBigInteger()` and `ToGuid()` are unchanged and still round-trip; they are
  simply no longer used for ordering.

### Deprecated

- The `Guard` checks the framework now covers are marked `[Obsolete]` on `net8.0` and later, under
  two suppressible diagnostic ids. **Nothing is removed** - `netstandard2.0` has no replacement for
  any of them, so the attributes are applied only where one exists.
  - `DNXE001` - `IsNotNull`, `IsNotNullOrEmpty(string)`, `IsNotNullOrWhitespace`
  - `DNXE002` - the four comparison checks
  - Suppress a group with `<NoWarn>DNXE001</NoWarn>` rather than blanket-suppressing `CS0618`. See
    [docs/Validation.md](docs/Validation.md) for the mapping to each framework method, including the
    polarity flip: `Guard` names the required state, the BCL names the failure condition.

### Changed

- Multi-targets `netstandard2.0`, `net8.0` and `net10.0`.
- Every check gained a value overload that captures the argument name with
  `[CallerArgumentExpression]` instead of compiling an `Expression<Func<T>>`. The expression
  overloads remain, but cost roughly 100&nbsp;µs and 4&nbsp;KB per call, against sub-nanosecond and
  no allocation for the value form.
- Ships a symbols package (`.snupkg`).
