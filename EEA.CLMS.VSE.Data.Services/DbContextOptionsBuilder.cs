using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core;
using Npgsql;

namespace EEA.CLMS.VSE.Data.Services;

[ExcludeFromCodeCoverage]
public static class DatabaseContextOptionsBuilder
{
    private static NpgsqlDataSource? _npgsqlDataSource;

    /// <summary>
    /// Maps the database objects used as part of EF
    /// </summary>
    /// <param name="connectionString"></param>
    /// <returns></returns>
    public static NpgsqlDataSource GetDbContextOptions(string connectionString)
    {
        if (_npgsqlDataSource == null)
        {
            var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
            dataSourceBuilder.MapEnum<FileType>();
            dataSourceBuilder.MapEnum<StepType>();
            dataSourceBuilder.MapEnum<ProductLayerType>();
            dataSourceBuilder.MapEnum<ActivityType>();
            dataSourceBuilder.MapEnum<Status>();
            dataSourceBuilder.MapEnum<EstimatorMethod>();

            _npgsqlDataSource = dataSourceBuilder.Build();
        }

        return _npgsqlDataSource;
    }
}
