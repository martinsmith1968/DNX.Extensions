using System;
using System.Collections.Generic;
using System.Linq;
using DNX.Extensions.Validation.BuiltInTypes;

namespace DNX.Extensions.Arrays;

#nullable enable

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
    /// <paramref name="input"/> is null.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="by"/> is negative, or greater than the length of <paramref name="input"/>.
    /// </exception>
    /// <remarks>
    /// <paramref name="by"/> is not validated here - an out-of-range value surfaces as whatever
    /// <see cref="Array.Copy(Array, int, Array, int, int)"/> throws, which names its own parameter
    /// rather than <c>by</c>.
    /// </remarks>
    public static T[] ShiftLeft<T>(this T[]? input, int by = 1, T fillValue = default!)
    {
        if (input == null)
        {
            return [];
        }

        var shiftedArray = new T[input.Length];
        Array.Copy(input, by, shiftedArray, 0, input.Length - by);

        for (var x = input.Length - by; x < input.Length; ++x)
        {
            shiftedArray[x] = fillValue;
        }

        return shiftedArray;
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
    /// <paramref name="input"/> is null.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="by"/> is greater than the length of <paramref name="input"/>.
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="by"/> is negative.</exception>
    /// <remarks>
    /// <paramref name="by"/> is not validated here - an out-of-range value surfaces as whatever
    /// <see cref="Array.Copy(Array, int, Array, int, int)"/> throws, which names its own parameter
    /// rather than <c>by</c>.
    /// </remarks>
    public static T[] ShiftRight<T>(this T[]? input, int by = 1, T fillValue = default!)
    {
        if (input == null)
        {
            return [];
        }

        var shiftedArray = new T[input.Length];
        Array.Copy(input, 0, shiftedArray, by, input.Length - by);

        for (var x = 0; x < by; ++x)
        {
            shiftedArray[x] = fillValue;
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
