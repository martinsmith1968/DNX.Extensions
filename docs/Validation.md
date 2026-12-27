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
added nothing further). Where one of those covers your case and you do not target
`netstandard2.0`, prefer it - it is in the framework and needs no dependency.

What `Guard` still offers that the BCL does not:

- `IsBetween` in all its arities - there is no BCL range check
- `IsTrue` / `IsFalse`
- `IsNotNullOrEmpty` over an `IEnumerable<T>`
- `IsValidEnum` / `IsEnumOneOf`
- a single consistent message wording across `netstandard2.0`, `net8.0` and `net10.0`

Note that the two families name opposite things: `Guard` names the *required* state, the BCL names
the *failure* condition. They are not drop-in renames of one another.

| `Guard` | Equivalent BCL call |
| --- | --- |
| `Guard.IsGreaterThan(x, min)` | `ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(x, min)` |
| `Guard.IsGreaterThanOrEqualTo(x, min)` | `ArgumentOutOfRangeException.ThrowIfLessThan(x, min)` |
| `Guard.IsLessThan(x, max)` | `ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(x, max)` |
| `Guard.IsLessThanOrEqualTo(x, max)` | `ArgumentOutOfRangeException.ThrowIfGreaterThan(x, max)` |
| `Guard.IsNotNull(x)` | `ArgumentNullException.ThrowIfNull(x)` |
| `Guard.IsNotNullOrEmpty(s)` | `ArgumentException.ThrowIfNullOrEmpty(s)` |
| `Guard.IsNotNullOrWhitespace(s)` | `ArgumentException.ThrowIfNullOrWhiteSpace(s)` |

`Guid` is the one case where the two genuinely disagree: `Guard` orders Guids through
`ToBigInteger()`, the BCL's `IComparable<Guid>` uses `Guid.CompareTo`, and those are different
orderings.

## Guard class - core methods (`Guard.cs`, hand-written)

| Method Name | Value form | Expression form | Description |
| --- | --- | --- | --- |
| IsTrue | val [, paramName] | exp [, val] | Throws `ArgumentOutOfRangeException` unless the value is `true` |
| IsFalse | val [, paramName] | exp [, val] | Mirror of `IsTrue` - throws unless the value is `false` |
| IsNotNull\<T\> | val [, paramName] | exp [, val] | Throws `ArgumentNullException` if the reference-type value is `null` |
| IsNotNullOrEmpty | val [, paramName] (string) | exp [, val] | Throws `ArgumentException` if the string is `null` or empty |
| IsNotNullOrEmpty\<T\> | val [, paramName] (IEnumerable\<T\>) | exp [, val] | Throws `ArgumentException` if the sequence is `null` or has no elements |
| IsNotNullOrWhitespace | val [, paramName] (string) | exp [, val] | Throws `ArgumentException` if the string is `null`, empty, or all whitespace |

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
| IsGreaterThan | val, min [, paramName] | exp, min [, val] | Throws `ArgumentOutOfRangeException` unless the value is greater than `min` |
| IsGreaterThanOrEqualTo | val, min [, paramName] | exp, min [, val] | ... unless the value is greater than or equal to `min` |
| IsLessThan | val, max [, paramName] | exp, max [, val] | ... unless the value is less than `max` |
| IsLessThanOrEqualTo | val, max [, paramName] | exp, max [, val] | ... unless the value is less than or equal to `max` |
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

As in Maths, `Guid` has no native ordering, so these comparisons round-trip through `BigInteger`
(`val.ToBigInteger() > min.ToBigInteger()`, etc., behind an `#if GuardBuiltInExtensionsGuid` in
the template); every other type compares natively with its own operators.
