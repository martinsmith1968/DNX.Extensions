using DNX.Extensions.Arrays;
using Shouldly;
using Xunit;

// ReSharper disable UseUtf8StringLiteral

namespace DNX.Extensions.Tests.Arrays;

public class ArrayExtensionsTests(ITestOutputHelper outputHelper)
{
    [Theory]
    [InlineData("2,3,4", false)]
    [InlineData("", true)]
    [InlineData(null, true)]
    public void Test_IsNullOrEmpty(string byteArray, bool isEmpty)
    {
        var bytes = byteArray?.Split(",", StringSplitOptions.RemoveEmptyEntries)
            .Select(x => Convert.ToByte(x))
            .ToArray();

        bytes.IsNullOrEmpty().ShouldBe(isEmpty);
    }

    [Fact]
    public void Test_PadLeft_when_greater_than_existing_array_length()
    {
        var values = "1,2,3,4,5,6".Split(",").ToArray();

        var result = values.PadLeft(8);

        values.Length.ShouldBe(6);
        result.Length.ShouldBe(8);

        for (var i = 1; i <= result.Length; ++i)
        {
            outputHelper.WriteLine($"Index: {i}");
            result[^i].ShouldBe(i > values.Length ? default : values[^i]);
        }
    }

    [Fact]
    public void Test_PadLeft_when_less_than_existing_array_length()
    {
        var values = "1,2,3,4,5,6".Split(",").ToArray();

        // Act
        var result = values.PadLeft(4);

        // Assert
        values.Length.ShouldBe(6);
        result.Length.ShouldBe(4);

        for (var i = 1; i <= result.Length; ++i)
        {
            outputHelper.WriteLine($"Index: {i}");
            result[^i].ShouldBe(values[^i]);
        }
    }

    [Fact]
    public void Test_PadLeft_null_array()
    {
        string[] values = null;

        var ex = Should.Throw<ArgumentNullException>(() => values.PadLeft(4));

        ex.ParamName.ShouldBe("input");
    }

    public class ShiftLeft
    {
        [Fact]
        public void Test_ShiftLeft_defaults_populated_array()
        {
            var values = "1,2,3,4,5,6".Split(",").ToArray();
            string[] expected = ["2", "3", "4", "5", "6", null];

            // Act
            var result = values.ShiftLeft();

            // Assert
            result.Length.ShouldBe(values.Length);
            result.ShouldBeEquivalentTo(expected);
        }

        [Fact]
        public void Test_ShiftLeft_by_number_populated_array()
        {
            var values = "1,2,3,4,5,6".Split(",").ToArray();
            string[] expected = ["4", "5", "6", null, null, null];

            // Act
            var result = values.ShiftLeft(by: 3);

            // Assert
            result.Length.ShouldBe(values.Length);
            result.ShouldBeEquivalentTo(expected);
        }

        [Fact]
        public void Test_ShiftLeft_with_fill_value_populated_array()
        {
            var values = "1,2,3,4,5,6".Split(",").ToArray();
            string[] expected = ["3", "4", "5", "6", "0", "0"];

            // Act
            var result = values.ShiftLeft(by: 2, fillValue: "0");

            // Assert
            result.Length.ShouldBe(values.Length);
            result.ShouldBeEquivalentTo(expected);
        }

        [Fact]
        public void Test_ShiftLeft_null_array()
        {
            string[] values = null;

            var result = values.ShiftLeft();

            result.ShouldNotBeNull();
            result.Length.ShouldBe(0);
        }

        [Fact]
        public void Test_ShiftLeft_empty_array_is_empty_for_any_by()
        {
            // An empty array has no length to validate by against, so no by is singled out as an
            // error - including one that would be rejected on a populated array.
            string[] values = [];

            Should.NotThrow(() => values.ShiftLeft(by: 5));

            values.ShiftLeft(by: 5).Length.ShouldBe(0);
            values.ShiftLeft(by: -5).Length.ShouldBe(0);
        }

        [Fact]
        public void Test_ShiftLeft_by_the_whole_length_fills_every_slot()
        {
            // Pinned because OverflowWrapType.Allow must not wrap this one - by equals the length
            // rather than exceeding it, so it is already meaningful and stays as it is.
            var values = "1,2,3".Split(",").ToArray();

            values.ShiftLeft(by: 3, fillValue: "0").ShouldBeEquivalentTo(new[] { "0", "0", "0" });
            values.ShiftLeft(by: 3, fillValue: "0",
                    negativeAdjustment: NegativeAdjustmentType.Reject,
                    overflowWrap: OverflowWrapType.Allow)
                .ShouldBeEquivalentTo(new[] { "0", "0", "0" });
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(-3)]
        [InlineData(int.MinValue)]
        public void Test_ShiftLeft_rejects_a_negative_by_by_default(int by)
        {
            var values = "1,2,3".Split(",").ToArray();

            var ex = Should.Throw<ArgumentOutOfRangeException>(() => values.ShiftLeft(by: by));

            ex.ParamName.ShouldBe("by");
            ex.ActualValue.ShouldBe(by);
            ex.Message.ShouldContain("must not be negative");
            ex.Message.ShouldContain(nameof(NegativeAdjustmentType.Allow));
        }

        [Theory]
        [InlineData(4)]
        [InlineData(7)]
        [InlineData(int.MaxValue)]
        public void Test_ShiftLeft_rejects_a_by_beyond_the_length_by_default(int by)
        {
            var values = "1,2,3".Split(",").ToArray();

            var ex = Should.Throw<ArgumentOutOfRangeException>(() => values.ShiftLeft(by: by));

            ex.ParamName.ShouldBe("by");
            ex.ActualValue.ShouldBe(by);
            ex.Message.ShouldContain("must not be greater than the length");
            ex.Message.ShouldContain(nameof(OverflowWrapType.Allow));
        }

        [Theory]
        [InlineData(-1, "0,1,2")]
        [InlineData(-2, "0,0,1")]
        [InlineData(-3, "0,0,0")]
        public void Test_ShiftLeft_with_negative_allowed_shifts_right(int by, string expected)
        {
            var values = "1,2,3".Split(",").ToArray();

            var result = values.ShiftLeft(by: by, fillValue: "0",
                negativeAdjustment: NegativeAdjustmentType.Allow);

            result.ShouldBeEquivalentTo(expected.Split(",").ToArray());
            result.ShouldBeEquivalentTo(values.ShiftRight(by: -by, fillValue: "0"));
        }

        [Theory]
        [InlineData(4, "2,3,0")]
        [InlineData(6, "1,2,3")]
        [InlineData(7, "2,3,0")]
        public void Test_ShiftLeft_with_overflow_allowed_wraps_modulo_the_length(int by, string expected)
        {
            var values = "1,2,3".Split(",").ToArray();

            var result = values.ShiftLeft(by: by, fillValue: "0",
                negativeAdjustment: NegativeAdjustmentType.Reject,
                overflowWrap: OverflowWrapType.Allow);

            result.ShouldBeEquivalentTo(expected.Split(",").ToArray());
            result.ShouldBeEquivalentTo(values.ShiftLeft(by: by % values.Length, fillValue: "0"));
        }
    }

    public class ShiftRight
    {
        [Fact]
        public void Test_ShiftRight_defaults_populated_array()
        {
            var values = "1,2,3,4,5,6".Split(",").ToArray();
            string[] expected = [null, "1", "2", "3", "4", "5"];

            // Act
            var result = values.ShiftRight();

            // Assert
            result.Length.ShouldBe(values.Length);
            result.ShouldBeEquivalentTo(expected);
        }

        [Fact]
        public void Test_ShiftRight_by_number_populated_array()
        {
            var values = "1,2,3,4,5,6".Split(",").ToArray();
            string[] expected = [null, null, null, "1", "2", "3"];

            // Act
            var result = values.ShiftRight(by: 3);

            // Assert
            result.Length.ShouldBe(values.Length);
            result.ShouldBeEquivalentTo(expected);
        }

        [Fact]
        public void Test_ShiftRight_with_fill_value_populated_array()
        {
            var values = "1,2,3,4,5,6".Split(",").ToArray();
            string[] expected = ["0", "0", "1", "2", "3", "4"];

            // Act
            var result = values.ShiftRight(by: 2, fillValue: "0");

            // Assert
            result.Length.ShouldBe(values.Length);
            result.ShouldBeEquivalentTo(expected);
        }

        [Fact]
        public void Test_ShiftRight_null_array()
        {
            string[] values = null;

            var result = values.ShiftRight();

            result.ShouldNotBeNull();
            result.Length.ShouldBe(0);
        }

        [Fact]
        public void Test_ShiftRight_empty_array_is_empty_for_any_by()
        {
            string[] values = [];

            Should.NotThrow(() => values.ShiftRight(by: 5));

            values.ShiftRight(by: 5).Length.ShouldBe(0);
            values.ShiftRight(by: -5).Length.ShouldBe(0);
        }

        [Fact]
        public void Test_ShiftRight_by_the_whole_length_fills_every_slot()
        {
            var values = "1,2,3".Split(",").ToArray();

            values.ShiftRight(by: 3, fillValue: "0").ShouldBeEquivalentTo(new[] { "0", "0", "0" });
            values.ShiftRight(by: 3, fillValue: "0",
                    negativeAdjustment: NegativeAdjustmentType.Reject,
                    overflowWrap: OverflowWrapType.Allow)
                .ShouldBeEquivalentTo(new[] { "0", "0", "0" });
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(-3)]
        [InlineData(int.MinValue)]
        public void Test_ShiftRight_rejects_a_negative_by_by_default(int by)
        {
            var values = "1,2,3".Split(",").ToArray();

            var ex = Should.Throw<ArgumentOutOfRangeException>(() => values.ShiftRight(by: by));

            ex.ParamName.ShouldBe("by");
            ex.ActualValue.ShouldBe(by);
            ex.Message.ShouldContain("must not be negative");
            ex.Message.ShouldContain(nameof(NegativeAdjustmentType.Allow));
        }

        [Theory]
        [InlineData(4)]
        [InlineData(7)]
        [InlineData(int.MaxValue)]
        public void Test_ShiftRight_rejects_a_by_beyond_the_length_by_default(int by)
        {
            var values = "1,2,3".Split(",").ToArray();

            var ex = Should.Throw<ArgumentOutOfRangeException>(() => values.ShiftRight(by: by));

            ex.ParamName.ShouldBe("by");
            ex.ActualValue.ShouldBe(by);
            ex.Message.ShouldContain("must not be greater than the length");
            ex.Message.ShouldContain(nameof(OverflowWrapType.Allow));
        }

        [Theory]
        [InlineData(-1, "2,3,0")]
        [InlineData(-2, "3,0,0")]
        [InlineData(-3, "0,0,0")]
        public void Test_ShiftRight_with_negative_allowed_shifts_left(int by, string expected)
        {
            var values = "1,2,3".Split(",").ToArray();

            var result = values.ShiftRight(by: by, fillValue: "0",
                negativeAdjustment: NegativeAdjustmentType.Allow);

            result.ShouldBeEquivalentTo(expected.Split(",").ToArray());
            result.ShouldBeEquivalentTo(values.ShiftLeft(by: -by, fillValue: "0"));
        }

        [Theory]
        [InlineData(4, "0,1,2")]
        [InlineData(6, "1,2,3")]
        [InlineData(7, "0,1,2")]
        public void Test_ShiftRight_with_overflow_allowed_wraps_modulo_the_length(int by, string expected)
        {
            var values = "1,2,3".Split(",").ToArray();

            var result = values.ShiftRight(by: by, fillValue: "0",
                negativeAdjustment: NegativeAdjustmentType.Reject,
                overflowWrap: OverflowWrapType.Allow);

            result.ShouldBeEquivalentTo(expected.Split(",").ToArray());
            result.ShouldBeEquivalentTo(values.ShiftRight(by: by % values.Length, fillValue: "0"));
        }
    }

    public class ShiftArgumentHandling
    {
        [Theory]
        [InlineData(-1)]
        [InlineData(4)]
        public void Both_directions_agree_on_the_exception_for_the_same_bad_by(int by)
        {
            // Before 3.4 they did not: ShiftLeft(-1) threw ArgumentOutOfRangeException naming
            // sourceIndex, while ShiftRight(-1) threw ArgumentException claiming the source array
            // "was not long enough" - blaming the array for a bad argument.
            var values = "1,2,3".Split(",").ToArray();

            var left = Should.Throw<ArgumentOutOfRangeException>(() => values.ShiftLeft(by: by));
            var right = Should.Throw<ArgumentOutOfRangeException>(() => values.ShiftRight(by: by));

            left.GetType().ShouldBe(right.GetType());
            left.ParamName.ShouldBe(right.ParamName);
            left.ParamName.ShouldBe("by");
            left.Message.ShouldBe(right.Message);
        }

        [Fact]
        public void No_message_names_an_Array_Copy_parameter()
        {
            // The old messages named sourceIndex, sourceArray or length - none of which the caller
            // passes - rather than by.
            var values = "1,2,3".Split(",").ToArray();

            var messages = new[]
            {
                Should.Throw<ArgumentOutOfRangeException>(() => values.ShiftLeft(by: -1)).Message,
                Should.Throw<ArgumentOutOfRangeException>(() => values.ShiftRight(by: -1)).Message,
                Should.Throw<ArgumentOutOfRangeException>(() => values.ShiftLeft(by: 4)).Message,
                Should.Throw<ArgumentOutOfRangeException>(() => values.ShiftRight(by: 4)).Message
            };

            foreach (var message in messages)
            {
                message.ShouldNotContain("sourceIndex");
                message.ShouldNotContain("sourceArray");
                message.ShouldNotContain("destinationIndex");
                message.ShouldContain("by");
            }
        }

        [Fact]
        public void Int_MinValue_is_resolved_without_overflowing_on_negation()
        {
            // -int.MinValue has no int representation, so the magnitude is taken in long.
            // 2147483648 % 3 == 2, so this is a right shift of two.
            var values = "1,2,3".Split(",").ToArray();

            var result = values.ShiftLeft(by: int.MinValue, fillValue: "0",
                negativeAdjustment: NegativeAdjustmentType.Allow,
                overflowWrap: OverflowWrapType.Allow);

            result.ShouldBeEquivalentTo(new[] { "0", "0", "1" });
            result.ShouldBeEquivalentTo(values.ShiftRight(by: 2, fillValue: "0"));
        }

        [Theory]
        [InlineData(-4)]
        [InlineData(-6)]
        public void A_negative_by_beyond_the_length_needs_both_options(int by)
        {
            // Allowing the negative only gets as far as the overflow check, which then rejects it.
            var values = "1,2,3".Split(",").ToArray();

            Should.Throw<ArgumentOutOfRangeException>(() => values.ShiftLeft(by: by,
                fillValue: "0", negativeAdjustment: NegativeAdjustmentType.Allow));

            Should.NotThrow(() => values.ShiftLeft(by: by, fillValue: "0",
                negativeAdjustment: NegativeAdjustmentType.Allow,
                overflowWrap: OverflowWrapType.Allow));
        }

        [Theory]
        [InlineData(nameof(ArrayExtensions.ShiftLeft))]
        [InlineData(nameof(ArrayExtensions.ShiftRight))]
        public void The_three_argument_signature_is_kept_for_binary_compatibility(string methodName)
        {
            // Optional arguments are baked into the call site, so an assembly compiled against 3.3
            // calls Shift*(T[], int, T) by that exact signature. Replacing it with a five argument
            // method would have been a MissingMethodException for every such caller, so both
            // overloads exist.
            var overloads = typeof(ArrayExtensions)
                .GetMethods()
                .Where(m => m.Name == methodName)
                .Select(m => m.GetParameters().Length)
                .OrderBy(count => count)
                .ToArray();

            overloads.ShouldBe([3, 5]);
        }

        [Fact]
        public void Defaults_are_Reject_for_both_options()
        {
            NegativeAdjustmentType.Reject.ShouldBe(default);
            OverflowWrapType.Reject.ShouldBe(default);
            ((int)NegativeAdjustmentType.Reject).ShouldBe(0);
            ((int)OverflowWrapType.Reject).ShouldBe(0);
        }
    }

    public class Reduce
    {
        [Fact]
        public void Reduce_null_array()
        {
            byte[] input = null;

            var ex = Should.Throw<ArgumentNullException>(() => input.Reduce(4, (a, b) => (byte)(a + b)));

            ex.ParamName.ShouldBe("inputArray");
        }

        [Theory]
        [MemberData(nameof(Reduce_Data_byte))]
        public void Reduce_can_produce_an_appropriate_output_for_bytes(byte[] input, int targetSize, Func<byte, byte, byte> method, byte[] expectedResult)
        {
            // Act
            var result = input.Reduce(targetSize, method);

            // Assert
            result.Length.ShouldBeLessThanOrEqualTo(targetSize);
            result.ShouldBeEquivalentTo(expectedResult);
        }

        [Theory]
        [MemberData(nameof(Reduce_Data_string))]
        public void Reduce_can_produce_an_appropriate_output_for_strings(string[] input, int targetSize, Func<string, string, string> method, string[] expectedResult)
        {
            // Act
            var result = input.Reduce(targetSize, method);

            // Assert
            result.Length.ShouldBeLessThanOrEqualTo(targetSize);
            result.ShouldBeEquivalentTo(expectedResult);
        }

        // Useful : https://www.compscilib.com/calculate/binaryxor?variation=default
        public static TheoryData<byte[], int, Func<byte, byte, byte>, byte[]> Reduce_Data_byte()
        {
            var data = new TheoryData<byte[], int, Func<byte, byte, byte>, byte[]>();

            data.Add(
                [1, 2, 3, 4, 5, 6],
                6,
                Or,
                [1, 2, 3, 4, 5, 6]
            );
            data.Add(
                [1, 2, 3, 4, 5, 6],
                8,
                Or,
                [1, 2, 3, 4, 5, 6]
            );
            data.Add(
                [1, 2, 3, 4, 5, 6],
                3,
                Or,
                [5, 7, 7]
            );
            data.Add(
                [1, 2, 3, 4, 5, 6],
                3,
                XOr,
                [5, 7, 5]
            );
            data.Add(
                [10, 20, 30, 40, 50, 60],
                3,
                XOr,
                [34, 38, 34]
            );

            return data;
        }

        public static TheoryData<string[], int, Func<string, string, string>, string[]> Reduce_Data_string()
        {
            var data = new TheoryData<string[], int, Func<string, string, string>, string[]>();

            data.Add(
                ["A", "B", "C", "D", "E", "F", "G", "H", "I", "J"],
                5,
                Concat,
                ["AF", "BG", "CH", "DI", "EJ"]
            );

            return data;
        }

        public static byte Or(byte value1, byte value2) => (byte)(value1 | value2);
        public static byte XOr(byte value1, byte value2) => (byte)(value1 ^ value2);
        public static byte And(byte value1, byte value2) => (byte)(value1 & value2);
        public static byte Complement1(byte value1, byte value2) => (byte)(~value1);
        public static byte Complement2(byte value1, byte value2) => (byte)(~value2);

        public static string Concat(string value1, string value2) => value1 + value2;
    }
}
