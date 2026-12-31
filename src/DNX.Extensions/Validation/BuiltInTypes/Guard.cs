using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using DNX.Extensions.Linq;
using DNX.Extensions.Reflection;

// ReSharper disable InvertIf

namespace DNX.Extensions.Validation.BuiltInTypes;

#nullable enable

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
    public static void IsTrue(bool val, [CallerArgumentExpression(nameof(val))] string? paramName = null)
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
    /// <remarks>
    /// Prefer the value form, which captures the argument name with
    /// <c>[CallerArgumentExpression]</c> at compile time. This overload compiles a fresh lambda
    /// on every call - measured at ~104,000 ns and ~4,351 B per guard clause, against
    /// sub-nanosecond and no allocation for the value form. See <c>docs/Validation.md</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardExpressionForm, false, DiagnosticId = Obsoletions.GuardExpressionFormDiagId, UrlFormat = Obsoletions.UrlFormat)]
#else
    [Obsolete(Obsoletions.GuardExpressionForm)]
#endif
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
    /// <remarks>
    /// Prefer the value form, which captures the argument name with
    /// <c>[CallerArgumentExpression]</c> at compile time. This overload does not compile
    /// <paramref name="exp"/>, so it avoids the ~104,000 ns the single-argument form costs, but
    /// the caller still allocates an expression tree and the name is read by reflection.
    /// See <c>docs/Validation.md</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardExpressionFormWithValue, false, DiagnosticId = Obsoletions.GuardExpressionFormDiagId, UrlFormat = Obsoletions.UrlFormat)]
#else
    [Obsolete(Obsoletions.GuardExpressionFormWithValue)]
#endif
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
    public static void IsFalse(bool val, [CallerArgumentExpression(nameof(val))] string? paramName = null)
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
    /// <remarks>
    /// Prefer the value form, which captures the argument name with
    /// <c>[CallerArgumentExpression]</c> at compile time. This overload compiles a fresh lambda
    /// on every call - measured at ~104,000 ns and ~4,351 B per guard clause, against
    /// sub-nanosecond and no allocation for the value form. See <c>docs/Validation.md</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardExpressionForm, false, DiagnosticId = Obsoletions.GuardExpressionFormDiagId, UrlFormat = Obsoletions.UrlFormat)]
#else
    [Obsolete(Obsoletions.GuardExpressionForm)]
#endif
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
    /// <remarks>
    /// Prefer the value form, which captures the argument name with
    /// <c>[CallerArgumentExpression]</c> at compile time. This overload does not compile
    /// <paramref name="exp"/>, so it avoids the ~104,000 ns the single-argument form costs, but
    /// the caller still allocates an expression tree and the name is read by reflection.
    /// See <c>docs/Validation.md</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardExpressionFormWithValue, false, DiagnosticId = Obsoletions.GuardExpressionFormDiagId, UrlFormat = Obsoletions.UrlFormat)]
#else
    [Obsolete(Obsoletions.GuardExpressionFormWithValue)]
#endif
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
    public static void IsNotNull<T>([NotNull] T? val, [CallerArgumentExpression(nameof(val))] string? paramName = null)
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
    /// <remarks>
    /// Prefer the value form, which captures the argument name with
    /// <c>[CallerArgumentExpression]</c> at compile time. This overload compiles a fresh lambda
    /// on every call - measured at ~104,000 ns and ~4,351 B per guard clause, against
    /// sub-nanosecond and no allocation for the value form. See <c>docs/Validation.md</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardExpressionForm, false, DiagnosticId = Obsoletions.GuardExpressionFormDiagId, UrlFormat = Obsoletions.UrlFormat)]
#else
    [Obsolete(Obsoletions.GuardExpressionForm)]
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
    /// <remarks>
    /// <para>
    /// Use this if you are not happy that the expression exp will be invoked more than once by your method.
    /// </para>
    /// <para>
    /// Prefer the value form, which captures the argument name with
    /// <c>[CallerArgumentExpression]</c> at compile time. This overload does not compile
    /// <paramref name="exp"/>, so it avoids the ~104,000 ns the single-argument form costs, but
    /// the caller still allocates an expression tree and the name is read by reflection.
    /// See <c>docs/Validation.md</c>.
    /// </para>
    /// </remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardExpressionFormWithValue, false, DiagnosticId = Obsoletions.GuardExpressionFormDiagId, UrlFormat = Obsoletions.UrlFormat)]
#else
    [Obsolete(Obsoletions.GuardExpressionFormWithValue)]
#endif
    public static void IsNotNull<T>(Expression<Func<T>> exp, [NotNull] T? val)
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
    public static void IsNotNullOrEmpty([NotNull] string? val, [CallerArgumentExpression(nameof(val))] string? paramName = null)
    {
        // The null test is redundant beside string.IsNullOrEmpty, and is here so the
        // [NotNull] post-condition is provable on netstandard2.0, whose reference assembly
        // does not annotate it.
        if (val == null || string.IsNullOrEmpty(val))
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
    /// <remarks>
    /// Prefer the value form, which captures the argument name with
    /// <c>[CallerArgumentExpression]</c> at compile time. This overload compiles a fresh lambda
    /// on every call - measured at ~104,000 ns and ~4,351 B per guard clause, against
    /// sub-nanosecond and no allocation for the value form. See <c>docs/Validation.md</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardExpressionForm, false, DiagnosticId = Obsoletions.GuardExpressionFormDiagId, UrlFormat = Obsoletions.UrlFormat)]
#else
    [Obsolete(Obsoletions.GuardExpressionForm)]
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
    /// <remarks>
    /// <para>
    /// Use this if you are not happy that the expression exp will be invoked more than once by your method.
    /// </para>
    /// <para>
    /// Prefer the value form, which captures the argument name with
    /// <c>[CallerArgumentExpression]</c> at compile time. This overload does not compile
    /// <paramref name="exp"/>, so it avoids the ~104,000 ns the single-argument form costs, but
    /// the caller still allocates an expression tree and the name is read by reflection.
    /// See <c>docs/Validation.md</c>.
    /// </para>
    /// </remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardExpressionFormWithValue, false, DiagnosticId = Obsoletions.GuardExpressionFormDiagId, UrlFormat = Obsoletions.UrlFormat)]
#else
    [Obsolete(Obsoletions.GuardExpressionFormWithValue)]
#endif
    public static void IsNotNullOrEmpty(Expression<Func<string>> exp, [NotNull] string? val)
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
    public static void IsNotNullOrEmpty<T>([NotNull] IEnumerable<T>? val, [CallerArgumentExpression(nameof(val))] string? paramName = null)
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
    /// <remarks>
    /// Prefer the value form, which captures the argument name with
    /// <c>[CallerArgumentExpression]</c> at compile time. This overload compiles a fresh lambda
    /// on every call - measured at ~104,000 ns and ~4,351 B per guard clause, against
    /// sub-nanosecond and no allocation for the value form. See <c>docs/Validation.md</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardExpressionForm, false, DiagnosticId = Obsoletions.GuardExpressionFormDiagId, UrlFormat = Obsoletions.UrlFormat)]
#else
    [Obsolete(Obsoletions.GuardExpressionForm)]
#endif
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
    /// <remarks>
    /// <para>
    /// Use this if you are not happy that the expression exp will be invoked more than once by your method.
    /// </para>
    /// <para>
    /// Prefer the value form, which captures the argument name with
    /// <c>[CallerArgumentExpression]</c> at compile time. This overload does not compile
    /// <paramref name="exp"/>, so it avoids the ~104,000 ns the single-argument form costs, but
    /// the caller still allocates an expression tree and the name is read by reflection.
    /// See <c>docs/Validation.md</c>.
    /// </para>
    /// </remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardExpressionFormWithValue, false, DiagnosticId = Obsoletions.GuardExpressionFormDiagId, UrlFormat = Obsoletions.UrlFormat)]
#else
    [Obsolete(Obsoletions.GuardExpressionFormWithValue)]
#endif
    public static void IsNotNullOrEmpty<T>(Expression<Func<IEnumerable<T>>> exp, [NotNull] IEnumerable<T>? val)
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
    public static void IsNotNullOrWhitespace([NotNull] string? val, [CallerArgumentExpression(nameof(val))] string? paramName = null)
    {
        // The null test is redundant beside string.IsNullOrWhiteSpace, and is here so the
        // [NotNull] post-condition is provable on netstandard2.0, whose reference assembly
        // does not annotate it.
        if (val == null || string.IsNullOrWhiteSpace(val))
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
    /// <remarks>
    /// Prefer the value form, which captures the argument name with
    /// <c>[CallerArgumentExpression]</c> at compile time. This overload compiles a fresh lambda
    /// on every call - measured at ~104,000 ns and ~4,351 B per guard clause, against
    /// sub-nanosecond and no allocation for the value form. See <c>docs/Validation.md</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardExpressionForm, false, DiagnosticId = Obsoletions.GuardExpressionFormDiagId, UrlFormat = Obsoletions.UrlFormat)]
#else
    [Obsolete(Obsoletions.GuardExpressionForm)]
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
    /// <remarks>
    /// <para>
    /// Use this if you are not happy that the expression exp will be invoked more than once by your method.
    /// </para>
    /// <para>
    /// Prefer the value form, which captures the argument name with
    /// <c>[CallerArgumentExpression]</c> at compile time. This overload does not compile
    /// <paramref name="exp"/>, so it avoids the ~104,000 ns the single-argument form costs, but
    /// the caller still allocates an expression tree and the name is read by reflection.
    /// See <c>docs/Validation.md</c>.
    /// </para>
    /// </remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardExpressionFormWithValue, false, DiagnosticId = Obsoletions.GuardExpressionFormDiagId, UrlFormat = Obsoletions.UrlFormat)]
#else
    [Obsolete(Obsoletions.GuardExpressionFormWithValue)]
#endif
    public static void IsNotNullOrWhitespace(Expression<Func<string>> exp, [NotNull] string? val)
    {
        IsNotNullOrWhitespace(val, ExpressionExtensions.GetMemberName(exp));
    }

    /// <summary>
    /// Ensures the value is greater than the specified minimum
    /// </summary>
    /// <typeparam name="T">Any type that can be compared with itself</typeparam>
    /// <param name="val">The value.</param>
    /// <param name="min">The minimum.</param>
    /// <param name="paramName">The argument name, captured from the call site. Pass explicitly only to override it.</param>
    /// <exception cref="System.ArgumentOutOfRangeException"></exception>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardIsGreaterThan, false, DiagnosticId = Obsoletions.GuardComparisonsDiagId, UrlFormat = Obsoletions.UrlFormat)]
#endif
    public static void IsGreaterThan<T>(T val, T min, [CallerArgumentExpression(nameof(val))] string? paramName = null)
        where T : struct, IComparable<T>
    {
        if (val.CompareTo(min) > 0)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(
            paramName,
            val,
            string.Format("{0} must be greater than {1}",
                paramName,
                min
            )
        );
    }

    /// <summary>
    /// Ensures the expression evaluates to greater than the specified minimum
    /// </summary>
    /// <typeparam name="T">Any type that can be compared with itself</typeparam>
    /// <param name="exp">The linq expression of the argument to check</param>
    /// <param name="min">The minimum.</param>
    /// <remarks>
    /// Prefer the value form, which captures the argument name with
    /// <c>[CallerArgumentExpression]</c> at compile time. This overload compiles a fresh lambda
    /// on every call - measured at ~104,000 ns and ~4,351 B per guard clause, against
    /// sub-nanosecond and no allocation for the value form. See <c>docs/Validation.md</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardExpressionForm, false, DiagnosticId = Obsoletions.GuardExpressionFormDiagId, UrlFormat = Obsoletions.UrlFormat)]
#else
    [Obsolete(Obsoletions.GuardExpressionForm)]
#endif
    public static void IsGreaterThan<T>(Expression<Func<T>> exp, T min)
        where T : struct, IComparable<T>
    {
        IsGreaterThan(exp, exp.Compile().Invoke(), min);
    }

    /// <summary>
    /// Ensures the expression and corresponding value evaluates to greater than the specified minimum
    /// </summary>
    /// <typeparam name="T">Any type that can be compared with itself</typeparam>
    /// <param name="exp">The linq expression of the argument to check</param>
    /// <param name="val">value of argument in exp</param>
    /// <param name="min">The minimum.</param>
    /// <exception cref="System.ArgumentOutOfRangeException"></exception>
    /// <remarks>
    /// Prefer the value form, which captures the argument name with
    /// <c>[CallerArgumentExpression]</c> at compile time. This overload does not compile
    /// <paramref name="exp"/>, so it avoids the ~104,000 ns the single-argument form costs, but
    /// the caller still allocates an expression tree and the name is read by reflection.
    /// See <c>docs/Validation.md</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardExpressionFormWithValue, false, DiagnosticId = Obsoletions.GuardExpressionFormDiagId, UrlFormat = Obsoletions.UrlFormat)]
#else
    [Obsolete(Obsoletions.GuardExpressionFormWithValue)]
#endif
    public static void IsGreaterThan<T>(Expression<Func<T>> exp, T val, T min)
        where T : struct, IComparable<T>
    {
        IsGreaterThan(val, min, ExpressionExtensions.GetMemberName(exp));
    }

    /// <summary>
    /// Ensures the value is greater than or equal to the specified minimum
    /// </summary>
    /// <typeparam name="T">Any type that can be compared with itself</typeparam>
    /// <param name="val">The value.</param>
    /// <param name="min">The minimum.</param>
    /// <param name="paramName">The argument name, captured from the call site. Pass explicitly only to override it.</param>
    /// <exception cref="System.ArgumentOutOfRangeException"></exception>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardIsGreaterThanOrEqualTo, false, DiagnosticId = Obsoletions.GuardComparisonsDiagId, UrlFormat = Obsoletions.UrlFormat)]
#endif
    public static void IsGreaterThanOrEqualTo<T>(T val, T min, [CallerArgumentExpression(nameof(val))] string? paramName = null)
        where T : struct, IComparable<T>
    {
        if (val.CompareTo(min) >= 0)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(
            paramName,
            val,
            string.Format("{0} must be greater than or equal to {1}",
                paramName,
                min
            )
        );
    }

    /// <summary>
    /// Ensures the expression evaluates to greater than or equal to the specified minimum
    /// </summary>
    /// <typeparam name="T">Any type that can be compared with itself</typeparam>
    /// <param name="exp">The linq expression of the argument to check</param>
    /// <param name="min">The minimum.</param>
    /// <remarks>
    /// Prefer the value form, which captures the argument name with
    /// <c>[CallerArgumentExpression]</c> at compile time. This overload compiles a fresh lambda
    /// on every call - measured at ~104,000 ns and ~4,351 B per guard clause, against
    /// sub-nanosecond and no allocation for the value form. See <c>docs/Validation.md</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardExpressionForm, false, DiagnosticId = Obsoletions.GuardExpressionFormDiagId, UrlFormat = Obsoletions.UrlFormat)]
#else
    [Obsolete(Obsoletions.GuardExpressionForm)]
#endif
    public static void IsGreaterThanOrEqualTo<T>(Expression<Func<T>> exp, T min)
        where T : struct, IComparable<T>
    {
        IsGreaterThanOrEqualTo(exp, exp.Compile().Invoke(), min);
    }

    /// <summary>
    /// Ensures the expression and corresponding value evaluates to greater than or equal to the specified minimum
    /// </summary>
    /// <typeparam name="T">Any type that can be compared with itself</typeparam>
    /// <param name="exp">The linq expression of the argument to check</param>
    /// <param name="val">value of argument in exp</param>
    /// <param name="min">The minimum.</param>
    /// <exception cref="System.ArgumentOutOfRangeException"></exception>
    /// <remarks>
    /// Prefer the value form, which captures the argument name with
    /// <c>[CallerArgumentExpression]</c> at compile time. This overload does not compile
    /// <paramref name="exp"/>, so it avoids the ~104,000 ns the single-argument form costs, but
    /// the caller still allocates an expression tree and the name is read by reflection.
    /// See <c>docs/Validation.md</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardExpressionFormWithValue, false, DiagnosticId = Obsoletions.GuardExpressionFormDiagId, UrlFormat = Obsoletions.UrlFormat)]
#else
    [Obsolete(Obsoletions.GuardExpressionFormWithValue)]
#endif
    public static void IsGreaterThanOrEqualTo<T>(Expression<Func<T>> exp, T val, T min)
        where T : struct, IComparable<T>
    {
        IsGreaterThanOrEqualTo(val, min, ExpressionExtensions.GetMemberName(exp));
    }

    /// <summary>
    /// Ensures the value is less than the specified maximum
    /// </summary>
    /// <typeparam name="T">Any type that can be compared with itself</typeparam>
    /// <param name="val">The value.</param>
    /// <param name="max">The maximum.</param>
    /// <param name="paramName">The argument name, captured from the call site. Pass explicitly only to override it.</param>
    /// <exception cref="System.ArgumentOutOfRangeException"></exception>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardIsLessThan, false, DiagnosticId = Obsoletions.GuardComparisonsDiagId, UrlFormat = Obsoletions.UrlFormat)]
#endif
    public static void IsLessThan<T>(T val, T max, [CallerArgumentExpression(nameof(val))] string? paramName = null)
        where T : struct, IComparable<T>
    {
        if (val.CompareTo(max) < 0)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(
            paramName,
            val,
            string.Format("{0} must be less than {1}",
                paramName,
                max
            )
        );
    }

    /// <summary>
    /// Ensures the expression evaluates to less than the specified maximum
    /// </summary>
    /// <typeparam name="T">Any type that can be compared with itself</typeparam>
    /// <param name="exp">The linq expression of the argument to check</param>
    /// <param name="max">The maximum.</param>
    /// <remarks>
    /// Prefer the value form, which captures the argument name with
    /// <c>[CallerArgumentExpression]</c> at compile time. This overload compiles a fresh lambda
    /// on every call - measured at ~104,000 ns and ~4,351 B per guard clause, against
    /// sub-nanosecond and no allocation for the value form. See <c>docs/Validation.md</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardExpressionForm, false, DiagnosticId = Obsoletions.GuardExpressionFormDiagId, UrlFormat = Obsoletions.UrlFormat)]
#else
    [Obsolete(Obsoletions.GuardExpressionForm)]
#endif
    public static void IsLessThan<T>(Expression<Func<T>> exp, T max)
        where T : struct, IComparable<T>
    {
        IsLessThan(exp, exp.Compile().Invoke(), max);
    }

    /// <summary>
    /// Ensures the expression and corresponding value evaluates to less than the specified maximum
    /// </summary>
    /// <typeparam name="T">Any type that can be compared with itself</typeparam>
    /// <param name="exp">The linq expression of the argument to check</param>
    /// <param name="val">value of argument in exp</param>
    /// <param name="max">The maximum.</param>
    /// <exception cref="System.ArgumentOutOfRangeException"></exception>
    /// <remarks>
    /// Prefer the value form, which captures the argument name with
    /// <c>[CallerArgumentExpression]</c> at compile time. This overload does not compile
    /// <paramref name="exp"/>, so it avoids the ~104,000 ns the single-argument form costs, but
    /// the caller still allocates an expression tree and the name is read by reflection.
    /// See <c>docs/Validation.md</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardExpressionFormWithValue, false, DiagnosticId = Obsoletions.GuardExpressionFormDiagId, UrlFormat = Obsoletions.UrlFormat)]
#else
    [Obsolete(Obsoletions.GuardExpressionFormWithValue)]
#endif
    public static void IsLessThan<T>(Expression<Func<T>> exp, T val, T max)
        where T : struct, IComparable<T>
    {
        IsLessThan(val, max, ExpressionExtensions.GetMemberName(exp));
    }

    /// <summary>
    /// Ensures the value is less than or equal to the specified maximum
    /// </summary>
    /// <typeparam name="T">Any type that can be compared with itself</typeparam>
    /// <param name="val">The value.</param>
    /// <param name="max">The maximum.</param>
    /// <param name="paramName">The argument name, captured from the call site. Pass explicitly only to override it.</param>
    /// <exception cref="System.ArgumentOutOfRangeException"></exception>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardIsLessThanOrEqualTo, false, DiagnosticId = Obsoletions.GuardComparisonsDiagId, UrlFormat = Obsoletions.UrlFormat)]
#endif
    public static void IsLessThanOrEqualTo<T>(T val, T max, [CallerArgumentExpression(nameof(val))] string? paramName = null)
        where T : struct, IComparable<T>
    {
        if (val.CompareTo(max) <= 0)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(
            paramName,
            val,
            string.Format("{0} must be less than or equal to {1}",
                paramName,
                max
            )
        );
    }

    /// <summary>
    /// Ensures the expression evaluates to less than or equal to the specified maximum
    /// </summary>
    /// <typeparam name="T">Any type that can be compared with itself</typeparam>
    /// <param name="exp">The linq expression of the argument to check</param>
    /// <param name="max">The maximum.</param>
    /// <remarks>
    /// Prefer the value form, which captures the argument name with
    /// <c>[CallerArgumentExpression]</c> at compile time. This overload compiles a fresh lambda
    /// on every call - measured at ~104,000 ns and ~4,351 B per guard clause, against
    /// sub-nanosecond and no allocation for the value form. See <c>docs/Validation.md</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardExpressionForm, false, DiagnosticId = Obsoletions.GuardExpressionFormDiagId, UrlFormat = Obsoletions.UrlFormat)]
#else
    [Obsolete(Obsoletions.GuardExpressionForm)]
#endif
    public static void IsLessThanOrEqualTo<T>(Expression<Func<T>> exp, T max)
        where T : struct, IComparable<T>
    {
        IsLessThanOrEqualTo(exp, exp.Compile().Invoke(), max);
    }

    /// <summary>
    /// Ensures the expression and corresponding value evaluates to less than or equal to the specified maximum
    /// </summary>
    /// <typeparam name="T">Any type that can be compared with itself</typeparam>
    /// <param name="exp">The linq expression of the argument to check</param>
    /// <param name="val">value of argument in exp</param>
    /// <param name="max">The maximum.</param>
    /// <exception cref="System.ArgumentOutOfRangeException"></exception>
    /// <remarks>
    /// Prefer the value form, which captures the argument name with
    /// <c>[CallerArgumentExpression]</c> at compile time. This overload does not compile
    /// <paramref name="exp"/>, so it avoids the ~104,000 ns the single-argument form costs, but
    /// the caller still allocates an expression tree and the name is read by reflection.
    /// See <c>docs/Validation.md</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [Obsolete(Obsoletions.GuardExpressionFormWithValue, false, DiagnosticId = Obsoletions.GuardExpressionFormDiagId, UrlFormat = Obsoletions.UrlFormat)]
#else
    [Obsolete(Obsoletions.GuardExpressionFormWithValue)]
#endif
    public static void IsLessThanOrEqualTo<T>(Expression<Func<T>> exp, T val, T max)
        where T : struct, IComparable<T>
    {
        IsLessThanOrEqualTo(val, max, ExpressionExtensions.GetMemberName(exp));
    }
}
