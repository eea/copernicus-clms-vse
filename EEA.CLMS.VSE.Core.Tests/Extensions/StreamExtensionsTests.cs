using EEA.CLMS.VSE.Core.Extensions;

namespace EEA.CLMS.VSE.Core.Tests.Extensions;

public class StreamExtensionsTests
{
    public class ConvertToBase64String
    {
        [InlineData("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=")]
        [Theory]
        public void Success(string input)
        {
            // arrange
            var bytes = Convert.FromBase64String(input);
            var stream = new MemoryStream(bytes);

            // act
            string actual = stream.ConvertToBase64String();

            // assert
            Assert.Equal(input, actual);
        }
    }

}
