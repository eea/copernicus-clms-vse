using System.ComponentModel;
using AutoFixture;
using AutoFixture.AutoNSubstitute;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.Extensions;
using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Core.ServiceData;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Core.Services.FileServices;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using EEA.CLMS.VSE.Services.FileServices;
using EEA.CLMS.VSE.Services.Services;
using EEA.CLMS.VSE.Services.Tests.Fixtures;
using Microsoft.AspNetCore.Identity;
using NSubstitute;

namespace EEA.CLMS.VSE.Services.Tests;

public class ValidationJobServiceTests
{
    private readonly IFixture _fixture;
    private readonly IValidationJobRepository _validationJobRepository;
    private readonly IValidationStepRepository _validationStepRepository;
    private readonly IValidationModuleRepository _validationModuleRepository;
    private readonly IValidationDatasetRepository _validationDatasetRepository;
    private readonly IProductLayerValidationStepRepository _productLayerValidationStepRepository;
    private readonly IFileService _fileService;
    private readonly IFileDownloaderService _fileDownloaderService;
    private readonly IUserService _userService;
    private readonly IActivityService _activityService;
    private readonly ValidationJobService _validationJobService;

    public ValidationJobServiceTests()
    {
        _fixture = new Fixture().Customize(new AutoNSubstituteCustomization());
        _fixture.Customize(new NoCircularReferencesCustomization());
        _validationJobRepository = _fixture.Freeze<IValidationJobRepository>();
        _validationStepRepository = _fixture.Freeze<IValidationStepRepository>();
        _validationModuleRepository = _fixture.Freeze<IValidationModuleRepository>();
        _validationDatasetRepository = _fixture.Freeze<IValidationDatasetRepository>();
        _productLayerValidationStepRepository = _fixture.Freeze<IProductLayerValidationStepRepository>();
        _fileService = _fixture.Freeze<IFileService>();
        _fileDownloaderService = _fixture.Freeze<IFileDownloaderService>();
        _userService = _fixture.Freeze<IUserService>();
        _activityService = _fixture.Freeze<IActivityService>();
        _validationJobService = _fixture.Create<ValidationJobService>();
    }

    public class GetPaginatedDisplayValidationJobs : ValidationJobServiceTests
    {
        [Fact]
        [Description("Ensures that the display validation jobs are returned correctly")]
        public async Task ReturnsCorrectData()
        {
            // Arrange
            var validationJob = new List<ValidationJobDisplay>
            {
                new() { ValidationJobId = 1 },
                new() { ValidationJobId = 2 }
            };

            _validationJobRepository.GetPageOfValidationJobs(0, 10).Returns(validationJob);

            // Act
            var result = await _validationJobService.GetPaginatedDisplayValidationJobs(1, 10);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Items.Count());
            Assert.All(result.Items, r => Assert.Contains(ActionType.Edit, r.Actions));
        }

        [Fact]
        [Description("Ensures that an exception is thrown if there is an error in GetPaginatedDisplayValidationJobs")]
        public async Task ThrowsExceptionOnError()
        {
            // Arrange
            _validationJobRepository.GetPageOfValidationJobs(0, 10).Returns(Task.FromException<List<ValidationJobDisplay>>(new Exception("Test exception")));

            // Act & Assert
            await Assert.ThrowsAsync<Exception>(() => _validationJobService.GetPaginatedDisplayValidationJobs(1, 10));
        }
    }

    public class GetDisplayValidationJobsForCurrentUser : ValidationJobServiceTests
    {
        [Fact]
        [Description("Ensures that the display validation jobs are returned correctly")]
        public async Task ReturnsCorrectData()
        {
            // Arrange
            string? userId = _fixture.Create<string>();
            var testUser = _fixture.Create<IdentityUser>();
            testUser.Id = userId;
            _userService.GetCurrentUserInfo().Returns(testUser);

            var validationJob = new List<ValidationJob>
            {
                new() { CreatedBy = userId, ValidationJobId = 1, ValidationDatasetId = 1, ProductLayerId = 1, ProductLayer = new ProductLayer { ProductLayerName = "Test", ProductLayerType = ProductLayerType.CategoricalRaster } },
                new() { CreatedBy = userId, ValidationJobId = 2, ValidationDatasetId = 1, ProductLayerId = 1, ProductLayer = new ProductLayer { ProductLayerName = "Test", ProductLayerType = ProductLayerType.CategoricalRaster } }
            };

            _validationJobRepository.GetPageOfValidationJobsForUser(userId, 0, 10).Returns(validationJob);

            // Act
            var result = await _validationJobService.GetDisplayValidationJobsForCurrentUser(1, 10);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Items.Count());
        }

        [Fact]
        [Description("Ensures that an exception is thrown if there is an error in GetPaginatedDisplayValidationJobs")]
        public async Task ThrowsExceptionOnError()
        {
            // Arrange
            string? userId = _fixture.Create<string>();
            var testUser = _fixture.Create<IdentityUser>();
            testUser.Id = userId;
            _userService.GetCurrentUserInfo().Returns(testUser);
            _validationJobRepository.GetPageOfValidationJobsForUser(userId, 0, 10).Returns(Task.FromException<List<ValidationJob>>(new Exception("Test exception")));

            // Act & Assert
            await Assert.ThrowsAsync<Exception>(() => _validationJobService.GetDisplayValidationJobsForCurrentUser(1, 10));
        }
    }

    public class GetValidationJobEditInfo : ValidationJobServiceTests
    {
        [Fact]
        [Description("Ensures that a validation dataset is deleted")]
        public async Task GetValidationDatasetEditInfoSuccess()
        {
            // Arrange
            int validationJobId = 1;
            var validationJob = _fixture.Create<ValidationJob>();
            validationJob.AggregatedCategories = null;
            _validationJobRepository.GetById(validationJobId, true).Returns(validationJob);

            _validationStepRepository.GetValidationStepsByValidationJobId(validationJob.ValidationJobId).Returns(new List<ValidationStep>
            {
                _fixture.Create<ValidationStep>(),
                _fixture.Create<ValidationStep>(),
                _fixture.Create<ValidationStep>(),
                _fixture.Create<ValidationStep>(),
                _fixture.Create<ValidationStep>()
            });

            // Act
            var result = await _validationJobService.GetValidationJobEditInfo(validationJobId);

            // Assert
            Assert.NotNull(result);

            Assert.Equal(validationJob.ProductLayer.FormattedProductLayerName, result.ProductLayerTypeDisplayName);
            Assert.Equal(validationJob.ValidationDatasetVersion.Version, result.ProductLayerDisplayName);
            Assert.Equal(
                validationJob.ValidationModule.CreatedOn.GetFormattedVersion(validationJob.ValidationModule.Version),
                result.ValidationAlgorithmDisplayName
            );
        }
    }

    public class CreateValidationJob : ValidationJobServiceTests
    {
        //Additional testing will be needed once pushing to queue is implemented
        [Fact]
        public async Task Success()
        {
            // arrange
            int productLayerId = 1;
            int jobId = 1;
            var inputModel = _fixture.Create<JobInputModel>();
            inputModel.ProductLayerId = productLayerId;
            var testJob = _fixture.Create<ValidationJob>();
            testJob.ValidationJobId = jobId;
            _validationDatasetRepository.GetByProductLayerId(productLayerId, true).Returns(_fixture.Create<ValidationDataset>());
            _validationJobRepository.Create(Arg.Any<ValidationJob>()).Returns(testJob);

            _validationJobRepository.UpsertFileForJob(jobId, Arg.Any<int>(), Arg.Any<FileType>()).Returns(true);
            _validationJobRepository.AddOrRemoveJobSupportingDocumentation(jobId, Arg.Any<List<int>>()).Returns(true);
            _productLayerValidationStepRepository.GetProductLayerValidationStepConfigurationsByProductLayerId(productLayerId).Returns(new List<ProductLayerValidationStepConfiguration>
            {
                _fixture.Create<ProductLayerValidationStepConfiguration>(),
                _fixture.Create<ProductLayerValidationStepConfiguration>(),
                _fixture.Create<ProductLayerValidationStepConfiguration>(),
                _fixture.Create<ProductLayerValidationStepConfiguration>(),
                _fixture.Create<ProductLayerValidationStepConfiguration>()
            });
            _validationStepRepository.GetValidationStepsByValidationJobId(jobId).Returns(new List<ValidationStep>
            {
                // Ensure IsManual is always true so the service call doesn't require AutomaticTaskArguments to be valid JSON
                _fixture.Build<ValidationStep>()
                    .With(v => v.IsManual, true)
                    .Create(),
                _fixture.Build<ValidationStep>()
                    .With(v => v.IsManual, true)
                    .Create(),
                _fixture.Build<ValidationStep>()
                    .With(v => v.IsManual, true)
                    .Create(),
                _fixture.Build<ValidationStep>()
                    .With(v => v.IsManual, true)
                    .Create(),
                _fixture.Build<ValidationStep>()
                    .With(v => v.IsManual, true)
                    .Create()
            });
            _validationStepRepository.BulkInsertValidationSteps(Arg.Any<ValidationStep[]>()).Returns(true);


            // act
            int result = await _validationJobService.CreateValidationJob(inputModel);

            // assert
            Assert.Equal(jobId, result);
            await _validationJobRepository.Received(1).UpsertFileForJob(jobId, inputModel.QcToolOutputFileId, FileType.QCToolOutput);
            await _validationJobRepository.Received(1).AddOrRemoveJobSupportingDocumentation(jobId, inputModel.SupportingDocumentationFileIds);
        }

        [Fact]
        public async Task CreateValidationJob_OnlyEnabledStepsAreInserted()
        {
            // arrange
            int productLayerId = 1;
            int jobId = 1;

            var inputModel = _fixture.Create<JobInputModel>();
            inputModel.ProductLayerId = productLayerId;

            var dataset = _fixture.Create<ValidationDataset>();
            var createdJob = _fixture.Create<ValidationJob>();
            createdJob.ValidationJobId = jobId;

            _validationDatasetRepository
                .GetByProductLayerId(productLayerId, true)
                .Returns(dataset);

            _validationJobRepository
                .Create(Arg.Any<ValidationJob>())
                .Returns(createdJob);

            _validationModuleRepository
                .GetValidationModuleById(Arg.Any<int>())
                .Returns(new ValidationModule{Version = 123});

            _validationStepRepository
                .GetValidationStepsByValidationJobId(jobId)
                .Returns(new List<ValidationStep>());

            _validationStepRepository
                .BulkInsertValidationSteps(Arg.Any<ValidationStep[]>())
                .Returns(true);

            // mix of enabled + disabled
            var enabledConfig1 = _fixture.Build<ProductLayerValidationStepConfiguration>()
                .With(x => x.IsEnabled, true)
                .Create();

            var enabledConfig2 = _fixture.Build<ProductLayerValidationStepConfiguration>()
                .With(x => x.IsEnabled, true)
                .Create();

            var disabledConfig = _fixture.Build<ProductLayerValidationStepConfiguration>()
                .With(x => x.IsEnabled, false)
                .Create();

            var configs = new List<ProductLayerValidationStepConfiguration>
                {
                    enabledConfig1,
                    disabledConfig,
                    enabledConfig2
                };

            _productLayerValidationStepRepository
                .GetProductLayerValidationStepConfigurationsByProductLayerId(productLayerId)
                .Returns(configs);

            var insertedSteps = Array.Empty<ValidationStep>();

            _validationStepRepository
                .When(x => x.BulkInsertValidationSteps(Arg.Any<ValidationStep[]>()))
                .Do(call =>
                {
                    insertedSteps = call.Arg<ValidationStep[]>();
                });

            // act
            await _validationJobService.CreateValidationJob(inputModel);

            // assert
            Assert.Equal(2, insertedSteps.Length);
        }
    }

    public class FinaliseValidationJob : ValidationJobServiceTests
    {
        [Fact]
        public async Task Success()
        {
            // arrange
            int jobId = 1;
            _validationJobRepository.UpdateValidationJobStatus(jobId, Status.Complete).Returns(new ValidationJob());

            // act
            bool result = await _validationJobService.FinaliseValidationJob(jobId);

            // assert
            Assert.True(result);
        }
    }

    public class ChangeStepStatus : ValidationJobServiceTests
    {
        [Fact]
        public async Task Success()
        {
            // arrange
            int jobId = 1;
            int stepId = 2;
            _validationStepRepository.UpdateValidationStepStatus(stepId, Status.Complete).Returns(new ValidationStep());

            // act
            bool result = await _validationJobService.ChangeStepStatus(jobId, stepId, true);

            // assert
            Assert.True(result);

            // ensures we have passed in the correct data to the activity service
            await _activityService.Received(1).CreateActivityForValidationStep(ActivityType.JobStepComplete, jobId, stepId);
        }
    }

    public class AddFileToValidationJob : ValidationJobServiceTests
    {
        [Fact]
        public async Task AddFileToJobSuccess_UsabilityReport()
        {
            // arrange
            var testJob = _fixture.Create<ValidationJob>();
            var testFile = _fixture.Create<VSEFile>();
            testFile.FileType = FileType.UsabilityReport;

            // act
            await _validationJobService.AddFileToValidationJob(testJob.ValidationJobId, testFile.VseFileId, testFile.FileType);

            // assert
            await _validationJobRepository.Received(1).UpsertFileForJob(testJob.ValidationJobId, testFile.VseFileId, FileType.UsabilityReport);
            await _activityService.Received(1).CreateActivityForValidationJob(ActivityType.UploadFile, testJob.ValidationJobId, testFile.VseFileId);
        }

        [Fact]
        public async Task AddFileToJobSuccess_SupportingDocumentation()
        {
            // arrange
            var testJob = _fixture.Create<ValidationJob>();
            testJob.ValidationJobFiles = new List<ValidationJobFile>();
            _validationJobRepository.GetById(testJob.ValidationJobId, true).Returns(testJob);

            var testFile = _fixture.Create<VSEFile>();
            testFile.FileType = FileType.SupportingDocumentation;

            // act
            await _validationJobService.AddFileToValidationJob(testJob.ValidationJobId, testFile.VseFileId, testFile.FileType);

            // assert
            await _validationJobRepository.Received(1).AddOrRemoveJobSupportingDocumentation(testJob.ValidationJobId, Arg.Is<List<int>>(x => x.Single() == testFile.VseFileId));
            await _activityService.Received(1).CreateActivityForValidationJob(ActivityType.UploadFile, testJob.ValidationJobId, testFile.VseFileId);
        }
    }

    public class RemoveFileFromValidationJob : ValidationJobServiceTests
    {
        public async Task RemoveFileFromValidationJobSuccess_UsabilityReport()
        {
            // Arrange
            var testJob = _fixture.Create<ValidationJob>();

            // Act
            await _validationJobService.RemoveFileFromValidationJob(testJob.ValidationJobId, FileType.UsabilityReport);

            // Assert
            await _validationJobRepository.Received(1).UpsertFileForJob(testJob.ValidationJobId, null, FileType.UsabilityReport);
        }

        public async Task RemoveFileFromValidationJobSuccess_SupportingDocumentation()
        {
            // Arrange
            var testJob = _fixture.Create<ValidationJob>();
            var testFile1 = _fixture.Create<VSEFile>();
            var testFile2 = _fixture.Create<VSEFile>();
            var testFile3 = _fixture.Create<VSEFile>();
            testFile1.FileType = FileType.SupportingDocumentation;
            testFile2.FileType = FileType.SupportingDocumentation;
            testFile3.FileType = FileType.SupportingDocumentation;
            var testValidationJobFile1 = new ValidationJobFile { File = testFile1 };
            var testValidationJobFile2 = new ValidationJobFile { File = testFile2 };
            var testValidationJobFile3 = new ValidationJobFile { File = testFile3 };
            testJob.ValidationJobFiles.Add(testValidationJobFile1);
            testJob.ValidationJobFiles.Add(testValidationJobFile2);
            testJob.ValidationJobFiles.Add(testValidationJobFile3);

            _validationJobRepository.GetById(testJob.ValidationJobId, true).Returns(testJob);

            // Act
            await _validationJobService.RemoveFileFromValidationJob(testJob.ValidationJobId, FileType.SupportingDocumentation, testFile1.VseFileId);

            // Assert
            await _validationJobRepository.Received(1).AddOrRemoveJobSupportingDocumentation(testJob.ValidationJobId,
                Arg.Is<List<int>>(x => x.Count == 2 && !x.Contains(testFile1.VseFileId)));
        }

        public async Task RemoveFileFromValidationJobFail_SupportingDocumentation()
        {
            // Arrange
            var testJob = _fixture.Create<ValidationJob>();
            var testFile1 = _fixture.Create<VSEFile>();
            _validationJobRepository.GetById(testJob.ValidationJobId, true).Returns(testJob);

            // Act & Assert
            await _validationJobService.RemoveFileFromValidationJob(testJob.ValidationJobId, FileType.SupportingDocumentation, testFile1.VseFileId);
            await Assert.ThrowsAsync<InvalidOperationException>(() => _validationJobService.RemoveFileFromValidationJob(testJob.ValidationJobId, FileType.SupportingDocumentation, testFile1.VseFileId));
        }
    }

    public class GetJobDisplayForValidationJob : ValidationJobServiceTests
    {
        [Fact]
        [Description("Ensures that the display job is correctly created from the job entity")]
        public void ReturnsCorrectData()
        {
            //Arrange
            var inputValidationJob = new ValidationJobDisplay();
            inputValidationJob.ValidationJobId = 1;
            inputValidationJob.FormattedProductLayerName = "Product Layer Name (Years) VersionAndRevision";
            inputValidationJob.CreatedAt = DateTime.UtcNow;
            inputValidationJob.JobStatus = Status.Started;

            //Act
            var returnedJobDisplay = _validationJobService.GetJobDisplayForValidationJob(inputValidationJob);

            //Assert
            Assert.Equal($"#{inputValidationJob.ValidationJobId}", returnedJobDisplay.JobId);
            Assert.Equal(inputValidationJob.FormattedProductLayerName, returnedJobDisplay.ProductLayerType);
            Assert.Equal(inputValidationJob.JobStatus, inputValidationJob.JobStatus);
            Assert.Equal(inputValidationJob.CreatedAt, returnedJobDisplay.StartDate);
        }
    }

    public class GetJobStepDisplayForValidationStep : ValidationJobServiceTests
    {
        [Fact]
        [Description("Ensures that the display job step is correctly created from the step entity")]
        public void ReturnsCorrectData()
        {
            //Arrange
            var inputValidationStep = new ValidationStep();
            var testJob = _fixture.Create<ValidationJob>();
            testJob.JobStatus = Status.Started;
            inputValidationStep.ValidationJobId = 1;
            inputValidationStep.ValidationJob = testJob;
            inputValidationStep.ValidationStepId = 1;
            inputValidationStep.Name = "Test Step Name";
            inputValidationStep.IsManual = true;
            inputValidationStep.Status = Status.Started;

            //Act
            var returnedJobStepDisplay = _validationJobService.GetJobStepDisplayForValidationStep(inputValidationStep);

            //Assert
            Assert.Equal(inputValidationStep.ValidationJobId, returnedJobStepDisplay.ValidationDatasetId);
            Assert.Equal(inputValidationStep.ValidationStepId, returnedJobStepDisplay.ValidationStepId);
            Assert.Equal(inputValidationStep.Name, returnedJobStepDisplay.Step);
            Assert.Equal(StepType.Manual, returnedJobStepDisplay.Type);
            Assert.Equal(false, returnedJobStepDisplay.StepComplete);
            Assert.Equal(inputValidationStep.Status, returnedJobStepDisplay.Status);
        }
    }

    public class CreateValidationStepForProductLayerValidationStepConfiguration : ValidationJobServiceTests
    {
        [Fact]
        [Description("Ensures that the display validation jobs is correctly created from product layer config")]
        public void ReturnsCorrectData()
        {
            //Arrange
            int jobId = 1;
            var inputStepConfiguration = new ProductLayerValidationStepConfiguration();
            inputStepConfiguration.ValidationStep = "Test name";
            inputStepConfiguration.StepType = StepType.Manual;
            inputStepConfiguration.FailJobOnError = true;

            //Act
            var returnedValidationStep = _validationJobService.CreateValidationStepForProductLayerValidationStepConfiguration(jobId, inputStepConfiguration);

            //Assert
            Assert.Equal(jobId, returnedValidationStep.ValidationJobId);
            Assert.Equal(inputStepConfiguration.ValidationStep, returnedValidationStep.Name);
            Assert.Equal(inputStepConfiguration.ValidationStepDescription, returnedValidationStep.Description);
            Assert.True(returnedValidationStep.IsManual);
            Assert.True(returnedValidationStep.FailJobOnError);
            Assert.Equal(Status.Pending, returnedValidationStep.Status);
            Assert.Equal(inputStepConfiguration.AutomaticTaskArguments, returnedValidationStep.AutomaticTaskArguments);
        }
    }

    public class GetJobStepFiles : ValidationJobServiceTests
    {
        [Fact]
        [Description("Ensures that job step files are returned")]
        public async Task GetJobStepFilesSuccess()
        {
            // Arrange
            int validationJobStepId = 1;
            var jobStep = _fixture.Create<ValidationStep>();
            jobStep.ValidationStepFiles = new List<ValidationStepFile>();
            var file1 = _fixture.Create<VSEFile>();
            file1.FileType = FileType.OutputPng;
            var file2 = _fixture.Create<VSEFile>();
            file2.FileType = FileType.OutputCsv;
            jobStep.ValidationStepFiles.Add(new ValidationStepFile { File = file1, VseFileId = file1.VseFileId });
            jobStep.ValidationStepFiles.Add(new ValidationStepFile { File = file2, VseFileId = file2.VseFileId });
            _validationStepRepository.GetValidationStepById(validationJobStepId).Returns(jobStep);
            _fileService.GetFileDisplayForFile(file1).Returns(new FileDisplay { VseFileId = file1.VseFileId, DisplayName = file1.DisplayName, FileType = file1.FileType });
            _fileService.GetFileDisplayForFile(file2).Returns(new FileDisplay { VseFileId = file2.VseFileId, DisplayName = file2.DisplayName, FileType = file2.FileType });
            string base64String = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII="; // arbitrary small base64 image
            var base64Stream = new MemoryStream(Convert.FromBase64String(base64String));
            _fileDownloaderService.GetFileByFileId(file1.VseFileId).Returns(base64Stream);

            // Act
            var result = await _validationJobService.GetJobStepFiles(validationJobStepId);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Count);

            Assert.Equal(file1.VseFileId, result[0].VseFileId);
            Assert.Equal(file1.DisplayName, result[0].DisplayName);
            Assert.Equal(file1.FileType, result[0].FileType);
            Assert.NotNull(result[0].Base64Image);
            Assert.Equal(base64String, result[0].Base64Image);

            Assert.Equal(file2.VseFileId, result[1].VseFileId);
            Assert.Equal(file2.DisplayName, result[1].DisplayName);
            Assert.Equal(file2.FileType, result[1].FileType);
            Assert.Null(result[1].Base64Image);
        }
    }
}
