using DNX.Extensions.DateTimes;
using Shouldly;
using Xunit;

namespace DNX.Extensions.Tests.DateTimes;

public class DateTimeExtensionsTests
{
    [Fact]
    public void Unix_Epoch_returns_the_correct_value()
    {
        // Arrange

        // Act
        var epoch = DateTimeExtensions.UnixEpoch;

        // Assert
        epoch.Kind.ShouldBe(DateTimeKind.Utc);
        epoch.Year.ShouldBe(1970);
        epoch.Month.ShouldBe(1);
        epoch.Day.ShouldBe(1);
        epoch.Hour.ShouldBe(0);
        epoch.Minute.ShouldBe(0);
        epoch.Second.ShouldBe(0);
        epoch.Millisecond.ShouldBe(0);
    }

    [Fact]
    public void ParseDateAsUtc_can_parse_a_date()
    {
        // Arrange
        var theDateTime = DateTime.Now;
        var dateTimeString = theDateTime.ToLongDateString() + " " + theDateTime.ToLongTimeString();

        // Act
        var parsedDateTime = dateTimeString.ParseDateAsUtc();

        // Assert
        theDateTime.Kind.ShouldBe(DateTimeKind.Local);
        parsedDateTime.Kind.ShouldBe(DateTimeKind.Utc);
        parsedDateTime.Year.ShouldBe(theDateTime.Year);
        parsedDateTime.Month.ShouldBe(theDateTime.Month);
        parsedDateTime.Day.ShouldBe(theDateTime.Day);
        parsedDateTime.Hour.ShouldBe(theDateTime.Hour);
        parsedDateTime.Minute.ShouldBe(theDateTime.Minute);
        parsedDateTime.Second.ShouldBe(theDateTime.Second);
        parsedDateTime.Millisecond.ShouldBe(0);
    }

    [Fact]
    public void ParseDateAsUtc_with_default_value_can_parse_a_date()
    {
        // Arrange
        var defaultDateTime = DateTime.Now.Subtract(TimeSpan.FromDays(60));
        var theDateTime = DateTime.Now;
        var dateTimeString = theDateTime.ToLongDateString() + " " + theDateTime.ToLongTimeString();

        // Act
        var parsedDateTime = dateTimeString.ParseDateAsUtc(defaultDateTime);

        // Assert
        parsedDateTime.Kind.ShouldBe(DateTimeKind.Utc);
        parsedDateTime.Year.ShouldBe(theDateTime.Year);
        parsedDateTime.Month.ShouldBe(theDateTime.Month);
        parsedDateTime.Day.ShouldBe(theDateTime.Day);
        parsedDateTime.Hour.ShouldBe(theDateTime.Hour);
        parsedDateTime.Minute.ShouldBe(theDateTime.Minute);
        parsedDateTime.Second.ShouldBe(theDateTime.Second);
        parsedDateTime.Millisecond.ShouldBe(0);
    }

    [Fact]
    public void ParseDateAsUtc_with_default_value_returns_default_value_when_it_fails_to_parse_a_date()
    {
        // Arrange
        var defaultDateTime = DateTime.Now;
        var dateTimeString = "Not a datetime string";

        // Act
        var parsedDateTime = dateTimeString.ParseDateAsUtc(defaultDateTime);

        // Assert
        parsedDateTime.Kind.ShouldBe(DateTimeKind.Utc);
        parsedDateTime.Year.ShouldBe(defaultDateTime.Year);
        parsedDateTime.Month.ShouldBe(defaultDateTime.Month);
        parsedDateTime.Day.ShouldBe(defaultDateTime.Day);
        parsedDateTime.Hour.ShouldBe(defaultDateTime.Hour);
        parsedDateTime.Minute.ShouldBe(defaultDateTime.Minute);
        parsedDateTime.Second.ShouldBe(defaultDateTime.Second);
        parsedDateTime.Millisecond.ShouldBe(defaultDateTime.Millisecond);
    }

    [Fact]
    public void ParseDateAsUtc_with_default_value_invokes_the_exceptionHandler_only_when_parsing_fails()
    {
        Exception caught = null;
        var defaultDateTime = DateTime.Now;

        DateTime.Now.ToLongDateString().ParseDateAsUtc(defaultDateTime, ex => caught = ex);
        caught.ShouldBeNull();

        "Not a datetime string".ParseDateAsUtc(defaultDateTime, ex => caught = ex);
        caught.ShouldNotBeNull();
    }

    [Fact]
    public void ParseDateAsUtc_can_parse_a_date_using_a_format_provider()
    {
        // Arrange
        var formatProvider = new CustomDateTimeFormatProvider();

        var theDateTime = DateTime.Now;
        var dateTimeString = theDateTime.ToString(CustomDateTimeFormatProvider.FormatString);

        // Act
        var parsedDateTime = dateTimeString.ParseDateAsUtc(formatProvider);

        // Assert
        theDateTime.Kind.ShouldBe(DateTimeKind.Local);
        parsedDateTime.Kind.ShouldBe(DateTimeKind.Utc);
        parsedDateTime.Year.ShouldBe(theDateTime.Year);
        parsedDateTime.Month.ShouldBe(theDateTime.Month);
        parsedDateTime.Day.ShouldBe(theDateTime.Day);
        parsedDateTime.Hour.ShouldBe(theDateTime.Hour);
        parsedDateTime.Minute.ShouldBe(theDateTime.Minute);
        parsedDateTime.Second.ShouldBe(theDateTime.Second);
        parsedDateTime.Millisecond.ShouldBe(0);
    }

    [Fact]
    public void ParseDateAsUtc_with_default_value_returns_can_parse_a_date_using_a_format_provider()
    {
        // Arrange
        var formatProvider = new CustomDateTimeFormatProvider();

        var defaultDateTime = DateTime.Now.Subtract(TimeSpan.FromDays(60));
        var theDateTime = DateTime.Now;
        var dateTimeString = theDateTime.ToString(CustomDateTimeFormatProvider.FormatString);

        // Act
        var parsedDateTime = dateTimeString.ParseDateAsUtc(formatProvider, defaultDateTime);

        // Assert
        parsedDateTime.Kind.ShouldBe(DateTimeKind.Utc);
        parsedDateTime.Year.ShouldBe(theDateTime.Year);
        parsedDateTime.Month.ShouldBe(theDateTime.Month);
        parsedDateTime.Day.ShouldBe(theDateTime.Day);
        parsedDateTime.Hour.ShouldBe(theDateTime.Hour);
        parsedDateTime.Minute.ShouldBe(theDateTime.Minute);
        parsedDateTime.Second.ShouldBe(theDateTime.Second);
        parsedDateTime.Millisecond.ShouldBe(0);
    }

    [Fact]
    public void ParseDateAsUtc_with_default_value_returns_default_value_when_it_fails_to_parse_a_date_using_a_format_provider()
    {
        // Arrange
        var formatProvider = new CustomDateTimeFormatProvider();

        var defaultDateTime = DateTime.Now;
        var dateTimeString = "Not a datetime string";

        // Act
        var parsedDateTime = dateTimeString.ParseDateAsUtc(formatProvider, defaultDateTime);

        // Assert
        parsedDateTime.Kind.ShouldBe(DateTimeKind.Utc);
        parsedDateTime.Year.ShouldBe(defaultDateTime.Year);
        parsedDateTime.Month.ShouldBe(defaultDateTime.Month);
        parsedDateTime.Day.ShouldBe(defaultDateTime.Day);
        parsedDateTime.Hour.ShouldBe(defaultDateTime.Hour);
        parsedDateTime.Minute.ShouldBe(defaultDateTime.Minute);
        parsedDateTime.Second.ShouldBe(defaultDateTime.Second);
        parsedDateTime.Millisecond.ShouldBe(defaultDateTime.Millisecond);
    }

    [Fact]
    public void ParseDateAsUtc_with_format_provider_and_default_value_invokes_the_exceptionHandler_only_when_parsing_fails()
    {
        var formatProvider = new CustomDateTimeFormatProvider();
        Exception caught = null;
        var defaultDateTime = DateTime.Now;
        var dateTimeString = DateTime.Now.ToString(CustomDateTimeFormatProvider.FormatString);

        dateTimeString.ParseDateAsUtc(formatProvider, defaultDateTime, ex => caught = ex);
        caught.ShouldBeNull();

        "Not a datetime string".ParseDateAsUtc(formatProvider, defaultDateTime, ex => caught = ex);
        caught.ShouldNotBeNull();
    }

    [Theory]
    [MemberData(nameof(MinOf_Data))]
    public void MinOf_returns_the_expected_value(DateTime dt1, DateTime dt2, DateTime expected)
    {
        var result = DateTimeExtensions.MinOf(dt1, dt2);

        result.ShouldBe(expected);
    }

    [Theory]
    [MemberData(nameof(MaxOf_Data))]
    public void MaxOf_returns_the_expected_value(DateTime dt1, DateTime dt2, DateTime expected)
    {
        var result = DateTimeExtensions.MaxOf(dt1, dt2);

        result.ShouldBe(expected);
    }

    [Theory]
    [MemberData(nameof(GetMonthsSpan_Data))]
    public void GetMonthsSpan_calculates_as_expected(DateTime dateTime1, DateTime dateTime2, int expectedResult)
    {
        var result = dateTime1.GetMonthsSpan(dateTime2);

        // Assert
        result.ShouldBe(expectedResult);
    }

    [Theory]
    [MemberData(nameof(GetQuarter_Data))]
    public void GetQuarter_calculates_as_expected(DateTime dateTime, int expectedResult)
    {
        var result = dateTime.GetQuarter();

        // Assert
        result.ShouldBe(expectedResult);
    }

    [Theory]
    [MemberData(nameof(SetYear_Data))]
    public void SetYear_can_operate_as_expected(DateTime dateTime, int year)
    {
        var result = dateTime.SetYear(year);

        result.Year.ShouldBe(year);
        result.Month.ShouldBe(dateTime.Month);

        // SetYear goes through AddYears, which clamps 29 February into a non-leap year.
        result.Day.ShouldBe(Math.Min(dateTime.Day, DateTime.DaysInMonth(year, dateTime.Month)));
    }

    [Theory]
    [MemberData(nameof(SetMonth_Data))]
    public void SetMonth_can_operate_as_expected(DateTime dateTime, int month)
    {
        var result = dateTime.SetMonth(month);

        result.Year.ShouldBe(dateTime.Year);
        result.Month.ShouldBe(month);

        // SetMonth clamps rather than rolling over, so a 31st becomes the 30th in a shorter month.
        result.Day.ShouldBe(Math.Min(dateTime.Day, DateTime.DaysInMonth(dateTime.Year, month)));
    }

    [Fact]
    public void SetMonth_clamps_day_when_target_month_is_shorter()
    {
        var dateTime = new DateTime(2023, 3, 31);

        var result = dateTime.SetMonth(2);

        result.Year.ShouldBe(2023);
        result.Month.ShouldBe(2);
        result.Day.ShouldBe(28);
    }

    [Theory]
    [MemberData(nameof(SetDay_Data))]
    public void SetDay_can_operate_as_expected(DateTime dateTime, int day)
    {
        var result = dateTime.SetDay(day);

        result.Year.ShouldBe(dateTime.Year);
        result.Month.ShouldBe(dateTime.Month);

        // Clamped to the length of the month it is already in, not rolled into the next one.
        result.Day.ShouldBe(Math.Min(day, DateTime.DaysInMonth(dateTime.Year, dateTime.Month)));
    }

    [Theory]
    [MemberData(nameof(ResetDateTime_Data))]
    public void ResetHours_can_operate_as_expected(DateTime dateTime)
    {
        var result = dateTime.ResetHours();

        result.Hour.ShouldBe(0);
    }

    [Theory]
    [MemberData(nameof(ResetDateTime_Data))]
    public void ResetMinutes_can_operate_as_expected(DateTime dateTime)
    {
        var result = dateTime.ResetMinutes();

        result.Minute.ShouldBe(0);
    }

    [Theory]
    [MemberData(nameof(ResetDateTime_Data))]
    public void ResetSeconds_can_operate_as_expected(DateTime dateTime)
    {
        var result = dateTime.ResetSeconds();

        result.Second.ShouldBe(0);
    }

    [Theory]
    [MemberData(nameof(ResetDateTime_Data))]
    public void ResetMilliseconds_can_operate_as_expected(DateTime dateTime)
    {
        var result = dateTime.ResetMilliseconds();

        result.Millisecond.ShouldBe(0);
    }

    [Theory]
    [MemberData(nameof(SetHours_Data))]
    public void SetHours_can_operate_as_expected(DateTime dateTime, int value)
    {
        var result = dateTime.SetHours(value);

        result.Hour.ShouldBe(value);
    }

    [Theory]
    [MemberData(nameof(SetMinutes_Data))]
    public void SetMinutes_can_operate_as_expected(DateTime dateTime, int value)
    {
        var result = dateTime.SetMinutes(value);

        result.Minute.ShouldBe(value);
    }

    [Theory]
    [MemberData(nameof(SetSeconds_Data))]
    public void SetSeconds_can_operate_as_expected(DateTime dateTime, int value)
    {
        var result = dateTime.SetSeconds(value);

        result.Second.ShouldBe(value);
    }

    [Theory]
    [MemberData(nameof(SetMilliseconds_Data))]
    public void SetMilliseconds_can_operate_as_expected(DateTime dateTime, int value)
    {
        var result = dateTime.SetMilliseconds(value);

        result.Millisecond.ShouldBe(value);
    }

    public static TheoryData<DateTime, DateTime, DateTime> MinOf_Data()
    {
        var data = new TheoryData<DateTime, DateTime, DateTime>();

        var today = DateTime.UtcNow.Date;

        data.Add(today, today, today);
        data.Add(today.AddHours(12), today, today);
        data.Add(today.AddHours(12), today.AddHours(14), today.AddHours(12));
        data.Add(today.AddHours(12), today.AddHours(4), today.AddHours(4));
        data.Add(today, DateTimeExtensions.CalendarMinValue, DateTimeExtensions.CalendarMinValue);
        data.Add(today, DateTimeExtensions.CalendarMaxValue, today);

        return data;
    }

    public static TheoryData<DateTime, DateTime, DateTime> MaxOf_Data()
    {
        var data = new TheoryData<DateTime, DateTime, DateTime>();

        var today = DateTime.UtcNow.Date;

        data.Add(today, today, today);
        data.Add(today.AddHours(12), today, today.AddHours(12));
        data.Add(today.AddHours(12), today.AddHours(14), today.AddHours(14));
        data.Add(today.AddHours(12), today.AddHours(4), today.AddHours(12));
        data.Add(today, DateTimeExtensions.CalendarMaxValue, DateTimeExtensions.CalendarMaxValue);
        data.Add(today, DateTimeExtensions.CalendarMinValue, today);

        return data;
    }

    public static TheoryData<DateTime, DateTime, int> GetMonthsSpan_Data()
    {
        var list = new TheoryData<DateTime, DateTime, int>
        {
            { new DateTime(2000, 01, 01), new DateTime(2000, 12, 31), 12 },
            { new DateTime(2000, 12, 31), new DateTime(2000, 01, 01), 12 },
            { new DateTime(2000, 01, 01), new DateTime(2000, 01, 31), 1 },
            { new DateTime(2000, 01, 01), new DateTime(2000, 02, 01), 2 },
            { new DateTime(2000, 01, 01), new DateTime(2000, 01, 01), 1 },
        };


        return list;
    }

    public static TheoryData<DateTime, int> GetQuarter_Data()
    {
        var thisYear = DateTime.UtcNow.Year;

        var list = new TheoryData<DateTime, int>
        {
            { new DateTime(thisYear, 01, 01), 1 },
            { new DateTime(thisYear, 02, 01), 1 },
            { new DateTime(thisYear, 03, 01), 1 },
            { new DateTime(thisYear, 04, 01), 2 },
            { new DateTime(thisYear, 04, 01), 2 },
            { new DateTime(thisYear, 05, 01), 2 },
            { new DateTime(thisYear, 07, 01), 3 },
            { new DateTime(thisYear, 08, 01), 3 },
            { new DateTime(thisYear, 09, 01), 3 },
            { new DateTime(thisYear, 10, 01), 4 },
            { new DateTime(thisYear, 11, 01), 4 },
            { new DateTime(thisYear, 12, 01), 4 },
            { new DateTime(thisYear + 1, 01, 01), 1 },
        };
        return list;
    }

    public static TheoryData<DateTime> ResetDateTime_Data()
    {
        var data = new TheoryData<DateTime>();

        foreach (var dateTime in ResetDateTimes())
        {
            data.Add(dateTime);
        }

        return data;
    }

    private static IEnumerable<DateTime> ResetDateTimes()
    {
        yield return DateTime.UtcNow;
        yield return DateTime.UnixEpoch;
        yield return DateTime.Parse("2021-11-05 20:53:44.12345");
        yield return DateTime.Parse("2021-11-05 20:53:44");
        yield return DateTime.Parse("2021-11-05 20:53");
        yield return DateTime.Parse("2021-11-05");

        // A 31st and a leap day, so the day-clamping paths are reached whatever today happens to be
        yield return DateTime.Parse("2024-01-31 09:30:15");
        yield return DateTime.Parse("2024-02-29 09:30:15");

        if (DateTime.Now.Hour != DateTime.UtcNow.Hour)
        {
            yield return DateTime.Now;
        }
    }

    /// <summary>
    /// Every date above, paired with each of <paramref name="values"/>.
    /// </summary>
    private static TheoryData<DateTime, int> DateTimesWith(params int[] values)
    {
        var data = new TheoryData<DateTime, int>();

        foreach (var dateTime in ResetDateTimes())
        {
            foreach (var value in values)
            {
                data.Add(dateTime, value);
            }
        }

        return data;
    }

    public static TheoryData<DateTime, int> SetYear_Data()
        => DateTimesWith(1, 4, 1999, 2000, 2024, 2025, 9999);

    public static TheoryData<DateTime, int> SetMonth_Data()
        => DateTimesWith(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12);

    public static TheoryData<DateTime, int> SetDay_Data()
        => DateTimesWith(1, 15, 28, 29, 30, 31);

    public static TheoryData<DateTime, int> SetHours_Data()
        => DateTimesWith(0, 1, 12, 23);

    public static TheoryData<DateTime, int> SetMinutes_Data()
        => DateTimesWith(0, 1, 30, 59);

    public static TheoryData<DateTime, int> SetSeconds_Data()
        => DateTimesWith(0, 1, 30, 59);

    public static TheoryData<DateTime, int> SetMilliseconds_Data()
        => DateTimesWith(0, 1, 500, 999);
}
