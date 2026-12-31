using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using DNX.Extensions.Enumerations;
using DNX.Extensions.Reflection;

namespace DNX.Extensions.Validation.BuiltInTypes;

#nullable enable

public static partial class Guard
{
    /// <summary>
    /// Ensures the value is a valid Enum value
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="val">The value.</param>
    /// <param name="paramName">The argument name, captured from the call site. Pass explicitly only to override it.</param>
    /// <exception cref="ArgumentException"></exception>
    public static void IsValidEnum<T>(T val, [CallerArgumentExpression(nameof(val))] string? paramName = null)
        where T : struct, Enum
    {
        if (val.IsValidEnum())
        {
            return;
        }

        throw new ArgumentException(
            $"{paramName} must be a valid {typeof(T).Name} value", paramName
        );
    }

    /// <summary>
    /// Ensures the expression is a valid Enum value
    /// </summary>
    /// <typeparam name="T"></typeparam>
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
    public static void IsValidEnum<T>(this Expression<Func<T>> exp)
        where T : struct, Enum
    {
        exp.IsValidEnum(exp.Compile().Invoke());
    }

    /// <summary>
    /// Ensures the expression is a valid Enum value
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="exp">The exp.</param>
    /// <param name="val">The value.</param>
    /// <exception cref="ArgumentException"></exception>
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
    public static void IsValidEnum<T>(this Expression<Func<T>> exp, T val)
        where T : struct, Enum
    {
        IsValidEnum(val, ExpressionExtensions.GetMemberName(exp));
    }

    /// <summary>
    /// Ensures the value is one of the allowed Enum values
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="val">The value.</param>
    /// <param name="allowed">The allowed.</param>
    /// <param name="paramName">The argument name, captured from the call site. Pass explicitly only to override it.</param>
    /// <remarks>
    /// There is no <c>params</c> form of this overload: a <c>params</c> array has to be the last
    /// parameter, which leaves nowhere to put the optional captured argument name. Pass a
    /// collection expression instead - <c>Guard.IsEnumOneOf(status, [Status.Pending, Status.Active])</c>.
    /// </remarks>
    /// <exception cref="ArgumentException"></exception>
    public static void IsEnumOneOf<T>(T val, IList<T> allowed, [CallerArgumentExpression(nameof(val))] string? paramName = null)
        where T : struct, Enum
    {
        if (!val.IsValueOneOf(allowed))
        {
            var allowedValues = allowed
                .Select(a => Convert.ToString(a));

            throw new ArgumentException(
                $"{paramName} must be an allowed {typeof(T).Name} value: {string.Join(",", allowedValues)}",
                paramName
            );
        }
    }

    /// <summary>
    /// Ensures the expression is a valid Enum value
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="exp">The exp.</param>
    /// <param name="allowed">The allowed.</param>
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
    public static void IsEnumOneOf<T>(this Expression<Func<T>> exp, params T[] allowed)
        where T : struct, Enum
    {
        exp.IsEnumOneOf(exp.Compile().Invoke(), allowed);
    }

    /// <summary>
    /// Ensures the expression is a valid Enum value
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="exp">The exp.</param>
    /// <param name="allowed">The allowed.</param>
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
    public static void IsEnumOneOf<T>(this Expression<Func<T>> exp, IList<T> allowed)
        where T : struct, Enum
    {
        exp.IsEnumOneOf(exp.Compile().Invoke(), allowed);
    }

    /// <summary>
    /// Ensures the expression is a valid Enum value
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="exp">The exp.</param>
    /// <param name="val">The value.</param>
    /// <param name="allowed">The allowed.</param>
    /// <exception cref="ArgumentException"></exception>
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
    public static void IsEnumOneOf<T>(this Expression<Func<T>> exp, T val, IList<T> allowed)
        where T : struct, Enum
    {
        IsEnumOneOf(val, allowed, ExpressionExtensions.GetMemberName(exp));
    }
}
