using System.ComponentModel;

namespace EEA.CLMS.VSE.Services.Tests.Services;

public class ApplicationConfigurationServiceTests
{
    [Fact]
    [Description("Ensures that all the parameters passed in match those of the expected public properties")]
    public void EnsurePropertiesValid()
    {
        // arrange
        string rootUri = Guid.NewGuid().ToString();

        // act
        var config = new ApplicationConfigurationService(rootUri);

        // assert
        Assert.Equal(rootUri, config.RootUri);
    }
}
