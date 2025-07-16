using EEA.CLMS.VSE.Core.Extensions;

namespace EEA.CLMS.VSE.Core.Tests.Extensions;

public class StringExtensionsTests
{
    public class ToSnakeCase
    {
        [Theory]
        [InlineData("", "")]
        [InlineData("       ", "       ")]
        [InlineData("helloworld", "helloworld")]
        [InlineData("hello.world", "hello_world")]
        [InlineData("hello-world", "hello_world")]
        [InlineData("HelloWorld", "hello_world")]
        [InlineData("helloWorld", "hello_world")]
        [InlineData("ColumnName2", "column_name_2")]
        [InlineData("column_name2", "column_name_2")]
        [InlineData("Column Name 2", "column_name_2")]
        [InlineData("ISODate", "iso_date")]
        [InlineData("ISO", "iso")]
        [InlineData("SPZ1", "spz_1")]
        public void TestSnakeCase(string input, string expected)
        {
            // arrange

            // act
            string actual = input.ToSnakeCase();

            // assert
            Assert.Equal(expected, actual);
        }
    }

    public class IsValidEmailTests
    {
        [Theory]
        [InlineData("example@email.com", true)]
        [InlineData("john.smith@example.co.uk", true)]
        [InlineData("example@subdomain.example.com", true)]
        [InlineData("", false)]
        [InlineData("   ", false)]
        [InlineData("invalidemail", false)]
        [InlineData("invalid@email", false)]
        [InlineData("invalid@email.", false)]
        [InlineData("@invalid.com", false)]
        public void TestIsValidEmail(string input, bool expected)
        {
            // arrange

            // act
            bool actual = input.IsValidEmail();

            // assert
            Assert.Equal(expected, actual);
        }
    }

    public class ToElementIdTests
    {
        [Theory]
        [InlineData("Submit Button", "submitButton")]
        [InlineData("Nav Item 1", "navItem1")]
        [InlineData("User-Table", "userTable")]
        [InlineData("Main-Content Area", "mainContentArea")]
        [InlineData("123 Invalid ID", "invalidID")]
        [InlineData("    White Space    ", "whiteSpace")]
        public void TestToElementId(string input, string expected)
        {
            // Arrange

            // Act
            string actual = input.ToElementId();

            // Assert
            Assert.Equal(expected, actual);
        }
    }
}
