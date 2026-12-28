using DNX.Extensions.Conversion;
using DNX.Extensions.Maths;
using DNX.Extensions.Maths.BuiltInTypes;
using DNX.Extensions.Validation.BuiltInTypes;
using Shouldly;
using Xunit;

namespace DNX.Extensions.Tests.Validation;

/// <summary>
/// Pins the ordering <c>Guard</c> and <c>Maths</c> apply to <see cref="Guid"/>, using the values
/// where the two candidate orderings disagree.
/// </summary>
/// <remarks>
/// <para>
/// Until v3.0 both ordered Guids through <c>ToBigInteger()</c>, a signed little-endian read of
/// <see cref="Guid.ToByteArray()"/>. A Guid whose final byte had its high bit set therefore read as
/// negative and sorted below <see cref="Guid.Empty"/> - roughly half of all values from
/// <see cref="Guid.NewGuid"/>. They now order through <see cref="IComparable{T}"/>, which is what
/// <c>OrderBy</c>, <c>Array.Sort</c>, <c>SortedSet&lt;Guid&gt;</c> and the BCL guard clauses give.
/// </para>
/// <para>
/// The generated per-type tests only exercise small positive values, where the two orderings agree,
/// so they never pinned this either way. These cases are the ones that tell them apart.
/// </para>
/// </remarks>
public class GuardGuidOrderingTests
{
    /// <summary>
    /// Reads as -2 through <c>ToBigInteger()</c>, and as the largest possible Guid but one through
    /// <see cref="IComparable{T}"/>.
    /// </summary>
    private static readonly Guid HighBitSet = Guid.Parse("ffffffff-ffff-ffff-ffff-fffffffffffe");

    /// <summary>
    /// Differ only in bytes that <c>ToBigInteger()</c> and <see cref="IComparable{T}"/> rank in
    /// opposite orders of significance.
    /// </summary>
    private static readonly Guid FirstFieldFive = Guid.Parse("00000005-0000-0000-0000-000000000000");
    private static readonly Guid LastByteOne = Guid.Parse("00000000-0000-0000-0000-000000000001");

    [Fact]
    public void A_Guid_with_the_high_bit_set_is_greater_than_Empty()
    {
        // The regression this release fixes: these used to throw.
        Should.NotThrow(() => Guard.IsGreaterThan(HighBitSet, Guid.Empty));
        Should.NotThrow(() => Guard.IsGreaterThanOrEqualTo(HighBitSet, Guid.Empty));
        Should.NotThrow(() => Guard.IsLessThan(Guid.Empty, HighBitSet));
        Should.NotThrow(() => Guard.IsLessThanOrEqualTo(Guid.Empty, HighBitSet));

        Should.Throw<ArgumentOutOfRangeException>(() => Guard.IsLessThan(HighBitSet, Guid.Empty));
        Should.Throw<ArgumentOutOfRangeException>(() => Guard.IsGreaterThan(Guid.Empty, HighBitSet));
    }

    [Fact]
    public void A_Guid_with_the_high_bit_set_still_reads_as_negative_through_ToBigInteger()
    {
        // ToBigInteger is unchanged - it is a conversion, and is simply no longer used to order.
        HighBitSet.ToBigInteger().ShouldBeLessThan(0);
        HighBitSet.ToBigInteger().ToGuid().ShouldBe(HighBitSet);
    }

    [Fact]
    public void Guid_ordering_matches_IComparable_rather_than_the_byte_array_as_an_integer()
    {
        // ToBigInteger makes LastByteOne the larger; IComparable<Guid> makes FirstFieldFive larger.
        LastByteOne.ToBigInteger().ShouldBeGreaterThan(FirstFieldFive.ToBigInteger());
        FirstFieldFive.CompareTo(LastByteOne).ShouldBeGreaterThan(0);

        Should.NotThrow(() => Guard.IsGreaterThan(FirstFieldFive, LastByteOne));
        Should.Throw<ArgumentOutOfRangeException>(() => Guard.IsGreaterThan(LastByteOne, FirstFieldFive));
    }

    [Fact]
    public void Guid_ordering_agrees_with_the_framework_sort_order()
    {
        var guids = new[] { HighBitSet, Guid.Empty, FirstFieldFive, LastByteOne };

        var sorted = guids.OrderBy(g => g).ToArray();

        // Every adjacent pair must satisfy the guard, or Guard disagrees with OrderBy.
        for (var i = 1; i < sorted.Length; ++i)
        {
            var lower = sorted[i - 1];
            var higher = sorted[i];

            Should.NotThrow(() => Guard.IsGreaterThan(higher, lower), $"{higher} should be greater than {lower}");
        }
    }

    [Fact]
    public void Maths_IsBetween_uses_the_same_ordering()
    {
        FirstFieldFive.IsBetween(Guid.Empty, HighBitSet).ShouldBeTrue();
        LastByteOne.IsBetween(Guid.Empty, HighBitSet).ShouldBeTrue();

        // Exclusive of its own bounds.
        Guid.Empty.IsBetween(Guid.Empty, HighBitSet, IsBetweenBoundsType.ExcludeLowerAndUpper).ShouldBeFalse();
        Guid.Empty.IsBetween(Guid.Empty, HighBitSet).ShouldBeTrue();

        // Would have been false while HighBitSet sorted below Guid.Empty.
        HighBitSet.IsBetween(Guid.Empty, HighBitSet).ShouldBeTrue();
    }

    [Fact]
    public void Maths_bounds_use_the_same_ordering()
    {
        MathsGuidExtensions.GetLowerBound(HighBitSet, Guid.Empty, true).ShouldBe(Guid.Empty);
        MathsGuidExtensions.GetUpperBound(HighBitSet, Guid.Empty, true).ShouldBe(HighBitSet);

        MathsGuidExtensions.GetLowerBound(LastByteOne, FirstFieldFive, true).ShouldBe(LastByteOne);
        MathsGuidExtensions.GetUpperBound(LastByteOne, FirstFieldFive, true).ShouldBe(FirstFieldFive);
    }

    [Fact]
    public void Random_Guids_are_not_systematically_ordered_below_Empty()
    {
        // Guid.NewGuid() sets the deciding byte at random, so under the old ordering about half of
        // these failed. Under IComparable<Guid> none of them can, Guid.Empty being the lowest value.
        for (var i = 0; i < 500; ++i)
        {
            var guid = Guid.NewGuid();

            Should.NotThrow(() => Guard.IsGreaterThan(guid, Guid.Empty), $"{guid} should be greater than empty");
        }
    }
}
