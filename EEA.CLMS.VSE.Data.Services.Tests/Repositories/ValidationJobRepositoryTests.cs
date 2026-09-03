using System.ComponentModel;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Data.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Services.Repositories;
using EEA.CLMS.VSE.Data.Services.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Services.Tests.Repositories;

[Collection(nameof(DatabaseTestCollection))]
public class ValidationJobRepositoryTests
{
    private readonly ValidationJobRepository _validationJobRepository;
    private readonly ProductLayerRepository _productLayerRepository;
    private readonly VseFileRepository _vseFileRepository;
    private readonly ValidationDatasetTestManager _testManager;
    private readonly ProductLayerBoundaryTestManager _productLayerTestManager;
    private readonly ApplicationUserTestManager _applicationUserTestManager;
    private readonly ProductLayer _testProductLayer;
    private readonly Boundary _testBoundary;
    private readonly ValidationModule _testValidationModule;
    private readonly ValidationDataset _testValidationDataset;
    private readonly ValidationDatasetVersion _testValidationDatasetVersion;

    private ValidationJobRepositoryTests(DatabaseFixture fixture)
    {
        _validationJobRepository = new ValidationJobRepository(fixture.ApplicationDbContext);
        _vseFileRepository = new VseFileRepository(fixture.ApplicationDbContext);
        _testManager = new ValidationDatasetTestManager(fixture);
        _applicationUserTestManager = _testManager._applicationUserTestManager;

        //Create a reusable product layer, dataset and version For all datasets to connect to
        var boundaryRepository = new BoundaryRepository(fixture.ApplicationDbContext);
        _productLayerRepository = new ProductLayerRepository(fixture.ApplicationDbContext);
        var validationDatasetRepository = new ValidationDatasetRepository(fixture.ApplicationDbContext);
        var validationModuleRepository = new ValidationModuleRepository(fixture.ApplicationDbContext);
        _productLayerTestManager = new ProductLayerBoundaryTestManager(fixture);
        var testBoundaryFile = _productLayerTestManager.CreateFile().Result;
        _testBoundary = _productLayerTestManager.CreateBoundaryPoco(testBoundaryFile.VseFileId);
        var createdTestBoundary = boundaryRepository.Create(_testBoundary).Result;
        var testProductLayer = _productLayerTestManager.CreateProductLayerPoco(createdTestBoundary.BoundaryId);
        _testProductLayer = _productLayerRepository.Create(testProductLayer).Result;
        var validationDataset = _testManager.CreateValidationDatasetPoco(_testProductLayer.ProductLayerId);
        int validationDatasetId = validationDatasetRepository.Create(validationDataset).Result;
        _testValidationDataset = validationDatasetRepository.GetById(validationDatasetId, true).Result;
        var validationDatasetVersion = _testManager.CreateValidationDatasetVersionPoco(validationDatasetId);
        var blindValidationFile = _testManager.CreateFile(FileType.BlindValidation).Result;
        validationDatasetVersion.BlindValidationFileId = blindValidationFile.VseFileId;
        _testValidationDatasetVersion = validationDatasetRepository.CreateValidationDatasetVersion(validationDatasetVersion).Result;
        var validationDatasetModule = _testManager.CreateValidationModulePoco(validationModuleRepository.GetAll().Result.Count + 1);
        _testValidationModule = validationModuleRepository.Create(validationDatasetModule).Result;
    }


    public class CreateValidationJobTests(DatabaseFixture fixture) : ValidationJobRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that a validation job is successfully created in the repository")]
        public async Task EnsureValidationJobIsCreated()
        {
            // arrange
            var validationjob = _testManager.CreateValidationJobPoco(_testProductLayer.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);

            // act
            var createdValidationJob = await _validationJobRepository.Create(validationjob);

            // assert
            Assert.NotNull(createdValidationJob);
            Assert.Equal(validationjob.JobStatus, createdValidationJob.JobStatus);
            Assert.Equal(validationjob.ProductLayerId, createdValidationJob.ProductLayerId);
            Assert.Equal(validationjob.ValidationDatasetId, createdValidationJob.ValidationDatasetId);
            Assert.Equal(validationjob.ValidationDatasetVersionId, createdValidationJob.ValidationDatasetVersionId);
        }
    }

    public class GetValidationJobByIdTests(DatabaseFixture fixture) : ValidationJobRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that a validation job is successfully retrieved by ID")]
        public async Task EnsureCorrectValidationJobIsRetrieved()
        {
            // arrange
            var validationjob = _testManager.CreateValidationJobPoco(_testProductLayer.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
            var createdValidationJob = await _validationJobRepository.Create(validationjob);

            // act
            var retrievedValidationJob = await _validationJobRepository.GetById(createdValidationJob.ValidationJobId, false);

            // assert
            Assert.NotNull(retrievedValidationJob);
            Assert.Equal(createdValidationJob.ValidationJobId, retrievedValidationJob.ValidationJobId);
        }

        [Fact]
        [Description("Ensures that an exception is thrown for a non-existing validation job ID when throwOnNotFound is true")]
        public async Task ThrowsExceptionForNonExistentId()
        {
            // arrange
            int nonExistentId = -1;

            // act & assert
            await Assert.ThrowsAsync<EntityNotFoundException>(() => _validationJobRepository.GetById(nonExistentId, true));
        }
    }

    public class GetPageOfValidationJobs(DatabaseFixture fixture) : ValidationJobRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures we are able to properly sort jobs")]
        public async Task CheckSorting_ForProductLayerTypeAscending()
        {
            // arrange
            string sortCol = "ProductLayerType";

            // delete existing data
            bool success = await _validationJobRepository.DeleteAllValidationJobs();

            //Create test products for different product layer names
            var testProductLayer1 = _productLayerTestManager.CreateProductLayerPoco(_testBoundary.BoundaryId);
            testProductLayer1.ProductLayerName = "AAA";
            testProductLayer1 = await _productLayerRepository.Create(testProductLayer1);

            var testProductLayer2 = _productLayerTestManager.CreateProductLayerPoco(_testBoundary.BoundaryId);
            testProductLayer2.ProductLayerName = "BBB";
            testProductLayer2 = await _productLayerRepository.Create(testProductLayer2);

            // Create test records
            var validationJob1 = _testManager.CreateValidationJobPoco(testProductLayer1.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
            var validationJob2 = _testManager.CreateValidationJobPoco(testProductLayer2.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
            await _validationJobRepository.Create(validationJob1);
            await _validationJobRepository.Create(validationJob2);

            // act
            var results = await _validationJobRepository.GetPageOfValidationJobs(0, 100, sortCol, true);

            // assert
            Assert.Equal(2, results.Count);
            Assert.Contains("AAA", results.First().FormattedProductLayerName);
            Assert.Contains("BBB", results.Last().FormattedProductLayerName);
        }

        [Fact]
        [Description("Ensures we are able to properly sort jobs")]
        public async Task CheckSorting_ForProductLayerTypeDecending()
        {
            // arrange
            string sortCol = "ProductLayerType";

            // delete existing data
            bool success = await _validationJobRepository.DeleteAllValidationJobs();

            //Create test products for different product layer names
            var testProductLayer1 = _productLayerTestManager.CreateProductLayerPoco(_testBoundary.BoundaryId);
            testProductLayer1.ProductLayerName = "AAA";
            testProductLayer1 = await _productLayerRepository.Create(testProductLayer1);

            var testProductLayer2 = _productLayerTestManager.CreateProductLayerPoco(_testBoundary.BoundaryId);
            testProductLayer2.ProductLayerName = "BBB";
            testProductLayer2 = await _productLayerRepository.Create(testProductLayer2);

            // Create test records
            var validationJob1 = _testManager.CreateValidationJobPoco(testProductLayer1.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
            var validationJob2 = _testManager.CreateValidationJobPoco(testProductLayer2.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
            await _validationJobRepository.Create(validationJob1);
            await _validationJobRepository.Create(validationJob2);

            // act
            var results = await _validationJobRepository.GetPageOfValidationJobs(0, 100, sortCol);

            // assert
            Assert.Equal(2, results.Count);
            Assert.Contains("BBB", results.First().FormattedProductLayerName);
            Assert.Contains("AAA", results.Last().FormattedProductLayerName);
        }

        [Fact]
        [Description("Ensures we are able to properly sort jobs")]
        public async Task CheckSorting_ForStatusAscending()
        {
            // arrange
            string sortCol = "Status";

            // delete existing data
            bool success = await _validationJobRepository.DeleteAllValidationJobs();

            // Create test records
            var validationJob1 = _testManager.CreateValidationJobPoco(_testProductLayer.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
            var validationJob2 = _testManager.CreateValidationJobPoco(_testProductLayer.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
            validationJob1.JobStatus = Status.Started;
            validationJob2.JobStatus = Status.Complete;
            await _validationJobRepository.Create(validationJob1);
            await _validationJobRepository.Create(validationJob2);

            // act
            var results = await _validationJobRepository.GetPageOfValidationJobs(0, 100, sortCol, true);

            // assert
            Assert.Equal(2, results.Count);
            Assert.True(results.First().JobStatus == Status.Started);
            Assert.True(results.Last().JobStatus == Status.Complete);
        }

        [Fact]
        [Description("Ensures we are able to properly sort jobs")]
        public async Task CheckSorting_ForStatusDecending()
        {
            // arrange
            string sortCol = "Status";

            // delete existing data
            bool success = await _validationJobRepository.DeleteAllValidationJobs();

            // Create test records
            var validationJob1 = _testManager.CreateValidationJobPoco(_testProductLayer.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
            var validationJob2 = _testManager.CreateValidationJobPoco(_testProductLayer.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
            validationJob1.JobStatus = Status.Started;
            validationJob2.JobStatus = Status.Complete;
            await _validationJobRepository.Create(validationJob1);
            await _validationJobRepository.Create(validationJob2);

            // act
            var results = await _validationJobRepository.GetPageOfValidationJobs(0, 100, sortCol);

            // assert
            Assert.Equal(2, results.Count);
            Assert.True(results.First().JobStatus == Status.Complete);
            Assert.True(results.Last().JobStatus == Status.Started);
        }

        [Fact]
        [Description("Ensures we are able to properly sort jobs")]
        public async Task CheckSorting_ForStartDateAscending()
        {
            // arrange
            string sortCol = "StartDate";

            // delete existing data
            bool success = await _validationJobRepository.DeleteAllValidationJobs();

            // Create test records
            var validationJob1 = _testManager.CreateValidationJobPoco(_testProductLayer.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
            var validationJob2 = _testManager.CreateValidationJobPoco(_testProductLayer.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
            validationJob1.CreatedAt = DateTime.MinValue;
            validationJob2.CreatedAt = DateTime.MaxValue;
            await _validationJobRepository.Create(validationJob1);
            await _validationJobRepository.Create(validationJob2);

            // act
            var results = await _validationJobRepository.GetPageOfValidationJobs(0, 100, sortCol, true);

            // assert
            Assert.Equal(2, results.Count);
            Assert.True(results.First().CreatedAt == DateTime.MinValue);
            Assert.True(results.Last().CreatedAt == DateTime.MaxValue);
        }

        [Fact]
        [Description("Ensures we are able to properly sort jobs")]
        public async Task CheckSorting_ForStartDateDecending()
        {
            // arrange
            string sortCol = "StartDate";

            // delete existing data
            bool success = await _validationJobRepository.DeleteAllValidationJobs();

            // Create test records
            var validationJob1 = _testManager.CreateValidationJobPoco(_testProductLayer.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
            var validationJob2 = _testManager.CreateValidationJobPoco(_testProductLayer.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
            validationJob1.CreatedAt = DateTime.MinValue;
            validationJob2.CreatedAt = DateTime.MaxValue;
            await _validationJobRepository.Create(validationJob1);
            await _validationJobRepository.Create(validationJob2);

            // act
            var results = await _validationJobRepository.GetPageOfValidationJobs(0, 100, sortCol);

            // assert
            Assert.Equal(2, results.Count);
            Assert.True(results.First().CreatedAt == DateTime.MaxValue);
            Assert.True(results.Last().CreatedAt == DateTime.MinValue);
        }

        [Fact]
        [Description("Ensures we are able to properly filter jobs")]
        public async Task CheckFiltering_ForProductLayerType()
        {
            // arrange
            string filterCol = "ProductLayerType";

            // delete existing data
            bool success = await _validationJobRepository.DeleteAllValidationJobs();

            //Create test products for different product layer names
            var testProductLayer1 = _productLayerTestManager.CreateProductLayerPoco(_testBoundary.BoundaryId);
            testProductLayer1.ProductLayerName = "Built Up (IBU)";
            testProductLayer1.Years = "2005-2015";
            testProductLayer1.ProductLayerVersionAndRevision = "v203";
            testProductLayer1 = await _productLayerRepository.Create(testProductLayer1);

            var testProductLayer2 = _productLayerTestManager.CreateProductLayerPoco(_testBoundary.BoundaryId);
            testProductLayer2.ProductLayerName = "BBB";
            testProductLayer2.Years = "2010-2020";
            testProductLayer2.ProductLayerVersionAndRevision = "v101";
            testProductLayer2 = await _productLayerRepository.Create(testProductLayer2);

            // Create test records
            var validationJob1 = _testManager.CreateValidationJobPoco(testProductLayer1.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
            var validationJob2 = _testManager.CreateValidationJobPoco(testProductLayer2.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
            await _validationJobRepository.Create(validationJob1);
            await _validationJobRepository.Create(validationJob2);

            // act

            // Filter by partial product layer name
            var filtersByName = new List<(string Column, object? value)>
            {
                (filterCol, "Built")
            };
            var resultsByName = await _validationJobRepository.GetPageOfValidationJobs(0, 100, filters: filtersByName);

            // Filter by partial years
            var filtersByYears = new List<(string Column, object? value)>
            {
                (filterCol, "2005")
            };
            var resultsByYears = await _validationJobRepository.GetPageOfValidationJobs(0, 100, filters: filtersByYears);

            // Filter by version
            var filtersByVersion = new List<(string Column, object? value)>
            {
                (filterCol, "v203")
            };
            var resultsByVersion = await _validationJobRepository.GetPageOfValidationJobs(0, 100, filters: filtersByVersion);

            // assert

            Assert.Single(resultsByName);
            Assert.Contains("Built Up (IBU)", resultsByName.First().FormattedProductLayerName);

            Assert.Single(resultsByYears);
            Assert.Contains("2005-2015", resultsByYears.First().FormattedProductLayerName);

            Assert.Single(resultsByVersion);
            Assert.Contains("v203", resultsByVersion.First().FormattedProductLayerName);
        }

        [Fact]
        [Description("Ensures we are able to properly filter jobs")]
        public async Task CheckFiltering_ForStatus()
        {
            // arrange
            string filterCol = "Status";

            // delete existing data
            bool success = await _validationJobRepository.DeleteAllValidationJobs();

            // Create test records
            var validationJob1 = _testManager.CreateValidationJobPoco(_testProductLayer.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
            var validationJob2 = _testManager.CreateValidationJobPoco(_testProductLayer.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
            validationJob1.JobStatus = Status.Started;
            validationJob2.JobStatus = Status.Complete;
            await _validationJobRepository.Create(validationJob1);
            await _validationJobRepository.Create(validationJob2);

            // act
            var filters = new List<(string Column, object? value)>
            {
                (filterCol, Status.Started)
            };
            var results = await _validationJobRepository.GetPageOfValidationJobs(0, 100, filters: filters);

            // assert
            Assert.Single(results);
            Assert.True(results.First().JobStatus == Status.Started);
        }

        [Fact]
        [Description("Ensures we are able to properly filter jobs")]
        public async Task CheckFiltering_ForStartDate()
        {
            // arrange
            string filterCol = "StartDate";
            var filterVal = DateTime.UtcNow;

            // delete existing data
            bool success = await _validationJobRepository.DeleteAllValidationJobs();

            // Create test records
            var validationJob1 = _testManager.CreateValidationJobPoco(_testProductLayer.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
            var validationJob2 = _testManager.CreateValidationJobPoco(_testProductLayer.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
            validationJob1.CreatedAt = filterVal;
            validationJob2.CreatedAt = DateTime.MaxValue;
            await _validationJobRepository.Create(validationJob1);
            await _validationJobRepository.Create(validationJob2);

            // act
            var filters = new List<(string Column, object? value)>
            {
                (filterCol, filterVal.ToString("yyyy-MM-dd"))
            };
            var results = await _validationJobRepository.GetPageOfValidationJobs(0, 100, filters: filters);

            // assert
            Assert.Single(results);
            Assert.Equal(filterVal.ToString("yyyy-MM-dd"), results.First().CreatedAt.ToString("yyyy-MM-dd"));
        }


        [Fact]
        [Description("Ensures we are able to properly page though a large dataset")]
        public async Task EnsurePaginationIsAccurate()
        {
            // arrange

            // delete existing data
            bool success = await _validationJobRepository.DeleteAllValidationJobs();
            var existingRecords = await _validationJobRepository.GetPageOfValidationJobs(0, int.MaxValue);

            // create 950 items, to ensure 10 pages, with the last being 50 items
            for (int i = 0; i < 950 - existingRecords.Count; i++)
            {
                var validationjob = _testManager.CreateValidationJobPoco(_testProductLayer.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
                await _validationJobRepository.Create(validationjob);
            }

            // act & assert
            for (int i = 0; i < 11; i++)
            {
                var results = await _validationJobRepository.GetPageOfValidationJobs(i, 100);
                if (i < 9)
                {
                    Assert.Equal(100, results.Count);
                }
                else if (i == 9)
                {
                    // the last page should have 50 records
                    Assert.Equal(50, results.Count);
                }
                else
                {
                    // if we ask for a page beyond what we have, return no results
                    Assert.Empty(results);
                }
            }
        }

        [Fact]
        [Description("Ensures we are able to properly page though a large dataset")]
        public async Task EnsurePaginationIsAccurateForUser()
        {
            // arrange
            string userId = Guid.NewGuid().ToString();

            // delete existing data
            var existingRecords = await _validationJobRepository.GetPageOfValidationJobsForUser(userId, 0, int.MaxValue);

            // create 950 items, to ensure 10 pages, with the last being 50 items
            for (int i = 0; i < 950 - existingRecords.Count; i++)
            {
                var validationjob = _testManager.CreateValidationJobPoco(_testProductLayer.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
                validationjob.CreatedBy = userId;
                await _validationJobRepository.Create(validationjob);
            }

            // act & assert
            int count = await _validationJobRepository.GetCountOfAllValidationJobsForUser(userId);
            Assert.Equal(950, count);
            for (int i = 0; i < 11; i++)
            {
                var results = await _validationJobRepository.GetPageOfValidationJobsForUser(userId, i, 100);
                if (i < 9)
                {
                    Assert.Equal(100, results.Count);
                }
                else if (i == 9)
                {
                    // the last page should have 50 records
                    Assert.Equal(50, results.Count);
                }
                else
                {
                    // if we ask for a page beyond what we have, return no results
                    Assert.Empty(results);
                }
            }
        }
    }

    public class UpdateValidationJobStatusTests(DatabaseFixture fixture) : ValidationJobRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that a validation job status is successfully updated")]
        public async Task EnsureSuccessOnValidationJobNameUpdate()
        {
            // arrange
            var validationjob = _testManager.CreateValidationJobPoco(_testProductLayer.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
            var createdValidationJob = await _validationJobRepository.Create(validationjob);

            // act
            var updatedValidationJob = await _validationJobRepository.UpdateValidationJobStatus(createdValidationJob.ValidationJobId, Status.Complete);

            // assert
            Assert.NotNull(updatedValidationJob);
            Assert.Equal(Status.Complete, updatedValidationJob.JobStatus);
        }

        [Fact]
        [Description("Ensures that an exception is thrown when updating the name of a non-existing validation job")]
        public async Task ThrowsExceptionForNonExistentId()
        {
            // arrange
            int nonExistentId = -1;

            // act & assert
            await Assert.ThrowsAsync<EntityNotFoundException>(() => _validationJobRepository.UpdateValidationJobStatus(nonExistentId, Status.Complete));
        }
    }

    public class AddOrRemoveJobSupportingDocumentationTests(DatabaseFixture fixture) : ValidationJobRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that supporting documentation is correctly added and removed based on the provided file IDs")]
        public async Task EnsuresFilesAreAddedAndRemovedCorrectly()
        {
            // arrange
            var validationJob = _testManager.CreateValidationJobPoco(
                _testProductLayer.ProductLayerId,
                _testValidationDataset.ValidationDatasetId,
                _testValidationDatasetVersion.ValidationDatasetVersionId,
                _testValidationModule.ValidationModuleId);
            var createdValidationJob = await _validationJobRepository.Create(validationJob);

            // Create files in the VseFileRepository and get their IDs
            var initialFileIds = await CreateSupportingDocumentationFiles(new List<int> { 1, 2, 3 });

            // Upsert these initial files to the ValidationJob
            await _validationJobRepository.AddOrRemoveJobSupportingDocumentation(createdValidationJob.ValidationJobId, initialFileIds);

            // New file IDs to be added (some overlap with initial ones)
            var newFileIds = await CreateSupportingDocumentationFiles(new List<int> { 2, 3, 4, 5 });

            // act
            bool result = await _validationJobRepository.AddOrRemoveJobSupportingDocumentation(createdValidationJob.ValidationJobId, newFileIds);

            // assert
            Assert.True(result);

            // Verify the database state
            var validationJobFiles = await fixture.ApplicationDbContext.ValidationJobFiles
                .Where(x => x.ValidationJobId == createdValidationJob.ValidationJobId && x.File.FileType == FileType.SupportingDocumentation)
                .Select(x => x.VseFileId)
                .ToListAsync();

            Assert.Equal(newFileIds, validationJobFiles);
        }

        [Fact]
        [Description("Ensures that no changes are made when the provided file IDs match the existing file IDs")]
        public async Task EnsuresNoChangesWhenFileIdsMatch()
        {
            // arrange
            var validationJob = _testManager.CreateValidationJobPoco(
                _testProductLayer.ProductLayerId,
                _testValidationDataset.ValidationDatasetId,
                _testValidationDatasetVersion.ValidationDatasetVersionId,
                _testValidationModule.ValidationModuleId);
            var createdValidationJob = await _validationJobRepository.Create(validationJob);

            var fileIds = await CreateSupportingDocumentationFiles(new List<int> { 1, 2, 3 });
            await _validationJobRepository.AddOrRemoveJobSupportingDocumentation(createdValidationJob.ValidationJobId, fileIds);

            // act
            bool result = await _validationJobRepository.AddOrRemoveJobSupportingDocumentation(createdValidationJob.ValidationJobId, fileIds);

            // assert
            Assert.True(result);

            // Verify that the file IDs in the database have not changed
            var validationJobFiles = await fixture.ApplicationDbContext.ValidationJobFiles
                .Where(x => x.ValidationJobId == createdValidationJob.ValidationJobId && x.File.FileType == FileType.SupportingDocumentation)
                .Select(x => x.VseFileId)
                .ToListAsync();

            Assert.Equal(fileIds.Count, validationJobFiles.Count);
            Assert.Equal(fileIds, validationJobFiles);
        }

        [Fact]
        [Description("Ensures that all files are removed when the provided file ID list is empty")]
        public async Task EnsuresAllFilesAreRemovedWhenNewListIsEmpty()
        {
            // arrange
            var validationJob = _testManager.CreateValidationJobPoco(
                _testProductLayer.ProductLayerId,
                _testValidationDataset.ValidationDatasetId,
                _testValidationDatasetVersion.ValidationDatasetVersionId,
                _testValidationModule.ValidationModuleId);
            var createdValidationJob = await _validationJobRepository.Create(validationJob);

            var initialFileIds = await CreateSupportingDocumentationFiles(new List<int> { 1, 2, 3 });
            await _validationJobRepository.AddOrRemoveJobSupportingDocumentation(createdValidationJob.ValidationJobId, initialFileIds);

            // act
            bool result = await _validationJobRepository.AddOrRemoveJobSupportingDocumentation(createdValidationJob.ValidationJobId, new List<int>());

            // assert
            Assert.True(result);

            // Verify that all files were removed
            var validationJobFiles = await fixture.ApplicationDbContext.ValidationJobFiles
                .Where(x => x.ValidationJobId == createdValidationJob.ValidationJobId && x.File.FileType == FileType.SupportingDocumentation)
                .Select(x => x.VseFileId)
                .ToListAsync();

            Assert.Empty(validationJobFiles);
        }

        private async Task<List<int>> CreateSupportingDocumentationFiles(List<int> fileIds)
        {
            // A test user is needed so that we can create a vse_file
            var uniqueIdForUser = Guid.NewGuid();
            var lockoutDate = DateTimeOffset.UtcNow;
            var user = await _applicationUserTestManager.CreateUser(lockoutDate.UtcDateTime, uniqueIdForUser);

            var createdFileIds = new List<int>();

            foreach (int id in fileIds)
            {
                var vseFile = new VSEFile
                {
                    DisplayName = $"ExampleDocument_{id}.pdf",
                    InternalFilename = $"ExampleDocumentInternalName_{id}.pdf",
                    UserId = user.Id,
                    UploadedAt = DateTime.UtcNow,
                    FileType = FileType.SupportingDocumentation
                };

                var createdFile = await _vseFileRepository.Create(vseFile);
                createdFileIds.Add(createdFile.VseFileId);
            }

            return createdFileIds;
        }
    }

    public class UpsertFileForJobTests(DatabaseFixture fixture) : ValidationJobRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures a new file is added when no file currently exists for the job and fileType is a QCToolOutput")]
        public async Task EnsuresNewFileIsAddedWhenNoneExists()
        {
            // arrange
            var validationJob = _testManager.CreateValidationJobPoco(
                _testProductLayer.ProductLayerId,
                _testValidationDataset.ValidationDatasetId,
                _testValidationDatasetVersion.ValidationDatasetVersionId,
                _testValidationModule.ValidationModuleId);
            var createdValidationJob = await _validationJobRepository.Create(validationJob);

            int fileId = await CreateSingleFileAsync();

            // act
            bool result = await _validationJobRepository.UpsertFileForJob(createdValidationJob.ValidationJobId, fileId, FileType.QCToolOutput);

            // assert
            Assert.True(result);

            var validationJobFile = await fixture.ApplicationDbContext.ValidationJobFiles
                .Where(x => x.ValidationJobId == createdValidationJob.ValidationJobId && x.File.FileType == FileType.QCToolOutput)
                .FirstOrDefaultAsync();

            Assert.NotNull(validationJobFile);
            Assert.Equal(fileId, validationJobFile.VseFileId);
        }

        [Fact]
        [Description("Ensures an existing file is replaced when a different file is provided with a fileType of QCToolOutput")]
        public async Task EnsuresExistingFileIsReplaced()
        {
            // arrange
            var validationJob = _testManager.CreateValidationJobPoco(
                _testProductLayer.ProductLayerId,
                _testValidationDataset.ValidationDatasetId,
                _testValidationDatasetVersion.ValidationDatasetVersionId,
                _testValidationModule.ValidationModuleId);
            var createdValidationJob = await _validationJobRepository.Create(validationJob);

            int originalFileId = await CreateSingleFileAsync();
            await _validationJobRepository.UpsertFileForJob(createdValidationJob.ValidationJobId, originalFileId, FileType.QCToolOutput);

            int newFileId = await CreateSingleFileAsync();

            // act
            bool result = await _validationJobRepository.UpsertFileForJob(createdValidationJob.ValidationJobId, newFileId, FileType.QCToolOutput);

            // assert
            Assert.True(result);

            var validationJobFile = await fixture.ApplicationDbContext.ValidationJobFiles
                .Where(x => x.ValidationJobId == createdValidationJob.ValidationJobId && x.File.FileType == FileType.QCToolOutput)
                .FirstOrDefaultAsync();

            Assert.NotNull(validationJobFile);
            Assert.Equal(newFileId, validationJobFile.VseFileId);
        }

        [Fact]
        [Description("Ensures an existing file is removed when null is provided for fileType QCToolOutput")]
        public async Task EnsuresFileIsRemovedWhenNullIsProvided()
        {
            // arrange
            var validationJob = _testManager.CreateValidationJobPoco(
                _testProductLayer.ProductLayerId,
                _testValidationDataset.ValidationDatasetId,
                _testValidationDatasetVersion.ValidationDatasetVersionId,
                _testValidationModule.ValidationModuleId);
            var createdValidationJob = await _validationJobRepository.Create(validationJob);

            int fileId = await CreateSingleFileAsync();
            await _validationJobRepository.UpsertFileForJob(createdValidationJob.ValidationJobId, fileId, FileType.QCToolOutput);

            // act
            bool result = await _validationJobRepository.UpsertFileForJob(createdValidationJob.ValidationJobId, null, FileType.QCToolOutput);

            // assert
            Assert.True(result);

            var validationJobFile = await fixture.ApplicationDbContext.ValidationJobFiles
                .Where(x => x.ValidationJobId == createdValidationJob.ValidationJobId && x.File.FileType == FileType.QCToolOutput)
                .FirstOrDefaultAsync();

            Assert.Null(validationJobFile);
        }

        private async Task<int> CreateSingleFileAsync()
        {
            // A test user is needed so that we can create a vse_file
            var uniqueIdForUser = Guid.NewGuid();
            var lockoutDate = DateTimeOffset.UtcNow;
            var user = await _applicationUserTestManager.CreateUser(lockoutDate.UtcDateTime, uniqueIdForUser);

            var vseFile = new VSEFile
            {
                DisplayName = "ExampleFile.txt",
                InternalFilename = "ExampleFileInternalName.txt",
                UserId = user.Id,
                UploadedAt = DateTime.UtcNow,
                FileType = FileType.QCToolOutput
            };

            var createdFile = await _vseFileRepository.Create(vseFile);
            return createdFile.VseFileId;
        }
    }
}
