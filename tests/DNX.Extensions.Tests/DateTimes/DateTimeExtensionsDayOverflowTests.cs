using DNX.Extensions.DateTimes;
using Shouldly;
using Xunit;

namespace DNX.Extensions.Tests.DateTimes;

/// <summary>
/// Documents <see cref="DayOverflowType"/> across the three date setters, for consumers as much as
/// for regression cover.
/// </summary>
/// <remarks>
/// <para>
/// The policy only applies when the requested day falls beyond the end of the resulting month. Every
/// case below states the overshoot it exercises, and cases that fit are included deliberately, to
/// show that all three policies agree on them.
/// </para>
/// <para>
/// Overflow always rolls <em>forward</em> in the calendar, whichever direction the adjustment itself
/// goes. Reducing the month can therefore hand back a date in the month you started from - see the
/// Surprises class below.
/// </para>
/// <para>
/// 2026 is not a leap year, so February has 28 days; 2024 and 2028 are. April, June, September and
/// November have 30 days.
/// </para>
/// </remarks>
public class DateTimeExtensionsDayOverflowTests
{
    private static readonly DateTime March31 = new(2026, 03, 31, 14, 30, 45, 123, DateTimeKind.Utc);
    private static readonly DateTime April15 = new(2026, 04, 15, 09, 05, 00, 000, DateTimeKind.Utc);
    private static readonly DateTime July31 = new(2026, 07, 31, 08, 00, 00, 000, DateTimeKind.Utc);
    private static readonly DateTime December31 = new(2026, 12, 31, 23, 59, 59, 999, DateTimeKind.Utc);
    private static readonly DateTime LeapDay = new(2024, 02, 29, 12, 00, 00, 000, DateTimeKind.Utc);

    public class SetDay_Tests : DateTimeExtensionsDayOverflowTests
    {
        public static TheoryData<DateTime, int, DayOverflowType, DateTime> Data() => new()
        {
            // --- increasing the day, and it fits: no policy applies ---
            { April15, 20, DayOverflowType.Constrain,       new DateTime(2026, 04, 20, 09, 05, 00) },
            { April15, 20, DayOverflowType.OverflowFull,    new DateTime(2026, 04, 20, 09, 05, 00) },
            { April15, 20, DayOverflowType.OverflowMinimal, new DateTime(2026, 04, 20, 09, 05, 00) },

            // --- one day past the end of April, which has 30 ---
            { April15, 31, DayOverflowType.Constrain,       new DateTime(2026, 04, 30, 09, 05, 00) },
            { April15, 31, DayOverflowType.OverflowFull,    new DateTime(2026, 05, 01, 09, 05, 00) },
            { April15, 31, DayOverflowType.OverflowMinimal, new DateTime(2026, 05, 01, 09, 05, 00) },

            // --- five past the end: Full and Minimal finally differ ---
            { April15, 35, DayOverflowType.Constrain,       new DateTime(2026, 04, 30, 09, 05, 00) },
            { April15, 35, DayOverflowType.OverflowFull,    new DateTime(2026, 05, 05, 09, 05, 00) },
            { April15, 35, DayOverflowType.OverflowMinimal, new DateTime(2026, 05, 01, 09, 05, 00) },

            // --- decreasing the day: always fits, so the policy is irrelevant ---
            { April15, 01, DayOverflowType.Constrain,       new DateTime(2026, 04, 01, 09, 05, 00) },
            { April15, 01, DayOverflowType.OverflowFull,    new DateTime(2026, 04, 01, 09, 05, 00) },
            { April15, 01, DayOverflowType.OverflowMinimal, new DateTime(2026, 04, 01, 09, 05, 00) },
            { March31, 05, DayOverflowType.OverflowFull,    new DateTime(2026, 03, 05, 14, 30, 45, 123) },

            // --- rolling across the year end ---
            { December31, 32, DayOverflowType.Constrain,       new DateTime(2026, 12, 31, 23, 59, 59, 999) },
            { December31, 32, DayOverflowType.OverflowFull,    new DateTime(2027, 01, 01, 23, 59, 59, 999) },
            { December31, 32, DayOverflowType.OverflowMinimal, new DateTime(2027, 01, 01, 23, 59, 59, 999) },
            { December31, 40, DayOverflowType.OverflowFull,    new DateTime(2027, 01, 09, 23, 59, 59, 999) },
            { December31, 40, DayOverflowType.OverflowMinimal, new DateTime(2027, 01, 01, 23, 59, 59, 999) },
        };

        [Theory]
        [MemberData(nameof(Data))]
        public void SetDay_applies_the_requested_policy(DateTime dateTime, int day, DayOverflowType dayOverflow, DateTime expected)
        {
            var result = dateTime.SetDay(day, dayOverflow);

            result.ShouldBe(expected);
            result.Kind.ShouldBe(dateTime.Kind);
        }

        [Theory]
        [InlineData(DayOverflowType.Constrain)]
        [InlineData(DayOverflowType.OverflowFull)]
        [InlineData(DayOverflowType.OverflowMinimal)]
        public void Reducing_the_day_can_never_overflow(DayOverflowType dayOverflow)
        {
            // A day at or below the current one is always within the month, so every policy agrees
            // and the month and year are always preserved.
            for (var day = 1; day <= March31.Day; day++)
            {
                var result = March31.SetDay(day, dayOverflow);

                result.Day.ShouldBe(day);
                result.Month.ShouldBe(March31.Month);
                result.Year.ShouldBe(March31.Year);
            }
        }
    }

    public class SetMonth_Tests : DateTimeExtensionsDayOverflowTests
    {
        public static TheoryData<DateTime, int, DayOverflowType, DateTime> Data() => new()
        {
            // --- decreasing the month, and the 31st does not exist in February ---
            { March31, 02, DayOverflowType.Constrain,       new DateTime(2026, 02, 28, 14, 30, 45, 123) },
            { March31, 02, DayOverflowType.OverflowFull,    new DateTime(2026, 03, 03, 14, 30, 45, 123) },
            { March31, 02, DayOverflowType.OverflowMinimal, new DateTime(2026, 03, 01, 14, 30, 45, 123) },

            // --- decreasing the month into a 30 day month ---
            { July31, 06, DayOverflowType.Constrain,       new DateTime(2026, 06, 30, 08, 00, 00) },
            { July31, 06, DayOverflowType.OverflowFull,    new DateTime(2026, 07, 01, 08, 00, 00) },
            { July31, 06, DayOverflowType.OverflowMinimal, new DateTime(2026, 07, 01, 08, 00, 00) },

            // --- increasing the month into a 30 day month ---
            { March31, 04, DayOverflowType.Constrain,       new DateTime(2026, 04, 30, 14, 30, 45, 123) },
            { March31, 04, DayOverflowType.OverflowFull,    new DateTime(2026, 05, 01, 14, 30, 45, 123) },
            { March31, 04, DayOverflowType.OverflowMinimal, new DateTime(2026, 05, 01, 14, 30, 45, 123) },

            // --- increasing the month into a 31 day month: fits, so all agree ---
            { March31, 05, DayOverflowType.Constrain,       new DateTime(2026, 05, 31, 14, 30, 45, 123) },
            { March31, 05, DayOverflowType.OverflowFull,    new DateTime(2026, 05, 31, 14, 30, 45, 123) },
            { March31, 05, DayOverflowType.OverflowMinimal, new DateTime(2026, 05, 31, 14, 30, 45, 123) },

            // --- the leap day into a 30 day month of the same leap year: fits ---
            { LeapDay, 04, DayOverflowType.Constrain,       new DateTime(2024, 04, 29, 12, 00, 00) },
            { LeapDay, 04, DayOverflowType.OverflowFull,    new DateTime(2024, 04, 29, 12, 00, 00) },
            { LeapDay, 04, DayOverflowType.OverflowMinimal, new DateTime(2024, 04, 29, 12, 00, 00) },

            // --- December to January of the same year, not the next ---
            { December31, 01, DayOverflowType.Constrain,       new DateTime(2026, 01, 31, 23, 59, 59, 999) },
            { December31, 01, DayOverflowType.OverflowFull,    new DateTime(2026, 01, 31, 23, 59, 59, 999) },
            { December31, 01, DayOverflowType.OverflowMinimal, new DateTime(2026, 01, 31, 23, 59, 59, 999) },
        };

        [Theory]
        [MemberData(nameof(Data))]
        public void SetMonth_applies_the_requested_policy(DateTime dateTime, int month, DayOverflowType dayOverflow, DateTime expected)
        {
            var result = dateTime.SetMonth(month, dayOverflow);

            result.ShouldBe(expected);
            result.Kind.ShouldBe(dateTime.Kind);
        }

        [Fact]
        public void Constrain_is_the_only_policy_that_guarantees_the_requested_month()
        {
            March31.SetMonth(2, DayOverflowType.Constrain).Month.ShouldBe(2);

            March31.SetMonth(2, DayOverflowType.OverflowFull).Month.ShouldNotBe(2);
            March31.SetMonth(2, DayOverflowType.OverflowMinimal).Month.ShouldNotBe(2);
        }
    }

    public class SetYear_Tests : DateTimeExtensionsDayOverflowTests
    {
        public static TheoryData<DateTime, int, DayOverflowType, DateTime> Data() => new()
        {
            // --- increasing the year, leap day into a non-leap year ---
            { LeapDay, 2025, DayOverflowType.Constrain,       new DateTime(2025, 02, 28, 12, 00, 00) },
            { LeapDay, 2025, DayOverflowType.OverflowFull,    new DateTime(2025, 03, 01, 12, 00, 00) },
            { LeapDay, 2025, DayOverflowType.OverflowMinimal, new DateTime(2025, 03, 01, 12, 00, 00) },

            // --- decreasing the year, leap day into a non-leap year ---
            { LeapDay, 2023, DayOverflowType.Constrain,       new DateTime(2023, 02, 28, 12, 00, 00) },
            { LeapDay, 2023, DayOverflowType.OverflowFull,    new DateTime(2023, 03, 01, 12, 00, 00) },
            { LeapDay, 2023, DayOverflowType.OverflowMinimal, new DateTime(2023, 03, 01, 12, 00, 00) },

            // --- leap day into another leap year: fits ---
            { LeapDay, 2028, DayOverflowType.Constrain,       new DateTime(2028, 02, 29, 12, 00, 00) },
            { LeapDay, 2028, DayOverflowType.OverflowFull,    new DateTime(2028, 02, 29, 12, 00, 00) },
            { LeapDay, 2028, DayOverflowType.OverflowMinimal, new DateTime(2028, 02, 29, 12, 00, 00) },

            // --- a date that cannot overflow whatever the year, in both directions ---
            { March31, 2030, DayOverflowType.OverflowFull, new DateTime(2030, 03, 31, 14, 30, 45, 123) },
            { March31, 2020, DayOverflowType.OverflowFull, new DateTime(2020, 03, 31, 14, 30, 45, 123) },
        };

        [Theory]
        [MemberData(nameof(Data))]
        public void SetYear_applies_the_requested_policy(DateTime dateTime, int year, DayOverflowType dayOverflow, DateTime expected)
        {
            var result = dateTime.SetYear(year, dayOverflow);

            result.ShouldBe(expected);
            result.Kind.ShouldBe(dateTime.Kind);
        }

        [Fact]
        public void Only_the_leap_day_can_overflow_a_year_change()
        {
            // 29 February is the only date whose day can be absent from the same month in another
            // year, so every other date is untouched by the policy.
            foreach (var dayOverflow in Enum.GetValues<DayOverflowType>())
            {
                for (var month = 1; month <= 12; month++)
                {
                    if (month == 2)
                    {
                        continue;
                    }

                    var source = new DateTime(2024, month, DateTime.DaysInMonth(2024, month));
                    var result = source.SetYear(2025, dayOverflow);

                    result.Month.ShouldBe(month);
                    result.Day.ShouldBe(source.Day);
                }
            }
        }
    }

    public class Surprises : DateTimeExtensionsDayOverflowTests
    {
        [Fact]
        public void Overflow_rolls_forward_even_when_the_adjustment_goes_backwards()
        {
            // Asking for February and being handed a date in March. The adjustment moves back one
            // month; the overflow then moves forward past the end of February, which lands back in
            // the month the date started in.
            March31.SetMonth(2, DayOverflowType.OverflowFull).ShouldBe(new DateTime(2026, 03, 03, 14, 30, 45, 123, DateTimeKind.Utc));

            // Asking for June and being handed a date in July, for the same reason.
            July31.SetMonth(6, DayOverflowType.OverflowFull).ShouldBe(new DateTime(2026, 07, 01, 08, 00, 00, DateTimeKind.Utc));

            // Constrain is the option to reach for when the resulting month matters more than the day.
            March31.SetMonth(2, DayOverflowType.Constrain).ShouldBe(new DateTime(2026, 02, 28, 14, 30, 45, 123, DateTimeKind.Utc));
        }

        [Fact]
        public void OverflowFull_and_OverflowMinimal_agree_whenever_the_overshoot_is_one_day()
        {
            // Which is most of the time in practice, since month lengths differ by one far more
            // often than by three.
            April15.SetDay(31, DayOverflowType.OverflowFull)
                .ShouldBe(April15.SetDay(31, DayOverflowType.OverflowMinimal));

            LeapDay.SetYear(2025, DayOverflowType.OverflowFull)
                .ShouldBe(LeapDay.SetYear(2025, DayOverflowType.OverflowMinimal));

            // They part company once the overshoot grows: 31 March into February overshoots by three.
            March31.SetMonth(2, DayOverflowType.OverflowFull)
                .ShouldNotBe(March31.SetMonth(2, DayOverflowType.OverflowMinimal));
        }
    }

    public class Defaults_And_Invariants : DateTimeExtensionsDayOverflowTests
    {
        [Fact]
        public void Constrain_is_the_default_for_every_setter()
        {
            March31.SetMonth(2).ShouldBe(March31.SetMonth(2, DayOverflowType.Constrain));
            April15.SetDay(31).ShouldBe(April15.SetDay(31, DayOverflowType.Constrain));
            LeapDay.SetYear(2025).ShouldBe(LeapDay.SetYear(2025, DayOverflowType.Constrain));
        }

        [Fact]
        public void Setting_a_part_to_its_current_value_returns_the_original()
        {
            March31.SetDay(31).ShouldBe(March31);
            March31.SetMonth(3).ShouldBe(March31);
            March31.SetYear(2026).ShouldBe(March31);
        }

        [Theory]
        [InlineData(DayOverflowType.Constrain)]
        [InlineData(DayOverflowType.OverflowFull)]
        [InlineData(DayOverflowType.OverflowMinimal)]
        public void The_time_of_day_and_Kind_survive_every_policy(DayOverflowType dayOverflow)
        {
            var result = March31.SetMonth(2, dayOverflow);

            result.Hour.ShouldBe(March31.Hour);
            result.Minute.ShouldBe(March31.Minute);
            result.Second.ShouldBe(March31.Second);
            result.Millisecond.ShouldBe(March31.Millisecond);
            result.Kind.ShouldBe(March31.Kind);
        }

        [Theory]
        [InlineData(DayOverflowType.Constrain)]
        [InlineData(DayOverflowType.OverflowFull)]
        [InlineData(DayOverflowType.OverflowMinimal)]
        public void A_day_that_fits_is_returned_exactly_whatever_the_policy(DayOverflowType dayOverflow)
        {
            March31.SetDay(15, dayOverflow).ShouldBe(new DateTime(2026, 03, 15, 14, 30, 45, 123, DateTimeKind.Utc));
            March31.SetMonth(5, dayOverflow).ShouldBe(new DateTime(2026, 05, 31, 14, 30, 45, 123, DateTimeKind.Utc));
            March31.SetYear(2030, dayOverflow).ShouldBe(new DateTime(2030, 03, 31, 14, 30, 45, 123, DateTimeKind.Utc));
        }
    }

    public class Invalid_Input : DateTimeExtensionsDayOverflowTests
    {
        // Out of range values are rejected by DateTime itself rather than guarded here, so this
        // behaviour is recorded rather than designed. Every policy behaves identically.

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void A_day_below_one_throws(int day)
        {
            Should.Throw<ArgumentOutOfRangeException>(() => April15.SetDay(day));
            Should.Throw<ArgumentOutOfRangeException>(() => April15.SetDay(day, DayOverflowType.OverflowFull));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(13)]
        [InlineData(-1)]
        public void A_month_outside_one_to_twelve_throws(int month)
        {
            Should.Throw<ArgumentOutOfRangeException>(() => April15.SetMonth(month));
            Should.Throw<ArgumentOutOfRangeException>(() => April15.SetMonth(month, DayOverflowType.OverflowFull));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(10000)]
        [InlineData(-1)]
        public void A_year_outside_the_calendar_throws(int year)
        {
            Should.Throw<ArgumentOutOfRangeException>(() => April15.SetYear(year));
            Should.Throw<ArgumentOutOfRangeException>(() => April15.SetYear(year, DayOverflowType.OverflowFull));
        }

        [Fact]
        public void Overflowing_past_the_end_of_the_calendar_throws()
        {
            var lastDay = new DateTime(9999, 12, 31);

            Should.Throw<ArgumentOutOfRangeException>(() => lastDay.SetDay(32, DayOverflowType.OverflowFull));
            Should.Throw<ArgumentOutOfRangeException>(() => lastDay.SetDay(32, DayOverflowType.OverflowMinimal));

            // Constrain cannot leave the month, so it is safe at the boundary.
            lastDay.SetDay(32, DayOverflowType.Constrain).ShouldBe(lastDay);
        }
    }
}
