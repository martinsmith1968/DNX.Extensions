using System.Linq.Expressions;
using System.Reflection;
using DNX.Extensions.Validation.BuiltInTypes;
using Shouldly;
using Xunit;

namespace DNX.Extensions.Tests.Validation;

/// <summary>
/// Locks down which Guard checks are deprecated in favour of the BCL, and which are not.
/// </summary>
/// <remarks>
/// The attributes are applied under <c>#if NET8_0_OR_GREATER</c> in the source, and this test
/// project only targets net8.0 and net10.0, so they are expected to be present throughout. The
/// comparison checks come from a template, so these assertions also catch a regeneration that
/// silently drops them.
/// </remarks>
public class GuardObsoletionTests
{
    private const string NullChecksDiagnosticId = "DNXE001";
    private const string ComparisonsDiagnosticId = "DNXE002";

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

        if (parameterType.IsGenericType && parameterType.GetGenericTypeDefinition() == typeof(Expression<>))
        {
            return parameterType.GetGenericArguments()[0].GetGenericArguments()[0];
        }

        return parameterType;
    }

    private static ObsoleteAttribute Obsoletion(MethodInfo method) =>
        method.GetCustomAttribute<ObsoleteAttribute>();

    [Fact]
    public void Null_checks_the_BCL_covers_are_deprecated_as_DNXE001()
    {
        var methods = GuardMethods(DeprecatedNullCheckNames)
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
        var methods = GuardMethods(DeprecatedComparisonNames).ToList();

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
        var methods = GuardMethods(NeverDeprecatedNames).ToList();

        methods.ShouldNotBeEmpty();

        foreach (var method in methods)
        {
            Obsoletion(method).ShouldBeNull($"{method} has no BCL equivalent and should not be deprecated");
        }
    }
}
