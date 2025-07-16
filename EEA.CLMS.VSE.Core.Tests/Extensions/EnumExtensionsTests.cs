using EEA.CLMS.VSE.Core.Extensions;
using System.ComponentModel;

namespace EEA.CLMS.VSE.Core.Tests.Extensions;

public class EnumExtensionsTests
{
    public class GetDescriptionTests
    {
        public enum TestEnum {
            [Description("One")]
            A,
            [Description("Two")]
            B,
            [Description("Three")]
            C,
        }

        public static TheoryData<TestEnum, string> Cases =
        new()
        {
            { TestEnum.A, "One" },
            { TestEnum.B, "Two" },
            { TestEnum.C, "Three" },
        };

        [Theory, MemberData(nameof(Cases))]
        public void TestGetDescription(TestEnum input, string expected)
        {
            // act
            string actual = input.GetDescription();

            // assert
            Assert.Equal(expected, actual);
        }
    }
}
