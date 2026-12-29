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
/// Each case states the source date, the value being set, and what <em>all three</em> policies
/// return for it, so the options can be compared side by side and no case can describe one policy
/// without describing the others. Cases where the day fits are included deliberately, to show that
/// the policies agree whenever the overflow path is not reached - which is most calls.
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

    private static DateTime At(int year, int month, int day, DateTime timeFrom) =>
        new(year, month, day, timeFrom.Hour, timeFrom.Minute, timeFrom.Second, timeFrom.Millisecond, timeFrom.Kind);

    public class SetDay_Tests : DateTimeExtensionsDayOverflowTests
    {
        /// <summary>Source, day requested, then the result under Constrain, OverflowFull and OverflowMinimal.</summary>
        public static TheoryData<DateTime, int, DateTime, DateTime, DateTime> Data() => new()
        {
            // --- increasing the day, and it fits: every policy agrees ---
            { April15, 20, At(2026, 04, 20, April15), At(2026, 04, 20, April15), At(2026, 04, 20, April15) },
            { April15, 30, At(2026, 04, 30, April15), At(2026, 04, 30, April15), At(2026, 04, 30, April15) },

            // --- one day past the end of April, which has 30: Full and Minimal coincide ---
            { April15, 31, At(2026, 04, 30, April15), At(2026, 05, 01, April15), At(2026, 05, 01, April15) },

            // --- five days past: Full and Minimal finally differ ---
            { April15, 35, At(2026, 04, 30, April15), At(2026, 05, 05, April15), At(2026, 05, 01, April15) },

            // --- decreasing the day: always fits, so the policy is irrelevant ---
            { April15, 01, At(2026, 04, 01, April15), At(2026, 04, 01, April15), At(2026, 04, 01, April15) },
            { March31, 05, At(2026, 03, 05, March31), At(2026, 03, 05, March31), At(2026, 03, 05, March31) },

            // --- rolling across the year end ---
            { December31, 32, At(2026, 12, 31, December31), At(2027, 01, 01, December31), At(2027, 01, 01, December31) },
            { December31, 40, At(2026, 12, 31, December31), At(2027, 01, 09, December31), At(2027, 01, 01, December31) },

            // --- out of a leap February, which has 29 ---
            { LeapDay, 30, At(2024, 02, 29, LeapDay), At(2024, 03, 01, LeapDay), At(2024, 03, 01, LeapDay) },
            { LeapDay, 31, At(2024, 02, 29, LeapDay), At(2024, 03, 02, LeapDay), At(2024, 03, 01, LeapDay) },
        };

        [Theory]
        [MemberData(nameof(Data))]
        public void SetDay_under_each_policy(DateTime dateTime, int day, DateTime constrain, DateTime overflowFull, DateTime overflowMinimal)
        {
            dateTime.SetDay(day, DayOverflowType.Constrain).ShouldBe(constrain, "Constrain");
            dateTime.SetDay(day, DayOverflowType.OverflowFull).ShouldBe(overflowFull, "OverflowFull");
            dateTime.SetDay(day, DayOverflowType.OverflowMinimal).ShouldBe(overflowMinimal, "OverflowMinimal");

            dateTime.SetDay(day).ShouldBe(constrain, "Constrain is the default");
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
        /// <summary>Source, month requested, then the result under Constrain, OverflowFull and OverflowMinimal.</summary>
        public static TheoryData<DateTime, int, DateTime, DateTime, DateTime> Data() => new()
        {
            // --- decreasing the month, and the 31st does not exist in February: overshoot of three ---
            { March31, 02, At(2026, 02, 28, March31), At(2026, 03, 03, March31), At(2026, 03, 01, March31) },
            { July31, 02, At(2026, 02, 28, July31), At(2026, 03, 03, July31), At(2026, 03, 01, July31) },

            // --- decreasing the month into a 30 day month: overshoot of one ---
            { July31, 06, At(2026, 06, 30, July31), At(2026, 07, 01, July31), At(2026, 07, 01, July31) },
            { December31, 11, At(2026, 11, 30, December31), At(2026, 12, 01, December31), At(2026, 12, 01, December31) },

            // --- increasing the month into a 30 day month ---
            { March31, 04, At(2026, 04, 30, March31), At(2026, 05, 01, March31), At(2026, 05, 01, March31) },
            { March31, 09, At(2026, 09, 30, March31), At(2026, 10, 01, March31), At(2026, 10, 01, March31) },

            // --- into a 31 day month: fits, so every policy agrees ---
            { March31, 05, At(2026, 05, 31, March31), At(2026, 05, 31, March31), At(2026, 05, 31, March31) },
            { December31, 01, At(2026, 01, 31, December31), At(2026, 01, 31, December31), At(2026, 01, 31, December31) },

            // --- a day that fits every month ---
            { April15, 02, At(2026, 02, 15, April15), At(2026, 02, 15, April15), At(2026, 02, 15, April15) },

            // --- the leap day into a 30 day month of the same leap year: fits ---
            { LeapDay, 04, At(2024, 04, 29, LeapDay), At(2024, 04, 29, LeapDay), At(2024, 04, 29, LeapDay) },
        };

        [Theory]
        [MemberData(nameof(Data))]
        public void SetMonth_under_each_policy(DateTime dateTime, int month, DateTime constrain, DateTime overflowFull, DateTime overflowMinimal)
        {
            dateTime.SetMonth(month, DayOverflowType.Constrain).ShouldBe(constrain, "Constrain");
            dateTime.SetMonth(month, DayOverflowType.OverflowFull).ShouldBe(overflowFull, "OverflowFull");
            dateTime.SetMonth(month, DayOverflowType.OverflowMinimal).ShouldBe(overflowMinimal, "OverflowMinimal");

            dateTime.SetMonth(month).ShouldBe(constrain, "Constrain is the default");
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
        /// <summary>Source, year requested, then the result under Constrain, OverflowFull and OverflowMinimal.</summary>
        public static TheoryData<DateTime, int, DateTime, DateTime, DateTime> Data() => new()
        {
            // --- the leap day into a non-leap year, forwards and backwards: overshoot of one ---
            { LeapDay, 2025, At(2025, 02, 28, LeapDay), At(2025, 03, 01, LeapDay), At(2025, 03, 01, LeapDay) },
            { LeapDay, 2023, At(2023, 02, 28, LeapDay), At(2023, 03, 01, LeapDay), At(2023, 03, 01, LeapDay) },

            // --- the leap day into another leap year: fits ---
            { LeapDay, 2028, At(2028, 02, 29, LeapDay), At(2028, 02, 29, LeapDay), At(2028, 02, 29, LeapDay) },
            { LeapDay, 2020, At(2020, 02, 29, LeapDay), At(2020, 02, 29, LeapDay), At(2020, 02, 29, LeapDay) },

            // --- any other date cannot overflow a year change, in either direction ---
            { March31, 2030, At(2030, 03, 31, March31), At(2030, 03, 31, March31), At(2030, 03, 31, March31) },
            { March31, 2020, At(2020, 03, 31, March31), At(2020, 03, 31, March31), At(2020, 03, 31, March31) },
            { December31, 2027, At(2027, 12, 31, December31), At(2027, 12, 31, December31), At(2027, 12, 31, December31) },
        };

        [Theory]
        [MemberData(nameof(Data))]
        public void SetYear_under_each_policy(DateTime dateTime, int year, DateTime constrain, DateTime overflowFull, DateTime overflowMinimal)
        {
            dateTime.SetYear(year, DayOverflowType.Constrain).ShouldBe(constrain, "Constrain");
            dateTime.SetYear(year, DayOverflowType.OverflowFull).ShouldBe(overflowFull, "OverflowFull");
            dateTime.SetYear(year, DayOverflowType.OverflowMinimal).ShouldBe(overflowMinimal, "OverflowMinimal");

            dateTime.SetYear(year).ShouldBe(constrain, "Constrain is the default");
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
            March31.SetMonth(2, DayOverflowType.OverflowFull).ShouldBe(At(2026, 03, 03, March31));

            // Asking for June and being handed a date in July, for the same reason.
            July31.SetMonth(6, DayOverflowType.OverflowFull).ShouldBe(At(2026, 07, 01, July31));

            // Constrain is the option to reach for when the resulting month matters more than the day.
            March31.SetMonth(2, DayOverflowType.Constrain).ShouldBe(At(2026, 02, 28, March31));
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
            foreach (var dayOverflow in Enum.GetValues<DayOverflowType>())
            {
                Should.Throw<ArgumentOutOfRangeException>(() => April15.SetDay(day, dayOverflow));
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(13)]
        [InlineData(-1)]
        public void A_month_outside_one_to_twelve_throws(int month)
        {
            foreach (var dayOverflow in Enum.GetValues<DayOverflowType>())
            {
                Should.Throw<ArgumentOutOfRangeException>(() => April15.SetMonth(month, dayOverflow));
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(10000)]
        [InlineData(-1)]
        public void A_year_outside_the_calendar_throws(int year)
        {
            foreach (var dayOverflow in Enum.GetValues<DayOverflowType>())
            {
                Should.Throw<ArgumentOutOfRangeException>(() => April15.SetYear(year, dayOverflow));
            }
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
