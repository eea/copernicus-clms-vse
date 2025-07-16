using EEA.CLMS.VSE.Services.Tests.Fixtures;

namespace EEA.CLMS.VSE.Core.Tests;

/// <summary>
/// Manages the fixture for the S3TestCollection ICollectionFixture
/// </summary>
[CollectionDefinition(nameof(TestContainerCollection))]
public class TestContainerCollection : ICollectionFixture<TestContainerFixture>;
