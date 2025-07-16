using System.ComponentModel;
using EEA.CLMS.VSE.Services.MailerServices;

namespace EEA.CLMS.VSE.Services.Tests.MailerServices;

public class MailerConfigurationServiceTests
{
    [Fact]
    [Description("Ensures that all the parameters passed in match those of the expected public properties")]
    public void EnsurePropertiesValid()
    {
        // arrange
        Random rnd = new Random();

        int port = rnd.Next();
        string host = Guid.NewGuid().ToString();
        string from = Guid.NewGuid().ToString();
        string user = Guid.NewGuid().ToString();
        string pass = Guid.NewGuid().ToString();

        // act
        var config = new MailerConfigurationService(port, host, from, user, pass);

        // assert
        Assert.Equal(port, config.Port);
        Assert.Equal(host, config.Host);
        Assert.Equal(from, config.From);
        Assert.Equal(user, config.User);
        Assert.Equal(pass, config.Pass);
    }
}
