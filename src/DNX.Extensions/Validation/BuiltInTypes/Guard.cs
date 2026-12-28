using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using DNX.Extensions.Linq;
using DNX.Extensions.Reflection;

// ReSharper disable InvertIf

namespace DNX.Extensions.Validation.BuiltInTypes;

/// <summary>
/// Guard Extensions.
/// </summary>
/// <remarks>
/// <para>
/// Every check comes in a value form, which captures the argument name with
/// <see cref="CallerArgumentExpressionAttribute"/>, and an expression form, which recovers it from an
/// expression tree at run time. Prefer the value form - see <c>docs/Validation.md</c>.
/// </para>
/// <para>
/// On <c>net8.0</c> and later, the checks the BCL now covers are deprecated in favour of it:
/// the null / empty / whitespace checks as DNXE001, and the four comparisons as DNXE002.
/// They stay in place for <c>netstandard2.0</c> consumers, which have no framework equivalent.
/// </para>
/// </remarks>
public static partial class Guard
{
    /// <summary>
    /// Ensures the specified value is true.
    /// </summary>
    /// <param name="val">The value.</param>
    /// <param name="paramName">The argument name, captured from the call site. Pass explicitly only to override it.</param>
    /// <exception cref="System.ArgumentOutOfRangeException"></exception>
    public static void IsTrue(bool val, [CallerArgumentExpression(nameof(val))] string paramName = null)
    {
        if (val)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(
            paramName,
            false,
            $"{paramName} must be true"
        );
    }

    /// <summary>
    /// Ensures the specified exp is true.
    /// </summary>
    /// <param name="exp">The exp.</param>
    public static void IsTrue(Expression<Func<bool>> exp)
    {
        IsTrue(exp, exp.Compile().Invoke());
    }

    /// <summary>
    /// Ensures the specified exp is true.
    /// </summary>
    /// <param name="exp">The exp.</param>
    /// <param name="val">The value.</param>
    /// <exception cref="System.ArgumentOutOfRangeException"></exception>
    public static void IsTrue(Expression<Func<bool>> exp, bool val)
    {
        IsTrue(val, ExpressionExtensions.GetMemberName(exp));
    }

    /// <summary>
    /// Ensures the specified value is false.
    /// </summary>
    /// <param name="val">The value.</param>
    /// <param name="paramName">The argument name, captured from the call site. Pass explicitly only to override it.</param>
    /// <exception cref="System.ArgumentOutOfRangeException"></exception>
    public static void IsFalse(bool val, [CallerArgumentExpression(nameof(val))] string paramName = null)
    {
        if (!val)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(
            paramName,
            true,
            $"{paramName} must be false"
        );
    }

    /// <summary>
    /// Ensures the specified exp is false.
    /// </summary>
    /// <param name="exp">The exp.</param>
    public static void IsFalse(Expression<Func<bool>> exp)
    {
        IsFalse(exp, exp.Compile().Invoke());
    }

    /// <summary>
    /// Ensures the specified exp is false.
    /// </summary>
    /// <param name="exp">The exp.</param>
    /// <param name="val">The value.</param>
    /// <exception cref="System.ArgumentOutOfRangeException"></exception>
    public static void IsFalse(Expression<Func<bool>> exp, bool val)
    {
        IsFalse(val, ExpressionExtensions.GetMemberName(exp));
    }

    /// <summary>
    /// Ensures the specified value is not null
    /// </summary>
    /// <typeparam name="T">Any reference type</typeparam>
    /// <param name="val">The value.</param>
    /// <param name="paramName">The argument name, captured from the call site. Pass explicitly only to override it.</param>
    /// <exception cref="System.ArgumentNullException"></exception>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardIsNotNull, false, DiagnosticId = Obsoletions.GuardNullChecksDiagId, UrlFormat = Obsoletions.UrlFormat)]
#endif
    public static void IsNotNull<T>(T val, [CallerArgumentExpression(nameof(val))] string paramName = null)
        where T : class
    {
        if (val == null)
        {
            throw new ArgumentNullException(
                paramName,
                $"{paramName} must not be null"
            );
        }
    }

    /// <summary>
    /// Ensures the specified exp is not null
    /// </summary>
    /// <typeparam name="T">Any reference type</typeparam>
    /// <param name="exp">The linq expression of the argument to check</param>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardIsNotNull, false, DiagnosticId = Obsoletions.GuardNullChecksDiagId, UrlFormat = Obsoletions.UrlFormat)]
#endif
    public static void IsNotNull<T>(Expression<Func<T>> exp)
        where T : class
    {
        IsNotNull(exp, exp.Compile().Invoke());
    }

    /// <summary>
    /// Ensures the specified exp is not null
    /// </summary>
    /// <typeparam name="T">Any reference type</typeparam>
    /// <param name="exp">The linq expression of the argument to check</param>
    /// <param name="val">value of argument in exp</param>
    /// <remarks>Use this if you are not happy that the expression exp will be invoked more than once by your method.</remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardIsNotNull, false, DiagnosticId = Obsoletions.GuardNullChecksDiagId, UrlFormat = Obsoletions.UrlFormat)]
#endif
    public static void IsNotNull<T>(Expression<Func<T>> exp, T val)
        where T : class
    {
        IsNotNull(val, ExpressionExtensions.GetMemberName(exp));
    }

    /// <summary>
    /// Ensures the specified value is not null or empty
    /// </summary>
    /// <param name="val">The value.</param>
    /// <param name="paramName">The argument name, captured from the call site. Pass explicitly only to override it.</param>
    /// <exception cref="System.ArgumentException"></exception>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardIsNotNullOrEmpty, false, DiagnosticId = Obsoletions.GuardNullChecksDiagId, UrlFormat = Obsoletions.UrlFormat)]
#endif
    public static void IsNotNullOrEmpty(string val, [CallerArgumentExpression(nameof(val))] string paramName = null)
    {
        if (string.IsNullOrEmpty(val))
        {
            throw new ArgumentException(
                $"{paramName} must not be null or empty", paramName
            );
        }
    }

    /// <summary>
    /// Ensures the specified exp is not null or empty
    /// </summary>
    /// <param name="exp">The linq expression of the argument to check</param>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardIsNotNullOrEmpty, false, DiagnosticId = Obsoletions.GuardNullChecksDiagId, UrlFormat = Obsoletions.UrlFormat)]
#endif
    public static void IsNotNullOrEmpty(Expression<Func<string>> exp)
    {
        IsNotNullOrEmpty(exp, exp.Compile().Invoke());
    }

    /// <summary>
    /// Ensures the specified exp is not null or empty
    /// </summary>
    /// <param name="exp">The linq expression of the argument to check</param>
    /// <param name="val">value of argument in exp</param>
    /// <remarks>Use this if you are not happy that the expression exp will be invoked more than once by your method.</remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardIsNotNullOrEmpty, false, DiagnosticId = Obsoletions.GuardNullChecksDiagId, UrlFormat = Obsoletions.UrlFormat)]
#endif
    public static void IsNotNullOrEmpty(Expression<Func<string>> exp, string val)
    {
        IsNotNullOrEmpty(val, ExpressionExtensions.GetMemberName(exp));
    }

    /// <summary>
    /// Ensures the specified value is not null or empty
    /// </summary>
    /// <typeparam name="T">The element type of the enumerable</typeparam>
    /// <param name="val">The value.</param>
    /// <param name="paramName">The argument name, captured from the call site. Pass explicitly only to override it.</param>
    /// <exception cref="System.ArgumentException"></exception>
    public static void IsNotNullOrEmpty<T>(IEnumerable<T> val, [CallerArgumentExpression(nameof(val))] string paramName = null)
    {
        if (!val.HasAny())
        {
            throw new ArgumentException(
                $"{paramName} must not be null or empty", paramName
            );
        }
    }

    /// <summary>
    /// Ensures the specified exp is not null or empty
    /// </summary>
    /// <typeparam name="T">The element type of the enumerable</typeparam>
    /// <param name="exp">The linq expression of the argument to check</param>
    public static void IsNotNullOrEmpty<T>(Expression<Func<IEnumerable<T>>> exp)
    {
        IsNotNullOrEmpty(exp, exp.Compile().Invoke());
    }

    /// <summary>
    /// Ensures the specified exp is not null or empty
    /// </summary>
    /// <typeparam name="T">The element type of the enumerable</typeparam>
    /// <param name="exp">The linq expression of the argument to check</param>
    /// <param name="val">value of argument in exp</param>
    /// <remarks>Use this if you are not happy that the expression exp will be invoked more than once by your method.</remarks>
    public static void IsNotNullOrEmpty<T>(Expression<Func<IEnumerable<T>>> exp, IEnumerable<T> val)
    {
        IsNotNullOrEmpty(val, ExpressionExtensions.GetMemberName(exp));
    }

    /// <summary>
    /// Ensures the specified value is not null or whitespace
    /// </summary>
    /// <param name="val">The value.</param>
    /// <param name="paramName">The argument name, captured from the call site. Pass explicitly only to override it.</param>
    /// <exception cref="System.ArgumentException"></exception>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardIsNotNullOrWhitespace, false, DiagnosticId = Obsoletions.GuardNullChecksDiagId, UrlFormat = Obsoletions.UrlFormat)]
#endif
    public static void IsNotNullOrWhitespace(string val, [CallerArgumentExpression(nameof(val))] string paramName = null)
    {
        if (string.IsNullOrWhiteSpace(val))
        {
            throw new ArgumentException(
                $"{paramName} must not be null or whitespace", paramName
            );
        }
    }

    /// <summary>
    /// Ensures the specified exp is not null or whitespace
    /// </summary>
    /// <param name="exp">The linq expression of the argument to check</param>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardIsNotNullOrWhitespace, false, DiagnosticId = Obsoletions.GuardNullChecksDiagId, UrlFormat = Obsoletions.UrlFormat)]
#endif
    public static void IsNotNullOrWhitespace(Expression<Func<string>> exp)
    {
        IsNotNullOrWhitespace(exp, exp.Compile().Invoke());
    }

    /// <summary>
    /// Ensures the specified exp is not null or whitespace
    /// </summary>
    /// <param name="exp">The linq expression of the argument to check</param>
    /// <param name="val">value of argument in exp</param>
    /// <remarks>Use this if you are not happy that the expression exp will be invoked more than once by your method.</remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardIsNotNullOrWhitespace, false, DiagnosticId = Obsoletions.GuardNullChecksDiagId, UrlFormat = Obsoletions.UrlFormat)]
#endif
    public static void IsNotNullOrWhitespace(Expression<Func<string>> exp, string val)
    {
        IsNotNullOrWhitespace(val, ExpressionExtensions.GetMemberName(exp));
    }
}
