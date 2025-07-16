using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace EEA.CLMS.VSE.Data.Services.Extensions;

[ExcludeFromCodeCoverage]
public static class ModelBuilderExtensions
{
    public static void ToSnakeCaseNames(this ModelBuilder builder)
    {
        foreach (var entity in builder.Model.GetEntityTypes())
        {
            string? schemaAndTableName = entity.GetSchemaQualifiedTableName();
            if (string.IsNullOrEmpty(schemaAndTableName))
            {
                throw new NullReferenceException("Table name could not be found when applying snakecase names to tables.");
            }

            string[] schemaTableComponents = schemaAndTableName.Split(".");

            string? schema = null; // subsequent methods expect a null value if schema isn't found.

            if (schemaTableComponents.Length > 1)
            {
                schema = schemaTableComponents[0];
            }

            string? tableName = entity.GetTableName()?.ToSnakeCase();

            if (string.IsNullOrEmpty(tableName))
            {
                throw new NullReferenceException("Table name could not be found when applying snakecase names to tables.");
            }

            // Replace table names
            entity.SetTableName(tableName);

            // Replace column names
            foreach (var property in entity.GetProperties())
            {
                string? columnName = property.GetColumnName(StoreObjectIdentifier.Table(tableName, schema))?.ToSnakeCase();

                property.SetColumnName(columnName);
            }

            // Replace key names
            foreach (var key in entity.GetKeys())
            {
                key.SetName(key.GetName()?.ToSnakeCase());
            }

            // Replace foreign key names
            foreach (var key in entity.GetForeignKeys())
            {
                key.SetConstraintName(key.GetConstraintName()?.ToSnakeCase());
            }

            // Replace index names
            foreach (var index in entity.GetIndexes())
            {
                index.SetDatabaseName(index.Name?.ToSnakeCase());
            }
        }
    }
}
