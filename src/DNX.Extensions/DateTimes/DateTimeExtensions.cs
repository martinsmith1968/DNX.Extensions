using System;
using System.Linq;
using DNX.Extensions.Execution;
using DNX.Extensions.Linq;

namespace DNX.Extensions.DateTimes;

#nullable enable

/// <summary>
/// Date Time Extensions
/// </summary>
public static class DateTimeExtensions
{
    public static readonly DateTime CalendarMinValue = new(1953, 1, 1);
    public static readonly DateTime CalendarMaxValue = new(9998, 12, 31);

    /// <summary>
    /// Gets the unix epoch.
    /// </summary>
    /// <value>The unix epoch.</value>
    public static DateTime UnixEpoch
    {
        get { return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc); }
    }

    /// <summary>
    /// Parses the date as UTC.
    /// </summary>
    /// <param name="dateString">The date string.</param>
    /// <returns>DateTime.</returns>
    public static DateTime ParseDateAsUtc(this string dateString)
    {
        var dateTime = DateTime.Parse(dateString);

        var dateTimeUtc = DateTime.SpecifyKind(dateTime, DateTimeKind.Utc);

        return dateTimeUtc;
    }

    /// <summary>
    /// Parses the date as UTC.
    /// </summary>
    /// <param name="dateString">The date string.</param>
    /// <param name="formatProvider">The format provider.</param>
    /// <returns>DateTime.</returns>
    public static DateTime ParseDateAsUtc(this string dateString, IFormatProvider formatProvider)
    {
        var dateTime = DateTime.Parse(dateString, formatProvider);

        var dateTimeUtc = DateTime.SpecifyKind(dateTime, DateTimeKind.Utc);

        return dateTimeUtc;
    }

    /// <summary>
    /// Parses the date as UTC.
    /// </summary>
    /// <param name="dateString">The date string.</param>
    /// <param name="defaultDateTime">The default date time.</param>
    /// <param name="exceptionHandler">Invoked with the exception if parsing fails, instead of discarding it silently.</param>
    /// <returns>DateTime.</returns>
    public static DateTime ParseDateAsUtc(this string dateString, DateTime defaultDateTime, Action<Exception>? exceptionHandler = null)
    {
        return RunSafely.Execute(
            () => ParseDateAsUtc(dateString),
            DateTime.SpecifyKind(defaultDateTime, DateTimeKind.Utc),
            exceptionHandler);
    }

    /// <summary>
    /// Parses the date as UTC.
    /// </summary>
    /// <param name="dateString">The date string.</param>
    /// <param name="formatProvider">The format provider.</param>
    /// <param name="defaultDateTime">The default date time.</param>
    /// <param name="exceptionHandler">Invoked with the exception if parsing fails, instead of discarding it silently.</param>
    /// <returns>System.DateTime.</returns>
    public static DateTime ParseDateAsUtc(this string dateString, IFormatProvider formatProvider, DateTime defaultDateTime, Action<Exception>? exceptionHandler = null)
    {
        return RunSafely.Execute(
            () => ParseDateAsUtc(dateString, formatProvider),
            DateTime.SpecifyKind(defaultDateTime, DateTimeKind.Utc),
            exceptionHandler);
    }

    /// <summary>
    /// Returns the minimum of the given dates.
    /// </summary>
    /// <param name="values">The values.</param>
    /// <returns></returns>
    public static DateTime MinOf(params DateTime[] values)
    {
        return values.HasAny()
            ? values.Min()
            : DateTime.MinValue;
    }

    /// <summary>
    /// Returns the maximum of the given dates.
    /// </summary>
    /// <param name="values">The values.</param>
    /// <returns></returns>
    public static DateTime MaxOf(params DateTime[] values)
    {
        return values.HasAny()
            ? values.Max()
            : DateTime.MaxValue;
    }

    /// <summary>
    /// Gets the number of months spanned by the two dates.
    /// </summary>
    /// <param name="dateTime">The date time.</param>
    /// <param name="other">The other.</param>
    /// <returns></returns>
    public static int GetMonthsSpan(this DateTime dateTime, DateTime other)
    {
        var startDate = MinOf(dateTime, other);
        var endDate = MaxOf(dateTime, other);

        var startNumber = (startDate.Year * 100) + startDate.Month;
        var endNumber = (endDate.Year * 100) + endDate.Month;

        return (endNumber - startNumber) + 1;
    }

    /// <summary>
    /// Gets the Year Quarter
    /// </summary>
    /// <param name="dateTime">The date time.</param>
    /// <returns>The Quarter (1-4), or 0 on error</returns>
    public static int GetQuarter(this DateTime dateTime)
    {
        return dateTime.Month switch
        {
            1 or 2 or 3 => 1,
            4 or 5 or 6 => 2,
            7 or 8 or 9 => 3,
            _ => 4
        };
    }

    /// <summary>
    /// Sets the year, keeping every other part of the date and time.
    /// </summary>
    /// <param name="dateTime">The date time.</param>
    /// <param name="year">The year.</param>
    /// <param name="dayOverflow">What to do if the day does not exist in the resulting month - 29 February moving to a non-leap year.</param>
    /// <returns>A <see cref="DateTime"/> in the requested year.</returns>
    public static DateTime SetYear(this DateTime dateTime, int year, DayOverflowType dayOverflow = DayOverflowType.Constrain)
    {
        return dateTime.Year == year
            ? dateTime
            : Rebuild(dateTime, year, dateTime.Month, dateTime.Day, dayOverflow);
    }

    /// <summary>
    /// Sets the month, keeping every other part of the date and time.
    /// </summary>
    /// <param name="dateTime">The date time.</param>
    /// <param name="month">The month.</param>
    /// <param name="dayOverflow">What to do if the day does not exist in the resulting month - the 31st moving to a 30 day month.</param>
    /// <returns>A <see cref="DateTime"/> in the requested month.</returns>
    public static DateTime SetMonth(this DateTime dateTime, int month, DayOverflowType dayOverflow = DayOverflowType.Constrain)
    {
        return dateTime.Month == month
            ? dateTime
            : Rebuild(dateTime, dateTime.Year, month, dateTime.Day, dayOverflow);
    }

    /// <summary>
    /// Sets the day of the month, keeping every other part of the date and time.
    /// </summary>
    /// <param name="dateTime">The date time.</param>
    /// <param name="day">The day of the month.</param>
    /// <param name="dayOverflow">What to do if the month does not have that many days - the 31st of April.</param>
    /// <returns>A <see cref="DateTime"/> on the requested day.</returns>
    public static DateTime SetDay(this DateTime dateTime, int day, DayOverflowType dayOverflow = DayOverflowType.Constrain)
    {
        return dateTime.Day == day
            ? dateTime
            : Rebuild(dateTime, dateTime.Year, dateTime.Month, day, dayOverflow);
    }

    /// <summary>
    /// Builds a <see cref="DateTime"/> from the parts, applying <paramref name="dayOverflow"/> if
    /// <paramref name="day"/> is beyond the end of the resulting month.
    /// </summary>
    /// <remarks>
    /// The time of day and the <see cref="DateTime.Kind"/> are carried over untouched. A day that
    /// fits needs no policy, so all three options agree on it.
    /// </remarks>
    private static DateTime Rebuild(DateTime dateTime, int year, int month, int day, DayOverflowType dayOverflow)
    {
        var daysInMonth = DateTime.DaysInMonth(year, month);

        if (day <= daysInMonth)
        {
            return new DateTime(year, month, day, dateTime.Hour, dateTime.Minute, dateTime.Second, dateTime.Millisecond, dateTime.Kind);
        }

        var lastDayOfMonth = new DateTime(year, month, daysInMonth, dateTime.Hour, dateTime.Minute, dateTime.Second, dateTime.Millisecond, dateTime.Kind);

        return dayOverflow switch
        {
            DayOverflowType.OverflowFull => lastDayOfMonth.AddDays(day - daysInMonth),
            DayOverflowType.OverflowMinimal => lastDayOfMonth.AddDays(1),
            _ => lastDayOfMonth,
        };
    }

    /// <summary>
    /// Resets the hours on a DateTime
    /// </summary>
    /// <param name="dateTime">The date time.</param>
    /// <returns></returns>
    public static DateTime ResetHours(this DateTime dateTime)
    {
        return dateTime.Subtract(TimeSpan.FromHours(dateTime.Hour));
    }

    /// <summary>
    /// Resets the minutes on a DateTime
    /// </summary>
    /// <param name="dateTime">The date time.</param>
    /// <returns></returns>
    public static DateTime ResetMinutes(this DateTime dateTime)
    {
        return dateTime.Subtract(TimeSpan.FromMinutes(dateTime.Minute));
    }

    /// <summary>
    /// Resets the seconds on a DateTime
    /// </summary>
    /// <param name="dateTime">The date time.</param>
    /// <returns></returns>
    public static DateTime ResetSeconds(this DateTime dateTime)
    {
        return dateTime.Subtract(TimeSpan.FromSeconds(dateTime.Second));
    }

    /// <summary>
    /// Resets the milliseconds on a DateTime
    /// </summary>
    /// <param name="dateTime">The date time.</param>
    /// <returns></returns>
    public static DateTime ResetMilliseconds(this DateTime dateTime)
    {
        return dateTime.Subtract(TimeSpan.FromMilliseconds(dateTime.Millisecond));
    }

    /// <summary>
    /// Sets the hours on a DateTime
    /// </summary>
    /// <param name="dateTime">The date time.</param>
    /// <param name="hours">The hours.</param>
    /// <returns></returns>
    public static DateTime SetHours(this DateTime dateTime, int hours)
    {
        return dateTime.ResetHours()
            .AddHours(hours);
    }

    /// <summary>
    /// Sets the minutes on a DateTime
    /// </summary>
    /// <param name="dateTime">The date time.</param>
    /// <param name="minutes">The minutes.</param>
    /// <returns></returns>
    public static DateTime SetMinutes(this DateTime dateTime, int minutes)
    {
        return dateTime.ResetMinutes()
            .AddMinutes(minutes);
    }

    /// <summary>
    /// Sets the seconds on a DateTime
    /// </summary>
    /// <param name="dateTime">The date time.</param>
    /// <param name="seconds">The seconds.</param>
    /// <returns></returns>
    public static DateTime SetSeconds(this DateTime dateTime, int seconds)
    {
        return dateTime.ResetSeconds()
            .AddSeconds(seconds);
    }

    /// <summary>
    /// Sets the milliseconds on a DateTime
    /// </summary>
    /// <param name="dateTime">The date time.</param>
    /// <param name="milliseconds">The milliseconds.</param>
    /// <remarks>Precision on a <see cref="DateTime"/> means this only works for values up to 999</remarks>
    /// <returns></returns>
    public static DateTime SetMilliseconds(this DateTime dateTime, double milliseconds)
    {
        return dateTime.ResetMilliseconds()
            .AddMilliseconds(milliseconds);
    }
}
