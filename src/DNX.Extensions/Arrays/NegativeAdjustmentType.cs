namespace DNX.Extensions.Arrays;

/// <summary>
/// Controls what happens when a shift is asked for a negative number of positions.
/// </summary>
/// <remarks>
/// Only applies when <c>by</c> is below zero. A shift of zero or more is unaffected, so the choice
/// makes no difference to the great majority of calls.
/// </remarks>
public enum NegativeAdjustmentType
{
    /// <summary>
    /// Treat a negative <c>by</c> as an error and throw
    /// <see cref="System.ArgumentOutOfRangeException"/>, naming <c>by</c>.
    /// </summary>
    /// <remarks>
    /// The default. Before 3.4 a negative <c>by</c> also threw, but from inside
    /// <see cref="System.Array.Copy(System.Array, int, System.Array, int, int)"/> - naming its
    /// parameters rather than <c>by</c>, and with the two shift directions disagreeing on the
    /// exception type.
    /// </remarks>
    Reject = 0,

    /// <summary>
    /// Shift in the opposite direction instead, by the magnitude of <c>by</c>, so
    /// <c>ShiftLeft(-2)</c> behaves as <c>ShiftRight(2)</c> and vice versa.
    /// </summary>
    /// <remarks>
    /// The reversed shift is itself still subject to <see cref="OverflowWrapType"/>, so a magnitude
    /// beyond the length of the array is resolved by that setting rather than by this one.
    /// </remarks>
    Allow = 1
}
