# Changelog

Notable changes per release. Versions are published as `<major>.<minor>.<yyddd>.<run><attempt>`, so
every build of `main` produces a package - this file records the changes worth knowing about rather
than every published version.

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
