using EEA.CLMS.VSE.Core.Extensions;

namespace EEA.CLMS.VSE.Core.Tests.Extensions;

public class DateTimeExtensionsTests
{
    public class ToDaysAgoTests
    {
        public static DateTime staticDate = new DateTime(2024, 7, 25);
        public static TheoryData<DateTime, string> Cases =
        new()
        {
            { staticDate, "Just now" },
            { staticDate.AddDays(-366), "1 year ago" },
            { staticDate.AddDays(-731), "2 years ago" },
            { staticDate.AddDays(-32), "1 month ago" },
            { staticDate.AddDays(-63), "2 months ago" },
            { staticDate.AddDays(-1), "1 day ago" },
            { staticDate.AddDays(-2), "2 days ago" },
            { staticDate.AddHours(-1), "1 hour ago" },
            { staticDate.AddHours(-2), "2 hours ago" },
            { staticDate.AddMinutes(-1), "1 minute ago" },
            { staticDate.AddMinutes(-2), "2 minutes ago" },
            { staticDate.AddSeconds(-10), "10 seconds ago" },
            { staticDate.AddDays(1), "" } //Empty string if in future
        };

        [Theory, MemberData(nameof(Cases))]
        public void TestToDaysAgo(DateTime input, string expected)
        {
            // arrange

            // act
            string actual = input.ToDaysAgo(staticDate);

            // assert
            Assert.Equal(expected, actual);
        }
    }
}
