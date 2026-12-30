using System.Linq.Expressions;
using System.Reflection;
using DNX.Extensions.Validation.BuiltInTypes;
using Shouldly;
using Xunit;

namespace DNX.Extensions.Tests.Validation;

/// <summary>
/// Locks down which Guard checks are deprecated, under which diagnostic id, and which are not.
/// </summary>
/// <remarks>
/// <para>
/// Two separate deprecations meet here, and they are asserted separately because they say different
/// things. DNXE001 / DNXE002 are about the <em>check</em> being covered by the BCL, and apply to the
/// value form on <c>net8.0</c>+; DNXE003 is about the <em>call shape</em> being superseded by the
/// value form, and applies to every expression overload on every target framework.
/// </para>
/// <para>
/// The DNXE001 / DNXE002 attributes are applied under <c>#if NET8_0_OR_GREATER</c> in the source,
/// and this test project only targets net8.0 and net10.0, so they are expected to be present
/// throughout. <c>IsBetween</c> comes from a template, so these assertions also catch a regeneration
/// that silently drops them.
/// </para>
/// </remarks>
public class GuardObsoletionTests
{
    private const string NullChecksDiagnosticId = "DNXE001";
    private const string ComparisonsDiagnosticId = "DNXE002";
    private const string ExpressionFormDiagnosticId = "DNXE003";

    private static readonly string[] DeprecatedNullCheckNames =
    [
        nameof(Guard.IsNotNull),
        nameof(Guard.IsNotNullOrEmpty),
        nameof(Guard.IsNotNullOrWhitespace)
    ];

    private static readonly string[] DeprecatedComparisonNames =
    [
        nameof(Guard.IsGreaterThan),
        nameof(Guard.IsGreaterThanOrEqualTo),
        nameof(Guard.IsLessThan),
        nameof(Guard.IsLessThanOrEqualTo)
    ];

    private static readonly string[] NeverDeprecatedNames =
    [
        nameof(Guard.IsTrue),
        nameof(Guard.IsFalse),
        nameof(Guard.IsBetween),
        nameof(Guard.IsValidEnum),
        nameof(Guard.IsEnumOneOf)
    ];

    private static IEnumerable<MethodInfo> AllGuardMethods() =>
        typeof(Guard)
            .GetMethods(BindingFlags.Public | BindingFlags.Static);

    private static IEnumerable<MethodInfo> GuardMethods(params string[] names) =>
        typeof(Guard)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Where(m => names.Contains(m.Name));

    /// <summary>
    /// The type being checked, whichever call shape the overload uses: the first parameter for the
    /// value form, or the result type of the lambda for the expression form.
    /// </summary>
    private static Type SubjectType(MethodInfo method)
    {
        var parameterType = method.GetParameters()[0].ParameterType;

        if (IsExpressionForm(method))
        {
            return parameterType.GetGenericArguments()[0].GetGenericArguments()[0];
        }

        return parameterType;
    }

    /// <summary>
    /// Whether the overload takes its argument as an <see cref="Expression{TDelegate}"/> rather than
    /// directly.
    /// </summary>
    private static bool IsExpressionForm(MethodInfo method)
    {
        var parameterType = method.GetParameters()[0].ParameterType;

        return parameterType.IsGenericType
            && parameterType.GetGenericTypeDefinition() == typeof(Expression<>);
    }

    private static ObsoleteAttribute Obsoletion(MethodInfo method) =>
        method.GetCustomAttribute<ObsoleteAttribute>();

    [Fact]
    public void Null_checks_the_BCL_covers_are_deprecated_as_DNXE001()
    {
        var methods = GuardMethods(DeprecatedNullCheckNames)
            .Where(m => !IsExpressionForm(m))
            // IsNotNullOrEmpty over IEnumerable<T> has no BCL equivalent, so it is not deprecated
            .Where(m => m.Name != nameof(Guard.IsNotNullOrEmpty) || SubjectType(m) == typeof(string))
            .ToList();

        methods.ShouldNotBeEmpty();

        foreach (var method in methods)
        {
            var obsoletion = Obsoletion(method);

            obsoletion.ShouldNotBeNull($"{method} should be deprecated");
            obsoletion.DiagnosticId.ShouldBe(NullChecksDiagnosticId, $"{method}");
            obsoletion.IsError.ShouldBeFalse($"{method}");
            obsoletion.Message.ShouldContain("ThrowIf");
        }
    }

    [Fact]
    public void IsNotNullOrEmpty_over_an_enumerable_is_not_deprecated()
    {
        var methods = GuardMethods(nameof(Guard.IsNotNullOrEmpty))
            .Where(m => !IsExpressionForm(m))
            .Where(m => SubjectType(m) != typeof(string))
            .ToList();

        methods.ShouldNotBeEmpty();

        foreach (var method in methods)
        {
            Obsoletion(method).ShouldBeNull($"{method} has no BCL equivalent and should not be deprecated");
        }
    }

    [Fact]
    public void Comparison_checks_the_BCL_covers_are_deprecated_as_DNXE002()
    {
        var methods = GuardMethods(DeprecatedComparisonNames)
            .Where(m => !IsExpressionForm(m))
            .ToList();

        methods.ShouldNotBeEmpty();

        foreach (var method in methods)
        {
            var obsoletion = Obsoletion(method);

            obsoletion.ShouldNotBeNull($"{method} should be deprecated");
            obsoletion.DiagnosticId.ShouldBe(ComparisonsDiagnosticId, $"{method}");
            obsoletion.IsError.ShouldBeFalse($"{method}");
            obsoletion.Message.ShouldContain("ArgumentOutOfRangeException.ThrowIf");
        }
    }

    [Fact]
    public void Comparison_checks_are_a_single_generic_method_each()
    {
        // These were 192 generated methods - 4 checks x 3 call shapes x 16 types - before the
        // IComparable<T> constraint let one method cover every type, Guid included.
        var methods = GuardMethods(DeprecatedComparisonNames).ToList();

        methods.Count.ShouldBe(12, "4 checks x 3 call shapes, generic over T");

        foreach (var method in methods)
        {
            method.IsGenericMethodDefinition.ShouldBeTrue($"{method}");

            var typeParameters = method.GetGenericArguments();
            typeParameters.Length.ShouldBe(1, $"{method}");

            typeParameters[0]
                .GetGenericParameterConstraints()
                .ShouldContain(typeof(IComparable<>).MakeGenericType(typeParameters[0]), $"{method}");
        }
    }

    [Fact]
    public void Checks_with_no_BCL_equivalent_are_not_deprecated()
    {
        var methods = GuardMethods(NeverDeprecatedNames)
            .Where(m => !IsExpressionForm(m))
            .ToList();

        methods.ShouldNotBeEmpty();

        foreach (var method in methods)
        {
            Obsoletion(method).ShouldBeNull($"{method} has no BCL equivalent and should not be deprecated");
        }
    }

    [Fact]
    public void Every_expression_overload_is_deprecated_as_DNXE003()
    {
        var methods = AllGuardMethods()
            .Where(IsExpressionForm)
            .ToList();

        // 25 hand-written, plus 4 IsBetween overloads for each of the 16 built-in types.
        methods.Count.ShouldBe(89);

        foreach (var method in methods)
        {
            var obsoletion = Obsoletion(method);

            obsoletion.ShouldNotBeNull($"{method} should be deprecated in favour of the value form");
            obsoletion.DiagnosticId.ShouldBe(ExpressionFormDiagnosticId, $"{method}");
            obsoletion.IsError.ShouldBeFalse($"{method}");
            obsoletion.Message.ShouldContain("CallerArgumentExpression");
        }
    }

    [Fact]
    public void An_expression_overload_carries_only_the_call_shape_deprecation()
    {
        // The two deprecations are deliberately not stacked: [Obsolete] is not AllowMultiple, and
        // the migration is a ladder - move to the value form first (DNXE003, on every target
        // framework), and only then consider the BCL (DNXE001 / DNXE002, net8.0+). So an expression
        // overload of a BCL-covered check carries DNXE003, and not the BCL id.
        var methods = GuardMethods([.. DeprecatedNullCheckNames, .. DeprecatedComparisonNames])
            .Where(IsExpressionForm)
            .ToList();

        methods.ShouldNotBeEmpty();

        foreach (var method in methods)
        {
            Obsoletion(method).DiagnosticId.ShouldBe(ExpressionFormDiagnosticId, $"{method}");
        }
    }

    [Fact]
    public void An_expression_overload_that_compiles_the_lambda_says_so()
    {
        // The cost differs by overload and the message has to match: the forms taking the value
        // alongside the expression never call Compile, so they do not carry its measured cost.
        foreach (var method in AllGuardMethods().Where(IsExpressionForm))
        {
            var parameters = method.GetParameters();
            var takesTheValueToo = parameters.Length > 1 && parameters[1].Name == "val";
            var message = Obsoletion(method).Message;

            message.Contains("compiles a fresh lambda").ShouldBe(!takesTheValueToo, $"{method}");
            message.Contains("does not compile the expression").ShouldBe(takesTheValueToo, $"{method}");
        }
    }
}
