using AutoFixture.AutoNSubstitute;
using AutoFixture;
using Microsoft.AspNetCore.Components.Forms;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using EEA.CLMS.VSE.Core.CustomExceptions;
using EEA.CLMS.VSE.Services.FileServices;
using EEA.CLMS.VSE.Core.Services.FileServices;

namespace EEA.CLMS.VSE.Services.Tests.FileServices;

// Implement the abstract class so we can test it
public class TestFileVerificationService : GenericFileVerificationService
{
}

public class GenericFileFileVerificationServiceTests
{
    private readonly Fixture _fixture;

    public GenericFileFileVerificationServiceTests()
    {
        _fixture = new Fixture();
        _fixture.Customize(new AutoNSubstituteCustomization());
    }

    public class IsFileValid : GenericFileFileVerificationServiceTests
    {
        [Fact]
        public async void EnsuresTrueWhenValid()
        {
            // arrange
            var genericFileVerificationService = new TestFileVerificationService();

            _fixture.Freeze<IBrowserFile>().Name.Returns("test.json");
            _fixture.Freeze<IBrowserFile>().Size.Returns(1000);

            var file = _fixture.Create<IBrowserFile>();

            // act
            bool result = await genericFileVerificationService.IsFileValid(file, 5000, new[] { "json" });

            // assert
            Assert.True(result);
        }

        [Fact]
        public async void FailsWhenInvalidFileType()
        {
            // arrange
            var genericFileVerificationService = new TestFileVerificationService();

            _fixture.Freeze<IBrowserFile>().Name.Returns("test.pdf");
            _fixture.Freeze<IBrowserFile>().Size.Returns(1000);

            var file = _fixture.Create<IBrowserFile>();

            // act & assert
            await Assert.ThrowsAsync<FileInvalidException>(() => genericFileVerificationService.IsFileValid(file, 5000, new[] { "json" }));
        }

        [Fact]
        public async void FailsWhenInvalidFileLength()
        {
            // arrange
            var genericFileVerificationService = new TestFileVerificationService();

            _fixture.Freeze<IBrowserFile>().Name.Returns("test.json");
            _fixture.Freeze<IBrowserFile>().Size.Returns(101 * 1024 * 1024);

            var file = _fixture.Create<IBrowserFile>();

            // act & assert
            await Assert.ThrowsAsync<FileInvalidException>(() => genericFileVerificationService.IsFileValid(file, 100, new[] { "json" }));
        }
    }
}
