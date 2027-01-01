# DNX.Extensions.Arrays

Extension methods for working with `Array` instances in general, and `byte[]` in particular.

## ArrayExtensions

Extend any `Array` (and, for the generic methods, specifically `T[]`).

| Method Name | Parameters | Description |
| --- | --- | --- |
| IsNullOrEmpty | | `true` if the array is null or has zero elements; otherwise `false` |
| PadLeft\<T\> | length | Returns a new `T[]` of size `length`, padding with `default(T)` on the left if `length` is greater than the input length, or keeping only the right-most `length` elements if `length` is smaller. Throws `ArgumentNullException` (`input`) if the array is null |
| ShiftLeft\<T\> | by (default 1), fillValue (default `default(T)`) | Returns a new array the same size as the input, with every element moved `by` positions to the left; the vacated slots on the right are filled with `fillValue`. Returns an empty array (not null) if the input is null or empty. Throws `ArgumentOutOfRangeException` (`by`) if `by` is negative or beyond the length |
| ShiftLeft\<T\> | by, fillValue, negativeAdjustment, overflowWrap (default `Reject`) | As above, but chooses what happens when `by` falls outside the array - see [Shifting outside the array](#shifting-outside-the-array) |
| ShiftRight\<T\> | by (default 1), fillValue (default `default(T)`) | Returns a new array the same size as the input, with every element moved `by` positions to the right; the vacated slots on the left are filled with `fillValue`. Returns an empty array (not null) if the input is null or empty. Throws `ArgumentOutOfRangeException` (`by`) if `by` is negative or beyond the length |
| ShiftRight\<T\> | by, fillValue, negativeAdjustment, overflowWrap (default `Reject`) | As above, but chooses what happens when `by` falls outside the array - see [Shifting outside the array](#shifting-outside-the-array) |
| Reduce\<T\> | targetSize, `Func<T, T, T>` method | If the array already has `targetSize` or fewer elements, returns it unchanged. Otherwise, wraps the array around a buffer of `targetSize` slots: the first `targetSize` elements seed the buffer, and every later element at index `i` is combined into slot `i % targetSize` using `method(bufferValue, nextValue)`. Throws `ArgumentNullException` (`inputArray`) if the array is null |

Examples:

```csharp
// PadLeft
var values = new[] { "1", "2", "3", "4", "5", "6" };
var padded = values.PadLeft(8);     // [null, null, "1", "2", "3", "4", "5", "6"]
var trimmed = values.PadLeft(4);    // ["3", "4", "5", "6"]

// ShiftLeft / ShiftRight
var left = values.ShiftLeft(by: 3);              // ["4", "5", "6", null, null, null]
var right = values.ShiftRight(by: 2, fillValue: "0"); // ["0", "0", "1", "2", "3", "4"]

// Reduce - XOr's each wrapped-around value into its target slot
var bytes = new byte[] { 1, 2, 3, 4, 5, 6 };
byte XOr(byte a, byte b) => (byte)(a ^ b);

var reduced = bytes.Reduce(3, XOr);
// reduced[0] = 1 ^ 4 = 5
// reduced[1] = 2 ^ 5 = 7
// reduced[2] = 3 ^ 6 = 5
// reduced = [5, 7, 5]
```

### Shifting outside the array

By default a `by` that falls outside the array is an error: negative, or greater than the number of
elements. Both directions throw `ArgumentOutOfRangeException` naming `by`, and the message says
which option would accept it instead.

A `by` of exactly the length is *not* outside the array - every element leaves and every slot takes
the fill value - so it is always valid.

| Option | Value | Effect |
| --- | --- | --- |
| `NegativeAdjustmentType` | `Reject` (default) | A negative `by` throws |
| | `Allow` | A negative `by` shifts the other way instead, by its magnitude |
| `OverflowWrapType` | `Reject` (default) | A `by` beyond the length throws |
| | `Allow` | A `by` beyond the length wraps, modulo the number of elements |

```csharp
var values = new[] { "1", "2", "3" };

// Rejected by default
values.ShiftLeft(by: -1);   // ArgumentOutOfRangeException (by)
values.ShiftLeft(by: 4);    // ArgumentOutOfRangeException (by)

// Negative shifts the other way
values.ShiftLeft(by: -1, fillValue: "0", negativeAdjustment: NegativeAdjustmentType.Allow);
// ["0", "1", "2"] - the same as values.ShiftRight(by: 1, fillValue: "0")

// Beyond the length wraps around it
values.ShiftLeft(by: 4, fillValue: "0",
    negativeAdjustment: NegativeAdjustmentType.Reject,
    overflowWrap: OverflowWrapType.Allow);
// ["2", "3", "0"] - 4 % 3 == 1, so a shift of one

// A by of exactly the length is always valid, and is never wrapped
values.ShiftLeft(by: 3, fillValue: "0");   // ["0", "0", "0"]
```

Two consequences of modulo worth knowing:

- At an exact multiple the wrap lands on zero, so on a three element array a `by` of 6 returns the
  array unchanged, while a `by` of 3 fills every slot.
- A negative `by` beyond the length needs *both* options - `Allow` on the negative only gets it as
  far as the overflow check, which then rejects it.

The options live on a second overload in which `negativeAdjustment` is required, so it cannot be
ambiguous with the three argument form. That form is kept so assemblies compiled against 3.3 and
earlier keep binding to it - which does mean `by` and `fillValue` have to be passed explicitly to
reach either option.

An empty array has no length to validate `by` against, so no `by` is an error for one - every call
returns an empty array, as a null input does.

## ByteArrayExtensions

Extend `byte[]`.

| Method Name | Parameters | Description |
| --- | --- | --- |
| GetAsciiString | | Converts the byte array into an ASCII string via `Encoding.ASCII.GetString`. Returns `null` if the array is null |
| ToHexString | format (default `"X2"`) | Converts the byte array into a hex string, formatting each byte with the supplied numeric format string. Returns `null` if the array is null |

Examples:

```csharp
byte[] bytes = [65, 66, 67, 68, 69, 70];

var ascii = bytes.GetAsciiString();   // "ABCDEF"

byte[] numbers = [1, 2, 3, 4, 5, 6];

var hex = numbers.ToHexString();      // "010203040506"
```
