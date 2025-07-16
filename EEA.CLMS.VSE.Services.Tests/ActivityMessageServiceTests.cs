using System.ComponentModel;
using AutoFixture;
using AutoFixture.AutoNSubstitute;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Services.ActivityMessageServices;
using EEA.CLMS.VSE.Services.Tests.Fixtures;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.ServiceData;
using EEA.CLMS.VSE.Data.Core.Repositories;
using NSubstitute;

namespace EEA.CLMS.VSE.Services.Tests;

public class ActivityMessageServiceTests
{
    private readonly IFixture _fixture;
    private readonly IUserService _userService;
    private readonly TestActivityMessageService _testActivityMessageService;
    private readonly string _testBaseMessage;

    public ActivityMessageServiceTests()
    {
        _fixture = new Fixture().Customize(new AutoNSubstituteCustomization());
        _fixture.Customize(new NoCircularReferencesCustomization());
        _userService = _fixture.Freeze<IUserService>();
        _testActivityMessageService = _fixture.Create<TestActivityMessageService>();
        _testBaseMessage = "Test"; //Hard-coded in TestActivityMessageService
    }

    public class GetActivityMessage : ActivityMessageServiceTests
    {
        [Fact]
        public async Task GetActivityMessage_ReturnsBaseMessage()
        {
            // Arrange
            var testActivity = _fixture.Create<Activity>();
            // Act
            var result = await _testActivityMessageService.GetActivityMessageForSpecificPage(testActivity);

            // Assert
            Assert.Equal(_testBaseMessage, result);
        }

        [Fact]
        public async Task GetActivityMessageForHomepage_ReturnsBaseMessagePlusProductLinkString()
        {
            // Arrange
            var testActivity = _fixture.Create<Activity>();
            testActivity.ValidationDatasetId = null;
            testActivity.ValidationJobId = null;
            // Act
            var result = await _testActivityMessageService.GetActivityMessageForHomepage(testActivity);

            // Assert
            Assert.StartsWith(_testBaseMessage, result);
            Assert.EndsWith(testActivity.ProductLayerId.ToString(), result);
        }
        [Fact]
        public async Task GetActivityMessageForHomepage_ReturnsBaseMessagePlusDatasetLinkString()
        {
            // Arrange
            var testActivity = _fixture.Create<Activity>();
            testActivity.ProductLayerId = null;
            testActivity.ValidationJobId = null;
            // Act
            var result = await _testActivityMessageService.GetActivityMessageForHomepage(testActivity);

            // Assert
            Assert.StartsWith(_testBaseMessage, result);
            Assert.EndsWith(testActivity.ValidationDatasetId.ToString(), result);
        }
        [Fact]
        public async Task GetActivityMessageForHomepage_ReturnsBaseMessagePlusJobLinkString()
        {
            // Arrange
            var testActivity = _fixture.Create<Activity>();
            testActivity.ProductLayerId = null;
            testActivity.ValidationDatasetId = null;
            // Act
            var result = await _testActivityMessageService.GetActivityMessageForHomepage(testActivity);

            // Assert
            Assert.StartsWith(_testBaseMessage, result);
            Assert.EndsWith(testActivity.ValidationJobId.ToString(), result);
        }
    }
    public class GetCreatorStringForActivityMessage : ActivityMessageServiceTests
    {
        
        [Fact]
        public async Task GetActivityMessageForHomepage_ReturnsBaseMessagePlusJobLinkString()
        {
            // Arrange
            var testUserId = "testUserId";
            var testUserName = "Test Name";
            _userService.GetDisplayNameForUserId(testUserId).Returns(testUserName);

            // Act
            var result = await _testActivityMessageService.GetCreatorStringForActivityMessage(testUserId);

            // Assert
            Assert.EndsWith(testUserName, result);
        }
    }
}
