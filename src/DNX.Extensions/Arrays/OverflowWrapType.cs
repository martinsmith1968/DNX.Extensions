namespace DNX.Extensions.Arrays;

/// <summary>
/// Controls what happens when a shift is asked for more positions than the array has elements.
/// </summary>
/// <remarks>
/// Only applies when <c>by</c> is *beyond* the length of the array. A shift of exactly the length
/// is already meaningful - every element leaves and every slot takes the fill value - and is
/// unaffected by this setting.
/// </remarks>
public enum OverflowWrapType
{
    /// <summary>
    /// Treat a <c>by</c> beyond the length of the array as an error and throw
    /// <see cref="System.ArgumentOutOfRangeException"/>, naming <c>by</c>.
    /// </summary>
    /// <remarks>
    /// The default. Before 3.4 this also threw, but from inside
    /// <see cref="System.Array.Copy(System.Array, int, System.Array, int, int)"/>, reporting a
    /// negative <c>length</c> the caller never passed.
    /// </remarks>
    Reject = 0,

    /// <summary>
    /// Wrap <c>by</c> around the length of the array, taking it modulo the number of elements.
    /// </summary>
    /// <remarks>
    /// Note the consequence of modulo at exact multiples: on a three element array a <c>by</c> of
    /// 4 becomes 1, but a <c>by</c> of 6 becomes 0 and returns the array unchanged - while a
    /// <c>by</c> of 3 is not wrapped at all, being exactly the length, and still fills every slot.
    /// </remarks>
    Allow = 1
}
