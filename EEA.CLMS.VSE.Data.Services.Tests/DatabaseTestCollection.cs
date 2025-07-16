using EEA.CLMS.VSE.Data.Services.Tests.Fixtures;

namespace EEA.CLMS.VSE.Data.Services.Tests;

/// <summary>
/// Manages the fixture for the DatabaseTestCollection ICollectionFixture
/// </summary>
[CollectionDefinition(nameof(DatabaseTestCollection))]
public class DatabaseTestCollection : ICollectionFixture<DatabaseFixture>;
