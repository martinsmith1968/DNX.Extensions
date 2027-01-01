using System;
using System.Collections.Generic;
using System.Linq;
using DNX.Extensions.Validation.BuiltInTypes;

namespace DNX.Extensions.Arrays;

/// <summary>
/// Array Extensions
/// </summary>
public static class ArrayExtensions
{
    /// <summary>
    /// Determines whether the array is null or has no elements.
    /// </summary>
    /// <param name="input">The array to test.</param>
    /// <returns><c>true</c> if <paramref name="input"/> is null or empty; otherwise, <c>false</c>.</returns>
    public static bool IsNullOrEmpty(this Array input)
    {
        return input == null || input.Length == 0;
    }

    /// <summary>
    /// Resizes an array to <paramref name="length"/>, aligning the existing elements to the right.
    /// </summary>
    /// <typeparam name="T">The element type of the array.</typeparam>
    /// <param name="input">The array to pad.</param>
    /// <param name="length">The length of the array to return.</param>
    /// <returns>
    /// A new array of <paramref name="length"/> elements. If <paramref name="length"/> is the larger,
    /// the leading slots are left as <c>default(T)</c>; if it is the smaller, only the right-most
    /// <paramref name="length"/> elements are kept.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="input"/> is null.</exception>
    public static T[] PadLeft<T>(this T[] input, int length)
    {
        Guard.IsNotNull(input);

        var paddedArray = new T[length];
        var startIdx = length - input.Length;
        if (length >= input.Length)
        {
            Array.Copy(input, 0, paddedArray, startIdx, input.Length);
        }
        else
        {
            Array.Copy(input, Math.Abs(startIdx), paddedArray, 0, length);
        }

        return paddedArray;
    }

    /// <summary>
    /// Moves every element of an array towards the start, filling the slots vacated at the end.
    /// </summary>
    /// <typeparam name="T">The element type of the array.</typeparam>
    /// <param name="input">The array to shift.</param>
    /// <param name="by">The number of positions to move each element by.</param>
    /// <param name="fillValue">The value to put in the slots vacated at the end of the array.</param>
    /// <returns>
    /// A new array the same length as <paramref name="input"/>, or an empty array if
    /// <paramref name="input"/> is null or empty.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="by"/> is negative, or beyond the length of <paramref name="input"/>. Use the
    /// overload taking <see cref="NegativeAdjustmentType"/> and <see cref="OverflowWrapType"/> to
    /// accept either instead of rejecting it.
    /// </exception>
    public static T[] ShiftLeft<T>(this T[]? input, int by = 1, T fillValue = default!)
    {
        return Shift(input, by, fillValue, NegativeAdjustmentType.Reject, OverflowWrapType.Reject,
            towardsStart: true);
    }

    /// <summary>
    /// Moves every element of an array towards the start, filling the slots vacated at the end,
    /// choosing what happens when <paramref name="by"/> falls outside the array.
    /// </summary>
    /// <typeparam name="T">The element type of the array.</typeparam>
    /// <param name="input">The array to shift.</param>
    /// <param name="by">The number of positions to move each element by.</param>
    /// <param name="fillValue">The value to put in the slots vacated at the end of the array.</param>
    /// <param name="negativeAdjustment">
    /// What to do when <paramref name="by"/> is negative.
    /// <see cref="NegativeAdjustmentType.Allow"/> shifts right instead.
    /// </param>
    /// <param name="overflowWrap">
    /// What to do when <paramref name="by"/> is beyond the length of <paramref name="input"/>.
    /// Rejected by default; <see cref="OverflowWrapType.Allow"/> wraps it modulo the length.
    /// </param>
    /// <returns>
    /// A new array the same length as <paramref name="input"/>, or an empty array if
    /// <paramref name="input"/> is null or empty.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="by"/> is negative and <paramref name="negativeAdjustment"/> is
    /// <see cref="NegativeAdjustmentType.Reject"/>, or beyond the length of
    /// <paramref name="input"/> and <paramref name="overflowWrap"/> is
    /// <see cref="OverflowWrapType.Reject"/>.
    /// </exception>
    /// <remarks>
    /// <paramref name="negativeAdjustment"/> is required rather than optional so that this overload
    /// cannot be ambiguous with the three argument one, which is kept so that assemblies compiled
    /// against 3.3 and earlier keep binding. The consequence is that <paramref name="by"/> and
    /// <paramref name="fillValue"/> have to be passed explicitly to reach either option.
    /// </remarks>
    public static T[] ShiftLeft<T>(this T[]? input, int by, T fillValue,
        NegativeAdjustmentType negativeAdjustment,
        OverflowWrapType overflowWrap = OverflowWrapType.Reject)
    {
        return Shift(input, by, fillValue, negativeAdjustment, overflowWrap, towardsStart: true);
    }

    /// <summary>
    /// Moves every element of an array towards the end, filling the slots vacated at the start.
    /// </summary>
    /// <typeparam name="T">The element type of the array.</typeparam>
    /// <param name="input">The array to shift.</param>
    /// <param name="by">The number of positions to move each element by.</param>
    /// <param name="fillValue">The value to put in the slots vacated at the start of the array.</param>
    /// <returns>
    /// A new array the same length as <paramref name="input"/>, or an empty array if
    /// <paramref name="input"/> is null or empty.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="by"/> is negative, or beyond the length of <paramref name="input"/>. Use the
    /// overload taking <see cref="NegativeAdjustmentType"/> and <see cref="OverflowWrapType"/> to
    /// accept either instead of rejecting it.
    /// </exception>
    public static T[] ShiftRight<T>(this T[]? input, int by = 1, T fillValue = default!)
    {
        return Shift(input, by, fillValue, NegativeAdjustmentType.Reject, OverflowWrapType.Reject,
            towardsStart: false);
    }

    /// <summary>
    /// Moves every element of an array towards the end, filling the slots vacated at the start,
    /// choosing what happens when <paramref name="by"/> falls outside the array.
    /// </summary>
    /// <typeparam name="T">The element type of the array.</typeparam>
    /// <param name="input">The array to shift.</param>
    /// <param name="by">The number of positions to move each element by.</param>
    /// <param name="fillValue">The value to put in the slots vacated at the start of the array.</param>
    /// <param name="negativeAdjustment">
    /// What to do when <paramref name="by"/> is negative.
    /// <see cref="NegativeAdjustmentType.Allow"/> shifts left instead.
    /// </param>
    /// <param name="overflowWrap">
    /// What to do when <paramref name="by"/> is beyond the length of <paramref name="input"/>.
    /// Rejected by default; <see cref="OverflowWrapType.Allow"/> wraps it modulo the length.
    /// </param>
    /// <returns>
    /// A new array the same length as <paramref name="input"/>, or an empty array if
    /// <paramref name="input"/> is null or empty.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="by"/> is negative and <paramref name="negativeAdjustment"/> is
    /// <see cref="NegativeAdjustmentType.Reject"/>, or beyond the length of
    /// <paramref name="input"/> and <paramref name="overflowWrap"/> is
    /// <see cref="OverflowWrapType.Reject"/>.
    /// </exception>
    /// <remarks>
    /// <paramref name="negativeAdjustment"/> is required rather than optional so that this overload
    /// cannot be ambiguous with the three argument one, which is kept so that assemblies compiled
    /// against 3.3 and earlier keep binding. The consequence is that <paramref name="by"/> and
    /// <paramref name="fillValue"/> have to be passed explicitly to reach either option.
    /// </remarks>
    public static T[] ShiftRight<T>(this T[]? input, int by, T fillValue,
        NegativeAdjustmentType negativeAdjustment,
        OverflowWrapType overflowWrap = OverflowWrapType.Reject)
    {
        return Shift(input, by, fillValue, negativeAdjustment, overflowWrap, towardsStart: false);
    }

    /// <summary>
    /// The shared implementation behind both overloads of <c>ShiftLeft</c> and <c>ShiftRight</c>,
    /// so neither the two directions nor the two overloads can disagree about how <c>by</c> is
    /// validated or resolved.
    /// </summary>
    /// <remarks>
    /// <c>by</c> is resolved in <see cref="long"/> so that <see cref="int.MinValue"/>, whose
    /// magnitude has no <see cref="int"/> representation, is handled like any other negative value
    /// rather than overflowing on negation.
    /// </remarks>
    private static T[] Shift<T>(T[]? input, int by, T fillValue,
        NegativeAdjustmentType negativeAdjustment, OverflowWrapType overflowWrap, bool towardsStart)
    {
        if (input == null || input.Length == 0)
        {
            // Nothing to shift, and no length to validate by against - every by is equally
            // meaningless here, so none of them is singled out as an error.
            return [];
        }

        long resolved = by;

        if (resolved < 0)
        {
            if (negativeAdjustment == NegativeAdjustmentType.Reject)
            {
                throw new ArgumentOutOfRangeException(nameof(by), by,
                    "by must not be negative. Pass NegativeAdjustmentType.Allow to shift in the opposite direction instead.");
            }

            towardsStart = !towardsStart;
            resolved = -resolved;
        }

        if (resolved > input.Length)
        {
            if (overflowWrap == OverflowWrapType.Reject)
            {
                throw new ArgumentOutOfRangeException(nameof(by), by,
                    "by must not be greater than the length of the array. Pass OverflowWrapType.Allow to wrap it around the length instead.");
            }

            resolved %= input.Length;
        }

        var amount = (int)resolved;

        var shiftedArray = new T[input.Length];

        if (towardsStart)
        {
            Array.Copy(input, amount, shiftedArray, 0, input.Length - amount);

            for (var x = input.Length - amount; x < input.Length; ++x)
            {
                shiftedArray[x] = fillValue;
            }
        }
        else
        {
            Array.Copy(input, 0, shiftedArray, amount, input.Length - amount);

            for (var x = 0; x < amount; ++x)
            {
                shiftedArray[x] = fillValue;
            }
        }

        return shiftedArray;
    }

    /// <summary>
    /// Folds an array down to <paramref name="targetSize"/> elements by wrapping it around a buffer
    /// of that size and combining each element with the one already in its slot.
    /// </summary>
    /// <typeparam name="T">The element type of the array.</typeparam>
    /// <param name="inputArray">The array to reduce.</param>
    /// <param name="targetSize">The number of elements to reduce the array to.</param>
    /// <param name="method">
    /// Combines the value already in a slot with the next value arriving at it, and returns the
    /// value the slot should keep.
    /// </param>
    /// <returns>
    /// <paramref name="inputArray"/> itself if it already has <paramref name="targetSize"/> or fewer
    /// elements; otherwise a new array of <paramref name="targetSize"/> elements, where the element
    /// at index <c>i</c> of the input was combined into slot <c>i % targetSize</c>.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="inputArray"/> is null.</exception>
    public static T[] Reduce<T>(this T[] inputArray, int targetSize, Func<T, T, T> method)
    {
        Guard.IsNotNull(inputArray);

        if (inputArray.Length <= targetSize)
            return inputArray;

        var result = new List<T>(inputArray.Take(targetSize));

        for (var sourceIndex = targetSize; sourceIndex < inputArray.Length; ++sourceIndex)
        {
            var targetIndex = sourceIndex % targetSize;

            var value = method(result[targetIndex], inputArray[sourceIndex]);
            result[targetIndex] = value;
        }

        return result.ToArray();
    }
}
