namespace DNX.Extensions.DateTimes;

#nullable enable

/// <summary>
/// Controls what happens when setting the day, month or year of a <see cref="System.DateTime"/>
/// would land on a day the resulting month does not have - 31 April, or 29 February in a non-leap
/// year.
/// </summary>
/// <remarks>
/// Only applies when the requested day is beyond the end of the resulting month. A request that
/// already fits is unaffected, so the choice makes no difference to the great majority of calls.
/// </remarks>
public enum DayOverflowType
{
    /// <summary>
    /// Clamp to the last day of the resulting month, keeping the result inside it.
    /// 31 March set to February gives 28 February, in a non-leap year.
    /// </summary>
    /// <remarks>The default, and the only behaviour available before 3.2.</remarks>
    Constrain = 0,

    /// <summary>
    /// Roll into the following month by however many days fall outside the resulting month.
    /// 31 March set to February gives 3 March, being three days past the 28th.
    /// </summary>
    OverflowFull = 1,

    /// <summary>
    /// Roll into the following month by as few days as possible, landing on its first day however
    /// far outside the resulting month the request fell. 31 March set to February gives 1 March.
    /// </summary>
    OverflowMinimal = 2
}
