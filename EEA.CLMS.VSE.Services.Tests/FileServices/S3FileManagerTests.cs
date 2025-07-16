using System.ComponentModel;
using System.Text;
using AutoFixture;
using AutoFixture.AutoNSubstitute;
using EEA.CLMS.VSE.Core.Tests;
using EEA.CLMS.VSE.Services.FileServices;
using EEA.CLMS.VSE.Services.Tests.Fixtures;
using Microsoft.Extensions.Logging;

namespace EEA.CLMS.VSE.Services.Tests.FileServices;

[Collection(nameof(TestContainerCollection))]
public class S3FileManagerTests
{
    private readonly Fixture _fixture;

    public S3FileManagerTests(TestContainerFixture testContainerFixture)
    {
        _fixture = new Fixture();
        _fixture.Customize(new AutoNSubstituteCustomization());
    }

    private async Task CreateFileManagerFile(S3FileManager fileManager, string bucketName, string containerPath, string fileName)
    {
        using var memoryStream = new MemoryStream(Encoding.UTF8.GetBytes(fileName));
        await fileManager.CreateFileAsync(bucketName, containerPath, fileName, memoryStream, new CancellationToken());
    }

    public class GetChildContainers(TestContainerFixture testContainerFixture) : S3FileManagerTests(testContainerFixture)
    {
        [Fact]
        [Description("Ensures that if init has not been run, the appropriate exception is thrown")]
        public async void EnsureNoInitThrows()
        {
            // arrange
            var logger = _fixture.Create<ILogger<S3FileManager>>();

            var fileManager = new S3FileManager(logger);

            // act & assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => fileManager.GetChildContainersAsync(""));
        }

        [Fact]
        [Description("Ensures we are able to report back all of the containers which exist in a given bucket")]
        public async void ListAllWhichExist()
        {
            // arrange
            var logger = _fixture.Create<ILogger<S3FileManager>>();

            var fileManager = new S3FileManager(logger);

            fileManager.Init(
                $"http://s3.us-east-1.localhost.localstack.cloud:{testContainerFixture.S3Port}",
                "test",
                "test"
            );

            string bucketName = Guid.NewGuid().ToString();

            // create a unique container directory
            await fileManager.CreateBucketAsync(bucketName);

            // create a "file structure" as follows
            // file1
            // one/file2
            // one/file3
            // two/file4
            // two/one/file5
            // two/two/file6
            // two/three/file7
            // two/four/file8
            // three (empty)

            CreateFileManagerFile(fileManager, bucketName, "", "file1");
            CreateFileManagerFile(fileManager, bucketName, "one", "file2");
            CreateFileManagerFile(fileManager, bucketName, "one", "file3");
            CreateFileManagerFile(fileManager, bucketName, "two", "file4");
            CreateFileManagerFile(fileManager, bucketName, "two/one", "file5");
            CreateFileManagerFile(fileManager, bucketName, "two/two", "file6");
            CreateFileManagerFile(fileManager, bucketName, "two/three", "file7");
            CreateFileManagerFile(fileManager, bucketName, "two/four", "file8");
            CreateFileManagerFile(fileManager, bucketName, "two", "file9");
            CreateFileManagerFile(fileManager, bucketName, "", "three/"); // creates an empty file, as a folder (by design in AWS)

            // added a sleep here as there are still minor delays in the AWS APIs
            // before files are available, despite the calls being async
            Thread.Sleep(1000);

            // act
            string[] allBuckets = await fileManager.GetChildContainersAsync(bucketName);
            string[] nestedBuckets = await fileManager.GetChildContainersAsync(bucketName, "two");
            string[] nestedInEmptyFolder = await fileManager.GetChildContainersAsync(bucketName, "three/"); // also ensures suffixing with / works

            // assert
            Assert.Equal(7, allBuckets.Length);
            Assert.Equal(4, nestedBuckets.Length);
            Assert.Empty(nestedInEmptyFolder);

            // ensure recursive searching works correctly
            Assert.Contains("two/one/", allBuckets);
            Assert.Contains("two/two/", allBuckets);
            Assert.Contains("two/three/", allBuckets);
            Assert.Contains("two/four/", allBuckets);
        }

        [Fact]
        [Description("Ensures that the recursive fetching of child containers works as expected")]
        public async Task FetchAllChildContainersRecursively()
        {
            // arrange
            var logger = _fixture.Create<ILogger<S3FileManager>>();

            var fileManager = new S3FileManager(logger);

            fileManager.Init(
                $"http://s3.us-east-1.localhost.localstack.cloud:{testContainerFixture.S3Port}",
                "test",
                "test"
            );

            string bucketName = Guid.NewGuid().ToString();

            // create a unique container directory
            await fileManager.CreateBucketAsync(bucketName);

            // create a "file structure" as follows:
            // file1
            // one/file2
            // one/file3
            // two/file4
            // two/one/file5
            // two/two/file6
            // two/three/file7
            // two/four/file8
            // three (empty)

            CreateFileManagerFile(fileManager, bucketName, "", "file1");
            CreateFileManagerFile(fileManager, bucketName, "one", "file2");
            CreateFileManagerFile(fileManager, bucketName, "one", "file3");
            CreateFileManagerFile(fileManager, bucketName, "two", "file4");
            CreateFileManagerFile(fileManager, bucketName, "two/one", "file5");
            CreateFileManagerFile(fileManager, bucketName, "two/two", "file6");
            CreateFileManagerFile(fileManager, bucketName, "two/three", "file7");
            CreateFileManagerFile(fileManager, bucketName, "two/four", "file8");
            CreateFileManagerFile(fileManager, bucketName, "", "three/");

            // added a sleep here as there are still minor delays in the AWS APIs
            // before files are available, despite the calls being async
            Thread.Sleep(1000);

            // act
            var allContainers = new List<string>();
            await fileManager.GetContainersRecursively(bucketName, null, allContainers);

            // assert
            // Ensure we are capturing all folders recursively
            Assert.Equal(7, allContainers.Count);

            // Ensure recursive fetching works correctly for subfolders
            Assert.Contains("two/one/", allContainers);
            Assert.Contains("two/two/", allContainers);
            Assert.Contains("two/three/", allContainers);
            Assert.Contains("two/four/", allContainers);
        }
    }

    public class CreateFile(TestContainerFixture testContainerFixture) : S3FileManagerTests(testContainerFixture)
    {
        [Fact]
        [Description("Ensures that if init has not been run, the appropriate exception is thrown")]
        public async void EnsureNoInitThrows()
        {
            // arrange
            var logger = _fixture.Create<ILogger<S3FileManager>>();

            var fileManager = new S3FileManager(logger);

            // act & assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => fileManager.CreateFileAsync("", "", "", null, new CancellationToken()));
        }

        [Fact]
        [Description("Ensures we are able to create a file in the container")]
        public async void EnsureFileCreated()
        {
            // arrange
            // arrange
            var logger = _fixture.Create<ILogger<S3FileManager>>();
            var fileManager = new S3FileManager(logger);

            string bucketName = Guid.NewGuid().ToString();
            fileManager.Init(
                $"http://s3.us-east-1.localhost.localstack.cloud:{testContainerFixture.S3Port}",
                "test",
                "test"
            );
            await fileManager.CreateBucketAsync(bucketName);


            // act

            // create a file in the root
            await fileManager.CreateContainerAsync(bucketName, null, "one");
            await CreateFileManagerFile(fileManager, bucketName, "", "one");

            // create a file in a folder
            await CreateFileManagerFile(fileManager, bucketName, "folder", "one");

            // assert

            // ensure the file exists and was saved
            bool rootFileSaved = await fileManager.SaveFileAsync(bucketName, "one", Path.GetTempPath());
            Assert.True(rootFileSaved);

            bool nestedFileSaved = await fileManager.SaveFileAsync(bucketName, "folder/one", Path.GetTempPath());
            Assert.True(nestedFileSaved);

            bool missingFileSaved = await fileManager.SaveFileAsync(bucketName, "folder/doesntexist", Path.GetTempPath());
            Assert.False(missingFileSaved);
        }

        [Fact]
        [Description("Ensures we are able to create a large file")]
        public async void EnsureLargeFileCreated()
        {
            // arrange
            // arrange
            var logger = _fixture.Create<ILogger<S3FileManager>>();
            var fileManager = new S3FileManager(logger);

            string bucketName = Guid.NewGuid().ToString();
            fileManager.Init(
                $"http://s3.us-east-1.localhost.localstack.cloud:{testContainerFixture.S3Port}",
                "test",
                "test"
            );
            await fileManager.CreateBucketAsync(bucketName);


            // act

            // create a file in the root
            await fileManager.CreateContainerAsync(bucketName, null, "large");

            byte[] data = new byte[100 * 1024 * 1024];
            using var memoryStream = new MemoryStream(data);
            await fileManager.CreateFileAsync(bucketName, "", "largefile", memoryStream, new CancellationToken());

            // assert

            // ensure the file exists and was saved
            bool rootFileSaved = await fileManager.SaveFileAsync(bucketName, "largefile", Path.GetTempPath());
            Assert.True(rootFileSaved);
        }
    }

    public class SaveFileAsync(TestContainerFixture testContainerFixture) : S3FileManagerTests(testContainerFixture)
    {
        [Fact]
        [Description("Ensures that if init has not been run, the appropriate exception is thrown")]
        public async void EnsureNoInitThrows()
        {
            // arrange
            var logger = _fixture.Create<ILogger<S3FileManager>>();

            var fileManager = new S3FileManager(logger);

            // act & assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => fileManager.SaveFileAsync("", "", ""));
        }
    }

    public class CreateContainer(TestContainerFixture testContainerFixture) : S3FileManagerTests(testContainerFixture)
    {
        [Fact]
        [Description("Ensures that if init has not been run, the appropriate exception is thrown")]
        public async void EnsureNoInitThrows()
        {
            // arrange
            var logger = _fixture.Create<ILogger<S3FileManager>>();

            var fileManager = new S3FileManager(logger);

            // act & assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => fileManager.CreateContainerAsync("", null, ""));
        }

        [Fact]
        [Description("Ensures we are able to create a container")]
        public async void EnsureContainersCreated()
        {
            // arrange
            var logger = _fixture.Create<ILogger<S3FileManager>>();
            var fileManager = new S3FileManager(logger);

            string bucketName = Guid.NewGuid().ToString();
            fileManager.Init(
                $"http://s3.us-east-1.localhost.localstack.cloud:{testContainerFixture.S3Port}",
                "test",
                "test"
            );
            await fileManager.CreateBucketAsync(bucketName);


            // act
            await fileManager.CreateContainerAsync(bucketName, null, "one");
            await fileManager.CreateContainerAsync(bucketName, null, "two");
            await fileManager.CreateContainerAsync(bucketName, "one", "one");
            await fileManager.CreateContainerAsync(bucketName, "one", "two");
            await fileManager.CreateContainerAsync(bucketName, "one", "two");
            await fileManager.CreateContainerAsync(bucketName, "one", "three");

            // assert

            // get the containers created
            string[] rootContainers = await fileManager.GetChildContainersAsync(bucketName);
            string[] oneFolderContainers = await fileManager.GetChildContainersAsync(bucketName, "one");

            // ensure the folder structure is as we expected
            Assert.Equal(5, rootContainers.Length);
            Assert.Equal(3, oneFolderContainers.Length);
        }
    }

    public class CreateBucket(TestContainerFixture testContainerFixture) : S3FileManagerTests(testContainerFixture)
    {
        [Fact]
        [Description("Ensures that if init has not been run, the appropriate exception is thrown")]
        public async void EnsureNoInitThrows()
        {
            // arrange
            var logger = _fixture.Create<ILogger<S3FileManager>>();

            var fileManager = new S3FileManager(logger);

            // act & assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => fileManager.CreateBucketAsync(""));
        }

        [Fact]
        [Description("Ensures we are able to create a new directory bucket")]
        public async void EnsureCanCreateNewBucketWithNoParent()
        {
            // arrange
            var logger = _fixture.Create<ILogger<S3FileManager>>();
            var fileManager = new S3FileManager(logger);

            string bucketName = Guid.NewGuid().ToString();
            fileManager.Init(
                $"http://s3.us-east-1.localhost.localstack.cloud:{testContainerFixture.S3Port}",
                "test",
                "test"
            );

            // act
            bool created = await fileManager.CreateBucketAsync(bucketName);

            // assert

            // ensure API returned properly
            Assert.True(created);

            // ensure the bucket exists by trying to get all containers in the bucket
            string[] buckets = await fileManager.GetChildContainersAsync(bucketName);

            // if it were to be null, the bucket does not exist
            Assert.NotNull(buckets);

            // ensure there's nothing in there as expected
            Assert.Empty(buckets);
        }
    }

    public class GetFile(TestContainerFixture testContainerFixture) : S3FileManagerTests(testContainerFixture)
    {
        [Fact]
        [Description("Ensures that if init has not been run, the appropriate exception is thrown")]
        public async void EnsureNoInitThrows()
        {
            // arrange
            var logger = _fixture.Create<ILogger<S3FileManager>>();

            var fileManager = new S3FileManager(logger);

            // act & assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => fileManager.GetFileAsync("", "", ""));
        }

        [Fact(Skip = "Flaky test, to be investigated.")]
        [Description("Ensures we are able to retrieve a file from the container")]
        public async void EnsureFileCreated()
        {
            // arrange
            // arrange
            var logger = _fixture.Create<ILogger<S3FileManager>>();
            var fileManager = new S3FileManager(logger);

            string bucketName = Guid.NewGuid().ToString();
            fileManager.Init(
                $"http://s3.us-east-1.localhost.localstack.cloud:{testContainerFixture.S3Port}",
                "test",
                "test"
            );
            await fileManager.CreateBucketAsync(bucketName);

            // create a file in the root
            CreateFileManagerFile(fileManager, bucketName, "", "one");

            // create a file in a folder
            CreateFileManagerFile(fileManager, bucketName, "folder", "two");

            // act
            var fileOne = await fileManager.GetFileAsync(bucketName, "one");
            var fileTwo = await fileManager.GetFileAsync(bucketName, "two", "folder");
            var fileDoesntExist = await fileManager.GetFileAsync(bucketName, "doesntexist", "folder");

            // assert

            // ensure the file exists
            Assert.NotNull(fileOne);
            Assert.True(fileOne.Length > 0);

            Assert.NotNull(fileTwo);
            Assert.True(fileTwo.Length > 0);

            Assert.Null(fileDoesntExist);
        }
    }
}
