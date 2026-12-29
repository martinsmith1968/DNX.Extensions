# DNX.Extensions.DateTimes

Extension methods and helpers for working with `DateTime` values.

## DateTimeExtensions

| Constant | Value | Description |
| --- | --- | --- |
| CalendarMinValue | `new DateTime(1953, 1, 1)` | A practical "minimum" calendar date, for use as a sentinel bound in date-range logic |
| CalendarMaxValue | `new DateTime(9998, 12, 31)` | A practical "maximum" calendar date, for use as a sentinel bound in date-range logic |

| Method Name | Parameters | Description |
| --- | --- | --- |
| ParseDateAsUtc | | Parses the string with `DateTime.Parse` (current culture) and marks the result as `DateTimeKind.Utc`. This does **not** convert the value from local time to UTC - it reinterprets the same year/month/day/hour/etc. values as if they were already UTC |
| ParseDateAsUtc | `IFormatProvider` formatProvider | As above, parsing with the supplied format provider |
| ParseDateAsUtc | `DateTime` defaultDateTime | As the first overload, but returns `defaultDateTime` (with its `Kind` forced to `Utc`) instead of throwing if parsing fails |
| ParseDateAsUtc | `IFormatProvider` formatProvider, `DateTime` defaultDateTime | Combines the two overloads above - parses with a format provider, falling back to `defaultDateTime` on failure |
| MinOf (static) | `params DateTime[]` values | Returns the earliest of the supplied dates, or `DateTime.MinValue` if none are supplied |
| MaxOf (static) | `params DateTime[]` values | Returns the latest of the supplied dates, or `DateTime.MaxValue` if none are supplied |
| GetMonthsSpan | `DateTime` other | Returns the (inclusive) number of calendar months between this date and `other`, regardless of which one is earlier |
| GetQuarter | | Returns the calendar quarter (1-4) that the date's month falls in |
| SetYear | year, dayOverflow (default `Constrain`) | Returns a new `DateTime` with the year changed, keeping month/day/time-of-day/`Kind` the same. Only 29 February can overflow, moving into a non-leap year |
| SetMonth | month, dayOverflow (default `Constrain`) | Returns a new `DateTime` with the month changed, keeping year/day/time-of-day/`Kind` the same. Overflows when the resulting month is shorter than the current day |
| SetDay | day, dayOverflow (default `Constrain`) | Returns a new `DateTime` with the day changed, keeping month/year/time-of-day/`Kind` the same. Overflows when the month has fewer days than requested. Reducing the day can never overflow |
| ResetHours / ResetMinutes / ResetSeconds / ResetMilliseconds | | Returns a new `DateTime` with that one component zeroed out, leaving everything else unchanged |
| SetHours / SetMinutes / SetSeconds | hours / minutes / seconds | Resets that component to zero, then adds the supplied value - equivalent to replacing it outright under normal (non-rollover) values |
| SetMilliseconds | milliseconds (`double`) | Resets the milliseconds to zero, then adds the supplied value. A `DateTime`'s precision means this is only meaningful for values up to 999 |

### Day overflow

`SetYear`, `SetMonth` and `SetDay` all have to answer the same question: what should happen when the
day being asked for does not exist in the month the change lands in - 31 April, or 29 February in a
non-leap year? `DayOverflowType` is how you answer it, and it is the last parameter of all three.

| Value | Behaviour |
| --- | --- |
| `Constrain` | Clamp to the last day of the resulting month, keeping the result inside it. **The default** |
| `OverflowFull` | Roll into the following month by however many days fell outside the resulting month |
| `OverflowMinimal` | Roll into the following month by as few days as possible, landing on its first day |

Side by side, across the cases that matter. Overshoot is how far past the end of the resulting
month the requested day falls; where it is zero the day fits and all three agree.

| Call | Overshoot | `Constrain` | `OverflowFull` | `OverflowMinimal` |
| --- | ---: | --- | --- | --- |
| `2026-03-31.SetMonth(2)` | 3 | `2026-02-28` | `2026-03-03` | `2026-03-01` |
| `2026-07-31.SetMonth(6)` | 1 | `2026-06-30` | `2026-07-01` | `2026-07-01` |
| `2026-03-31.SetMonth(5)` | 0 | `2026-05-31` | `2026-05-31` | `2026-05-31` |
| `2026-04-15.SetDay(31)` | 1 | `2026-04-30` | `2026-05-01` | `2026-05-01` |
| `2026-04-15.SetDay(35)` | 5 | `2026-04-30` | `2026-05-05` | `2026-05-01` |
| `2026-04-15.SetDay(1)` | 0 | `2026-04-01` | `2026-04-01` | `2026-04-01` |
| `2026-12-31.SetDay(40)` | 9 | `2026-12-31` | `2027-01-09` | `2027-01-01` |
| `2024-02-29.SetYear(2025)` | 1 | `2025-02-28` | `2025-03-01` | `2025-03-01` |
| `2024-02-29.SetYear(2028)` | 0 | `2028-02-29` | `2028-02-29` | `2028-02-29` |

Every row there is a test case in `DateTimeExtensionsDayOverflowTests`, which states all three
results for each scenario for the same reason this table does.

Four things are worth knowing before choosing:

1. **It only applies when the day does not fit.** `31 March` set to May lands on `31 May` under every
   policy, because May has 31 days. Most calls never touch the overflow path at all.
2. **`OverflowFull` and `OverflowMinimal` agree whenever the overshoot is one day**, which is the
   common case - month lengths differ by one far more often than by three. `31 April` becomes
   `1 May` either way. They part company only on bigger overshoots, like February.
3. **Overflow always rolls *forward*, whichever way the adjustment goes.** Reducing the month can
   therefore hand back a date in the month you started from: `31 March` set to February with
   `OverflowFull` gives `3 March`, and `31 July` set to June gives `1 July`. If the resulting month
   matters more than the day, use `Constrain` - it is the only policy that guarantees the month you
   asked for.
4. **Only 29 February can overflow a year change**, since every other day-of-month exists in every
   year. `SetYear` is therefore unaffected by the policy except for that one date.

Out-of-range arguments are rejected by `DateTime` itself and throw `ArgumentOutOfRangeException` -
a day below 1, a month outside 1-12, a year outside the calendar, or an overflow that would run past
`DateTime.MaxValue`.

Examples:

```csharp
// ParseDateAsUtc - the wall-clock values are kept, only Kind changes
var parsed = "2023-05-15 14:30:00".ParseDateAsUtc();
// parsed.Kind = DateTimeKind.Utc, parsed = 2023-05-15 14:30:00

var fallback = "not a date".ParseDateAsUtc(new DateTime(2000, 1, 1));
// fallback = 2000-01-01, Kind = Utc

// MinOf / MaxOf
var earliest = DateTimeExtensions.MinOf(
    new DateTime(2023, 5, 15),
    new DateTime(2023, 1, 1));
// earliest = 2023-01-01

// GetMonthsSpan
var span = new DateTime(2000, 1, 1).GetMonthsSpan(new DateTime(2000, 12, 31)); // 12

// GetQuarter
var quarter = new DateTime(2023, 8, 1).GetQuarter(); // 3

// SetMonth constrains by default, rather than rolling over
var result = new DateTime(2026, 3, 31).SetMonth(2);
// result = 2026-02-28

// ... or roll over, by the full overshoot or by a single day
var full = new DateTime(2026, 3, 31).SetMonth(2, DayOverflowType.OverflowFull);
// full = 2026-03-03 - three days past the 28th, so back into March

var minimal = new DateTime(2026, 3, 31).SetMonth(2, DayOverflowType.OverflowMinimal);
// minimal = 2026-03-01 - the first day of the following month, whatever the overshoot

// SetDay constrains to the length of the month it is already in
var clamped = new DateTime(2026, 4, 15).SetDay(31);
// clamped = 2026-04-30 - April only has 30 days

// Only 29 February can overflow a year change
var leap = new DateTime(2024, 2, 29).SetYear(2025);
// leap = 2025-02-28

// ResetHours / SetHours
var dateTime = new DateTime(2023, 5, 15, 8, 30, 0);
var midnight = dateTime.ResetHours(); // 2023-05-15 00:30:00
var evening = dateTime.SetHours(20);  // 2023-05-15 20:30:00
```
