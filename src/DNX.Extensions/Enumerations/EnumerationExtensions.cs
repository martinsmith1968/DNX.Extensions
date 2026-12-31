using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using DNX.Extensions.Exceptions;
using DNX.Extensions.Linq;
using DNX.Extensions.Reflection;
using DNX.Extensions.Strings;
using DNX.Extensions.Validation.BuiltInTypes;

namespace DNX.Extensions.Enumerations;

#nullable enable

/// <summary>
/// Enum Extensions
/// </summary>
public static class EnumerationExtensions
{
    /// <summary>
    /// Translate a given string to an enumeration value.
    /// May throw a translation exception
    /// </summary>
    /// <typeparam name="T">The enum type to translate to</typeparam>
    /// <param name="value">The string representation of an enum value of T</param>
    /// <returns>The result</returns>
    public static T ParseEnum<T>(this string value)
        where T : struct, Enum
    {
        return value.ParseEnum<T>(false);
    }

    /// <summary>
    /// Translate a given string to an enumeration value.
    /// May throw a translation exception
    /// </summary>
    /// <typeparam name="T">The enum type to translate to</typeparam>
    /// <param name="value">The string representation of an enum value of T</param>
    /// <param name="ignoreCase">if set to <c>true</c> ignore the case of item.</param>
    /// <returns>The result</returns>
    public static T ParseEnum<T>(this string value, bool ignoreCase)
        where T : struct, Enum
    {
        return (T)Enum.Parse(typeof(T), value, ignoreCase);
    }

    /// <summary>
    /// Attempt to safely translate a string to an enumeration value.
    /// If translation is not possible return a default value
    /// </summary>
    /// <typeparam name="T">The enum type to translate to</typeparam>
    /// <param name="value">The string representation of an enum value of T</param>
    /// <param name="defaultValue">The default value to return if translation cannot complete</param>
    /// <returns>T.</returns>
    /// <exception cref="EnumTypeException"></exception>
    public static T ParseEnumOrDefault<T>(this string value, T defaultValue)
        where T : struct, Enum
    {
        return value.ParseEnumOrDefault(false, defaultValue);
    }

    /// <summary>
    /// Attempt to safely translate a string to an enumeration value.
    /// If translation is not possible return a default value
    /// </summary>
    /// <typeparam name="T">The enum type to translate to</typeparam>
    /// <param name="value">The string representation of an enum value of T</param>
    /// <param name="ignoreCase">if set to <c>true</c> [ignore case].</param>
    /// <param name="defaultValue">The default value to return if translation cannot complete</param>
    /// <returns>T.</returns>
    /// <exception cref="EnumTypeException"></exception>
    public static T ParseEnumOrDefault<T>(this string value, bool ignoreCase, T defaultValue)
        where T : struct, Enum
    {
        return Enum.TryParse(value, ignoreCase, out T result)
            ? result :
            defaultValue;
    }

    /// <summary>
    /// Gets the specified attributes from an enum value
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="value">The value.</param>
    /// <returns>IList&lt;T&gt;.</returns>
    public static IList<T>? GetAttributes<T>(this Enum value)
    {
        return value.GetAttributes<T>(false);
    }

    /// <summary>
    /// Gets the specified attributes from an enum value
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="value">The value.</param>
    /// <param name="inherit">if set to <c>true</c> [inherit].</param>
    /// <returns>IList&lt;T&gt;.</returns>
    public static IList<T>? GetAttributes<T>(this Enum value, bool inherit)
    {
        var type = value.GetType();

        var memInfo = type.GetMember(value.ToString())
            .SingleOrDefault();

        var attributes = memInfo?.GetMemberAttributes<T>(inherit);

        return attributes;
    }

    /// <summary>
    /// Gets the specified attribute from an enum value
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="value">The value.</param>
    /// <returns>T.</returns>
    public static T? GetAttribute<T>(this Enum value)
    {
        return value.GetAttribute<T>(false);
    }

    /// <summary>
    /// Gets the specified attribute from an enum value
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="value">The value.</param>
    /// <param name="inherit">if set to <c>true</c> [inherit].</param>
    /// <returns>T.</returns>
    public static T? GetAttribute<T>(this Enum value, bool inherit)
    {
        var attributes = value.GetAttributes<T>(inherit);

        return attributes!.FirstOrDefault();
    }

    /// <summary>
    /// Gets the description property from the Description attribute from an enum value
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>System.String.</returns>
    public static string? GetDescription(this Enum value)
    {
        return value.GetDescription(false);
    }

    /// <summary>
    /// Gets the description property from the Description attribute from an enum value
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="inherit">if set to <c>true</c> [inherit].</param>
    /// <returns>System.String.</returns>
    public static string? GetDescription(this Enum value, bool inherit)
    {
        var descriptionAttributes = value.GetAttributes<DescriptionAttribute>(inherit);

        return descriptionAttributes.HasAny()
            ? descriptionAttributes.First().Description
            : null;
    }

    /// <summary>
    /// Gets the description of an enum value via Attribute or Name
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>System.String.</returns>
    public static string GetDescriptionOrName(this Enum value)
    {
        return value.GetDescriptionOrName(false);
    }
    /// <summary>
    /// </summary>
    /// <param name="value">The Enumeration</param>
    /// <param name="inherit">Whether inherited classes are interrogated</param>
    /// <returns>A string representing the friendly name</returns>
    public static string GetDescriptionOrName(this Enum value, bool inherit)
    {
        // CoalesceNullWith falls back to the name, so the result cannot be null.
        return value.GetDescription()
            .CoalesceNullWith(value.ToString())!;
    }

    /// <summary>
    /// Determines whether the specified enum value is a valid enum name.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="value">The enum value.</param>
    /// <returns><c>true</c> if the specified value is valid; otherwise, <c>false</c>.</returns>
    public static bool IsValidEnum<T>(this T value)
        where T : struct, Enum
    {
        return Convert.ToString(value).IsValidEnum<T>();
    }

    /// <summary>
    /// Determines whether the specified enum value is a valid enum name.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="value">The enum Name.</param>
    /// <returns><c>true</c> if the specified value is valid; otherwise, <c>false</c>.</returns>
    public static bool IsValidEnum<T>(this string? value)
        where T : struct, Enum
    {
        return value.IsValidEnum(typeof(T), false);
    }

    /// <summary>
    /// Determines whether the specified enum value is a valid enum name.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="value">The value.</param>
    /// <param name="ignoreCase">if set to <c>true</c> [ignore case].</param>
    /// <returns><c>true</c> if [is valid enum] [the specified ignore case]; otherwise, <c>false</c>.</returns>
    public static bool IsValidEnum<T>(this string value, bool ignoreCase)
        where T : struct, Enum
    {
        return value.IsValidEnum(typeof(T), ignoreCase);
    }

    /// <summary>
    /// Determines whether the text is a valid enum value of the specified enum type
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="type">The type.</param>
    /// <param name="ignoreCase">if set to <c>true</c> [ignore case].</param>
    /// <returns><c>true</c> if [is valid enum] [the specified type]; otherwise, <c>false</c>.</returns>
    /// <exception cref="System.ArgumentNullException">type</exception>
    /// <exception cref="EnumTypeException"></exception>
    public static bool IsValidEnum(this string? value, Type type, bool ignoreCase)
    {
        Guard.IsNotNull(type);

        if (!type.IsEnum)
        {
            throw new EnumTypeException(type);
        }

        var comparison = ignoreCase
            ? StringComparison.CurrentCultureIgnoreCase
            : StringComparison.CurrentCulture;

        var names = Enum.GetNames(type)
            .ToList();

        return names.Any(n => n.Equals(value, comparison));
    }

    /// <summary>
    /// Gets the max enum value.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <returns>T.</returns>
    /// <exception cref="EnumTypeException"></exception>
    public static T GetMaxValue<T>()
        where T : struct, Enum
    {
        return Enum.GetValues(typeof(T))
            .Cast<T>()
            .Max();
    }

    /// <summary>
    /// Gets the min enum value.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <returns>T.</returns>
    /// <exception cref="EnumTypeException"></exception>
    public static T GetMinValue<T>()
        where T : struct, Enum
    {
        return Enum.GetValues(typeof(T))
            .Cast<T>()
            .Min();
    }

    /// <summary>
    /// Determines whether [is value one of] [the specified args].
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="value">The value.</param>
    /// <param name="allowed">The allowed.</param>
    /// <returns><c>true</c> if [is value one of] [the specified args]; otherwise, <c>false</c>.</returns>
    public static bool IsValueOneOf<T>(this T value, params T[] allowed)
        where T : struct, Enum
    {
        return value.IsValueOneOf(allowed.ToList());
    }

    /// <summary>
    /// Determines whether [is value one of] [the specified args].
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="value">The value.</param>
    /// <param name="allowed">The allowed.</param>
    /// <returns><c>true</c> if [is value one of] [the specified args]; otherwise, <c>false</c>.</returns>
    /// <exception cref="EnumTypeException"></exception>
    public static bool IsValueOneOf<T>(this T value, IList<T> allowed)
        where T : struct, Enum
    {
        return allowed.Contains(value);
    }

    /// <summary>
    /// Sets the flag.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="value">The value.</param>
    /// <param name="flag">The flag.</param>
    /// <param name="set">if set to <c>true</c> [set].</param>
    /// <returns>T.</returns>
    public static T ManipulateFlag<T>(this Enum value, T flag, bool set)
        where T : struct, Enum
    {
        var underlyingType = Enum.GetUnderlyingType(value.GetType());

        // note: AsInt mean: math integer vs enum (not the c# int type)
        dynamic valueAsInt = Convert.ChangeType(value, underlyingType);
        dynamic flagAsInt = Convert.ChangeType(flag, underlyingType);

        if (set)
        {
            valueAsInt |= flagAsInt;
        }
        else
        {
            valueAsInt &= ~flagAsInt;
        }
        return (T)valueAsInt;
    }

    /// <summary>
    /// Sets the flag.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="value">The value.</param>
    /// <param name="flag">The flag.</param>
    /// <returns>T.</returns>
    public static T SetFlag<T>(this Enum value, T flag)
        where T : struct, Enum
    {
        return value.ManipulateFlag(flag, true);
    }

    /// <summary>
    /// Unsets the flag.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="value">The value.</param>
    /// <param name="flag">The flag.</param>
    /// <returns>T.</returns>
    public static T UnsetFlag<T>(this Enum value, T flag)
        where T : struct, Enum
    {
        return value.ManipulateFlag(flag, false);
    }

    /// <summary>
    /// Gets the set values of an Enum.
    /// </summary>
    /// <typeparam name="T">The Enum Type</typeparam>
    /// <param name="enumValue">The enum value.</param>
    /// <returns>Array of T.</returns>
    public static T[] GetSetValues<T>(this T enumValue)
        where T : struct, Enum
    {
        var values = Enum.GetValues(typeof(T))
            .Cast<T>()
            .Where(value => enumValue.HasFlag(value))
            .ToArray();

        return values;
    }

    /// <summary>
    /// Converts the entire enum to a dictionary with Name as the key
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <returns>IDictionary&lt;System.String, T&gt;.</returns>
    /// <exception cref="EnumTypeException"></exception>
    public static IDictionary<string, T> ToDictionaryByName<T>()
        where T : struct, Enum
    {
        var dictionary = Enum.GetValues(typeof(T))
            .Cast<T>()
            .Distinct()
            .ToDictionary(
                t => t.ToString(),
                t => t
                );

        return dictionary;
    }

    /// <summary>
    /// Converts the entire enum to a dictionary with Value as the key
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <returns>IDictionary&lt;T, System.String&gt;.</returns>
    /// <exception cref="EnumTypeException"></exception>
    public static IDictionary<T, string> ToDictionaryByValue<T>()
        where T : struct, Enum
    {
        var dictionary = Enum.GetValues(typeof(T))
            .Cast<T>()
            .Distinct()
            .ToDictionary(
                t => t,
                t => t.ToString()
                );

        return dictionary;
    }
}
