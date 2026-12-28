# DNX.Extensions.Validation

Guard-clause helpers for validating method arguments and throwing the appropriate `Argument*`
exception. Every check recovers the offending argument's *name* for you, so callers never have to
pass `nameof(x)` (or a string that can drift out of sync with the real parameter) just to get a
useful exception.

## Two ways to call every check

Each guard comes in two shapes. Prefer the **value** form; the **expression** form predates
`[CallerArgumentExpression]` and is kept for compatibility.

| | Value form (preferred) | Expression form (original) |
| --- | --- | --- |
| Call | `Guard.IsNotNull(value)` | `Guard.IsNotNull(() => value)` |
| Name comes from | `[CallerArgumentExpression]` - the compiler bakes the argument's source text into the call site | `ExpressionExtensions.GetMemberName` - inspects the expression tree at run time |
| Cost per call | None beyond the check itself - sub-nanosecond, no allocation | Allocates and compiles an `Expression<Func<T>>`, then invokes it - roughly 100&nbsp;µs and 4&nbsp;KB, measured |
| Name reported | The full argument expression, e.g. `"order.Quantity"` | The trailing member name only, e.g. `"Quantity"` |
| Overriding the name | Pass `paramName` explicitly | Not supported |

```csharp
using DNX.Extensions.Validation.BuiltInTypes;

void Process(object value)
{
    Guard.IsNotNull(value);
    // ...
}

Process(null);
// throws ArgumentNullException
//   ParamName: "value"
//   Message contains "value must not be null"
```

Both forms throw the same exception type with the same message wording, on every target framework.
The `paramName` argument is always last and always optional - supply it only to override what the
compiler captured, which is what you want when the argument is not a bare name:

```csharp
// Captured expression would be the unhelpful "(object)key"
Guard.IsNotNull((object)key, nameof(key));
```

On `netstandard2.0`, where `CallerArgumentExpressionAttribute` is not in the framework,
`src/DNX.Extensions/Compatibility/CallerArgumentExpressionAttribute.cs` supplies an `internal`
polyfill. The C# compiler matches the attribute by name as it appears on the parameter in
metadata, so consumers of the `netstandard2.0` asset get argument capture too, without the type
leaking into the public API.

## Relationship to the built-in `ArgumentException.ThrowIf*` methods

.NET 8 added `ArgumentNullException.ThrowIfNull`, `ArgumentException.ThrowIfNullOrEmpty` /
`ThrowIfNullOrWhiteSpace` and the `ArgumentOutOfRangeException.ThrowIf*` family (.NET 9 and 10
added nothing further). Where one of those covers your case, prefer it - it is in the framework and
needs no dependency.

From v3.0 the overlapping checks say so themselves: on `net8.0` and later they are `[Obsolete]`, so
calling one produces a build warning naming the framework method to use instead.

**Nothing is being removed.** `netstandard2.0` is still a target and has no framework equivalent for
any of these, so every attribute is applied under `#if NET8_0_OR_GREATER` (see
`src/DNX.Extensions/Obsoletions.cs`) and a `netstandard2.0` consumer gets no warning at all. The
deprecation is advice about which API to reach for on a modern target, not a removal schedule.

Each group carries its own diagnostic id, in the style of the BCL's own `SYSLIB*` deprecations, so
you can silence one group you have decided to go on using without blanket-suppressing `CS0618` and
losing every other obsoletion warning with it:

```xml
<NoWarn>$(NoWarn);DNXE001;DNXE002</NoWarn>
```

or, at a single call site, `#pragma warning disable DNXE001`. The repo's own projects do exactly
that: the library keeps calling its own `Guard` checks deliberately, because one source file has to
compile for `netstandard2.0` as well.

<a id="DNXE001"></a>

### DNXE001 - null, empty and whitespace checks

| Deprecated `Guard` check | Use instead |
| --- | --- |
| `Guard.IsNotNull(x)` | `ArgumentNullException.ThrowIfNull(x)` |
| `Guard.IsNotNullOrEmpty(s)` (the `string` overload) | `ArgumentException.ThrowIfNullOrEmpty(s)` |
| `Guard.IsNotNullOrWhitespace(s)` | `ArgumentException.ThrowIfNullOrWhiteSpace(s)` |

`ParamName` matches in every case, and so does the exception type - except for a `null` string,
where the BCL's `ThrowIfNullOrEmpty` / `ThrowIfNullOrWhiteSpace` throw `ArgumentNullException` and
`Guard` throws `ArgumentException` whichever way the string is empty. A caller catching
`ArgumentException` is unaffected (`ArgumentNullException` derives from it), but one catching - or
asserting on - the exact type will see a different exception after migrating the call. Message
wording differs throughout.

<a id="DNXE002"></a>

### DNXE002 - comparison checks

Mind the polarity: `Guard` names the *required* state, the BCL names the *failure* condition. These
are not drop-in renames of one another.

| Deprecated `Guard` check | Use instead |
| --- | --- |
| `Guard.IsGreaterThan(x, min)` | `ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(x, min)` |
| `Guard.IsGreaterThanOrEqualTo(x, min)` | `ArgumentOutOfRangeException.ThrowIfLessThan(x, min)` |
| `Guard.IsLessThan(x, max)` | `ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(x, max)` |
| `Guard.IsLessThanOrEqualTo(x, max)` | `ArgumentOutOfRangeException.ThrowIfGreaterThan(x, max)` |

Two differences worth knowing before you migrate a call:

- **`Guid` is not deprecated at all.** The BCL's `ThrowIf*` methods order through
  `IComparable<Guid>`, and `Guard` orders through `ToBigInteger()`; those are different orderings,
  so the two are not equivalent and the generated `Guid` overloads are deliberately left without the
  attribute (`#if NET8_0_OR_GREATER && !GuardBuiltInExtensionsGuid` in the template).
- **`float` / `double` disagree over `NaN`.** `Guard` compares with the type's own operators, where
  every comparison against `NaN` is false, so any check involving `NaN` fails. The BCL compares with
  `IComparable<T>`, which sorts `NaN` below every other value - so, for instance,
  `Guard.IsLessThan(double.NaN, 5)` throws where `ThrowIfGreaterThanOrEqual(double.NaN, 5)` does not.

### What `Guard` keeps, with no BCL equivalent

Not deprecated, on any target framework:

- `IsBetween` in all its arities - there is no BCL range check
- `IsTrue` / `IsFalse`
- `IsNotNullOrEmpty` over an `IEnumerable<T>`
- `IsValidEnum` / `IsEnumOneOf`
- every `Guid` comparison, per above
- and across all of these, one consistent message wording on `netstandard2.0`, `net8.0` and `net10.0`

## Guard class - core methods (`Guard.cs`, hand-written)

| Method Name | Value form | Expression form | Description |
| --- | --- | --- | --- |
| IsTrue | val [, paramName] | exp [, val] | Throws `ArgumentOutOfRangeException` unless the value is `true` |
| IsFalse | val [, paramName] | exp [, val] | Mirror of `IsTrue` - throws unless the value is `false` |
| IsNotNull\<T\> | val [, paramName] | exp [, val] | Throws `ArgumentNullException` if the reference-type value is `null`. Deprecated on `net8.0`+ - [DNXE001](#DNXE001) |
| IsNotNullOrEmpty | val [, paramName] (string) | exp [, val] | Throws `ArgumentException` if the string is `null` or empty. Deprecated on `net8.0`+ - [DNXE001](#DNXE001) |
| IsNotNullOrEmpty\<T\> | val [, paramName] (IEnumerable\<T\>) | exp [, val] | Throws `ArgumentException` if the sequence is `null` or has no elements |
| IsNotNullOrWhitespace | val [, paramName] (string) | exp [, val] | Throws `ArgumentException` if the string is `null`, empty, or all whitespace. Deprecated on `net8.0`+ - [DNXE001](#DNXE001) |

The expression form's second overload - `(exp, val)` - takes an already-computed value instead of
re-invoking `exp`, per the source comments "if you are not happy that the expression `exp` will be
invoked more than once by your method". It still compiles `exp` to recover the name; only the value
form avoids that entirely.

## Guard class - enum methods (`GuardEnums.cs`, hand-written)

| Method Name | Value form | Expression form | Description |
| --- | --- | --- | --- |
| IsValidEnum\<T\> | val [, paramName] | exp [, val] | Throws `ArgumentException` if the value is not a defined member of enum `T` |
| IsEnumOneOf\<T\> | val, allowed [, paramName] | exp, val, allowed | Throws `ArgumentException` if the value is not one of `allowed` |
| IsEnumOneOf\<T\> | - | exp, params T[] allowed | As above, with `allowed` as a params array |
| IsEnumOneOf\<T\> | - | exp, IList\<T\> allowed | As above, with `allowed` supplied as a list |

```csharp
private enum Status { Pending, Active, Disabled }

var status = Status.Active;

Guard.IsValidEnum(status);                              // passes
Guard.IsValidEnum((Status)99);                          // throws ArgumentException - 99 is not a member

Guard.IsEnumOneOf(status, [Status.Pending, Status.Active]);    // passes
Guard.IsEnumOneOf(Status.Disabled, [Status.Pending]);          // throws ArgumentException
```

The value form of `IsEnumOneOf` has no `params` overload: a `params` array has to be the last
parameter, which leaves nowhere for the optional captured `paramName`. Pass a collection
expression instead. The expression form keeps its `params` overload.

## Guard{Type} methods (generated, `GuardBuiltInTypes.cs.template`)

`GuardBuiltInTypes.cs.template` is processed by `BuildAll.ps1` (using the type list in
`BuildData.ps1`) to produce one file per type - 16 in total: Byte, SByte, Int16, UInt16, Int32,
UInt32, Int64, UInt64, Float, Double, Decimal, DateTime, DateTimeOffset, TimeSpan, Guid,
BigInteger. Unlike the generated classes in Conversion and Maths, each generated file does not
declare its own class - it declares `public static partial class Guard`, so all 16 generated
files (`GuardByteExtensions.generated.cs`, `GuardInt32Extensions.generated.cs`, etc.) contribute
methods directly to the single `DNX.Extensions.Validation.BuiltInTypes.Guard` class documented
above.

| Method Name | Value form | Expression form | Description |
| --- | --- | --- | --- |
| IsGreaterThan | val, min [, paramName] | exp, min [, val] | Throws `ArgumentOutOfRangeException` unless the value is greater than `min`. Deprecated on `net8.0`+ (except for `Guid`) - [DNXE002](#DNXE002) |
| IsGreaterThanOrEqualTo | val, min [, paramName] | exp, min [, val] | ... unless the value is greater than or equal to `min`. Deprecated on `net8.0`+ (except for `Guid`) - [DNXE002](#DNXE002) |
| IsLessThan | val, max [, paramName] | exp, max [, val] | ... unless the value is less than `max`. Deprecated on `net8.0`+ (except for `Guid`) - [DNXE002](#DNXE002) |
| IsLessThanOrEqualTo | val, max [, paramName] | exp, max [, val] | ... unless the value is less than or equal to `max`. Deprecated on `net8.0`+ (except for `Guid`) - [DNXE002](#DNXE002) |
| IsBetween | val, min, max [, paramName] | exp, min, max | Inclusive bounds check (same semantics as `Maths{Type}Extensions.IsBetween`) |
| IsBetween | val, min, max, boundsType [, paramName] | exp, min, max, boundsType | As above, with explicit `IsBetweenBoundsType` control |
| IsBetween | val, bound1, bound2, allowEitherOrder, boundsType [, paramName] | exp, bound1, bound2, allowEitherOrder, boundsType | Full control - bounds may be given in either order |
| IsBetween | - | exp, val, bound1, bound2, allowEitherOrder, boundsType | As above, using a precomputed value |

```csharp
using DNX.Extensions.Maths;
using DNX.Extensions.Validation.BuiltInTypes;

var score = 7;

Guard.IsGreaterThan(score, 5);                                       // passes (7 > 5)
Guard.IsBetween(score, 5, 10);                                       // passes (inclusive)
Guard.IsBetween(score, 10, 5, true, IsBetweenBoundsType.Inclusive);  // passes - reversed bounds allowed because allowEitherOrder is true

Guard.IsGreaterThan(score, 10);
// throws ArgumentOutOfRangeException
//   ParamName:   "score"
//   ActualValue: 7
//   Message contains "score must be greater than 10"
```

As in Maths, `Guid` has no comparison *operators*, so these comparisons round-trip through
`BigInteger` (`val.ToBigInteger() > min.ToBigInteger()`, etc., behind an
`#if GuardBuiltInExtensionsGuid` in the template); every other type compares natively with its own
operators. Note that this is not the ordering `Guid.CompareTo` gives: `ToBigInteger` reads
`Guid.ToByteArray()` as a little-endian signed integer, so it can even be negative. Which of the two
orderings `Guard` ought to use is an open question - see `To Do.md`.
