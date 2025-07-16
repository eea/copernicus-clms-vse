using Microsoft.AspNetCore.Components.Forms;
using NetTopologySuite.IO;
using System.Data.SQLite;
using System.Data.Common;

namespace EEA.CLMS.VSE.Services.FileServices;

/// <summary>
/// Services related to handling GeoPackages.
/// The methods take in IBrowserFile objects for convenience given they will only be used in the context of browser file uploads.
/// </summary>
public class GeoPackageFileVerificationService : GenericFileVerificationService, IGeoPackageFileVerificationService
{

    // LAEA Europe
    private const int RequiredSrid = 3035;

    /// <summary>
    /// Checks if a GeoPackage file is valid and performs various validation checks.
    /// </summary>
    /// <param name="file">The GeoPackage file to validate.</param>
    /// <param name="checkForSingleLayer">Specifies whether to perform the single-layer check.</param>
    /// <returns>The first validation error that is found or a specified string if the GeoPackage is valid.</returns>
    public async Task<string> IsValidGeoPackageAsync(IBrowserFile file, bool checkForSingleLayer = true)
    {
        if (file == null || string.IsNullOrEmpty(file.Name) || !IsValidFileType(file, ["gpkg"]))
        {
            return "File is either null or not a .gpkg file.";
        }

        // Save the gpkg to a temporary file for validation
        var tempFilePath = await SaveFileToTempAsync(file);
        try
        {
            using (var conn = new SQLiteConnection($"Data Source={tempFilePath};"))
            {
                conn.Open();

                // Preliminary check: Ensure the file is a valid GeoPackage by checking for expected tables
                if (!await IsGeoPackageValidAsync(conn))
                {
                    return "The GeoPackage file is corrupted or not a valid GeoPackage.";
                }

                // Perform additional validation checks

                // Optionally perform the single-layer check
                if (checkForSingleLayer && !await CheckForSingleLayerAsync(conn))
                {
                    return "The GeoPackage does not contain exactly one layer.";
                }

                if (!await CheckForNonEmptyGeoPackageAsync(conn))
                {
                    return "The GeoPackage is empty (contains no rows).";
                }

                if (!await CheckForValidGeometriesAsync(conn))
                {
                    return "The GeoPackage contains invalid geometries (e.g., self-intersecting geometries).";
                }

                if (!await CheckForValidSrsAsync(conn))
                {
                    return "The GeoPackage must use the LAEA Europe Spatial Reference System (SRID 3035).";
                }

                // All checks passed, GeoPackage is valid
                return "The GeoPackage is valid.";
            }
        }
        catch (Exception ex)
        {
            return $"An error occurred while validating the GeoPackage: {ex.Message}";
        }
        finally
        {
            // Ensure the temporary file is deleted
            File.Delete(tempFilePath);
        }
    }

    //TODO This could be moved to a more generic service
    /// <summary>
    /// Saves an uploaded file to a temporary location on the server.
    /// </summary>
    /// <param name="file">The file to save.</param>
    /// <returns>The path to the temporary file.</returns>
    public async Task<string> SaveFileToTempAsync(IBrowserFile file)
    {
        var tempFilePath = Path.GetTempFileName();
        using (var fileStream = new FileStream(tempFilePath, FileMode.Create))
        {
            // 200 MB max file size
            await file.OpenReadStream(maxAllowedSize: 1024 * 1024 * 200).CopyToAsync(fileStream);
        }
        return tempFilePath;
    }

    /// <summary>
    /// Checks if the GeoPackage file is a valid GeoPackage (not corrupt).
    /// </summary>
    /// <param name="conn">The SQLite connection to the GeoPackage database.</param>
    /// <returns>True if the GeoPackage is valid else false.</returns>
    public async Task<bool> IsGeoPackageValidAsync(SQLiteConnection conn)
    {
        try
        {
            // Try to execute a basic query to check if the gpkg_contents table exists
            using (var cmd = new SQLiteCommand("SELECT name FROM sqlite_master WHERE type='table' AND name='gpkg_contents';", conn))
            {
                var tableName = await cmd.ExecuteScalarAsync();

                // If the query returns a result, the gpkg_contents table exists and the GeoPackage is considered valid
                return tableName != null;
            }
        }
        catch
        {
            // If any exception occurs, the GeoPackage is not valid
            return false;
        }
    }

    /// <summary>
    /// Checks if the GeoPackage contains a single layer by counting the entries in the gpkg_contents table.
    /// gpkg_contents is a metadata table included in every GeoPackage.
    /// </summary>
    /// <param name="conn">The SQLite connection to the GeoPackage database.</param>
    /// <returns>True if there is exactly one layer else false.</returns>
    public async Task<bool> CheckForSingleLayerAsync(SQLiteConnection conn)
    {
        using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM gpkg_contents;", conn))
        {
            var count = Convert.ToInt32(cmd.ExecuteScalar());
            return await Task.FromResult(count == 1);
        }
    }

    /// <summary>
    /// Checks if the GeoPackage is not empty by checking that the feature tables listed in the gpkg_contents table contain rows.
    /// </summary>
    /// <param name="conn">The SQLite connection to the GeoPackage database.</param>
    /// <returns>True if there is at least one feature table with rows, otherwise false.</returns>
    public async Task<bool> CheckForNonEmptyGeoPackageAsync(SQLiteConnection conn)
    {
        // Query to get all table names from gpkg_contents that have data type as 'features'
        // Avoids selecting layers that just contain attributes or tiles
        const string query = "SELECT \"table_name\" FROM \"gpkg_contents\" WHERE \"data_type\" = 'features';";

        using (var cmd = new SQLiteCommand(query, conn))
        {
            using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    var tableName = reader.GetString(0);

                    // Check if the feature table contains any rows
                    using (var tableCmd = new SQLiteCommand($"SELECT COUNT(*) FROM \"{tableName}\";", conn))
                    {
                        var rowCount = Convert.ToInt32(await tableCmd.ExecuteScalarAsync());
                        if (rowCount > 0)
                        {
                            // Return true if any rows are found
                            return true;
                        }
                    }
                }
            }
        }

        // Return false if no feature table contains rows
        return false;
    }

    /// <summary>
    /// Checks the GeoPackage contains a specific Spatial Reference System (SRS).
    /// gpkg_spatial_ref_sys is a metadata table included in every GeoPackage.
    /// </summary>
    /// <param name="conn">The SQLite connection to the GeoPackage database.</param>
    /// <returns>True if the specified SRID exists else false.</returns>
    public async Task<bool> CheckForValidSrsAsync(SQLiteConnection conn)
    {
        // Query to check for the specific SRID
        var querySpecificSrid = $"SELECT COUNT(*) FROM gpkg_spatial_ref_sys WHERE srs_id = {RequiredSrid};";
        using (var cmdSpecificSrid = new SQLiteCommand(querySpecificSrid, conn))
        {
            var countSpecificSrid = Convert.ToInt32(await cmdSpecificSrid.ExecuteScalarAsync());
            return countSpecificSrid > 0; // Return true if the specific SRID exists
        }
    }

    /// <summary>
    /// Checks if the geometries in the GeoPackage are valid by reading all geometry columns
    /// from all tables and verifying their validity.
    /// </summary>
    /// <param name="conn">The SQLite connection to the GeoPackage database.</param>
    /// <returns>True if all geometries are valid else false.</returns>
    public async Task<bool> CheckForValidGeometriesAsync(SQLiteConnection conn)
    {
        var reader = new GeoPackageGeoReader();

        try
        {
            // Retrieve table names and their geometry columns
            var tableGeometryColumns = await GetTableGeometryColumnsAsync(conn);

            // Validate geometries for each table
            foreach (var (tableName, geometryColumn) in tableGeometryColumns)
            {
                if (!await AreAllGeometriesValidInTableAsync(conn, tableName, geometryColumn, reader))
                {
                    // Stop checking if any invalid geometry is found
                    return false;
                }
            }

            // All geometries are valid
            return true;
        }
        catch (Exception ex)
        {
            return false;
        }
    }

    /// <summary>
    /// Retrieves table names and their geometry columns from the gpkg_geometry_columns table.
    /// gpkg_geometry_columns is a metadata table built into every GeoPackage.
    /// </summary>
    /// <param name="conn">The SQLite connection to the GeoPackage database.</param>
    /// <returns>A dictionary with table names as keys and geometry column names as values.</returns>
    internal async Task<Dictionary<string, string>> GetTableGeometryColumnsAsync(SQLiteConnection conn)
    {
        var tableGeometryColumns = new Dictionary<string, string>();
        const string query = "SELECT table_name, column_name FROM gpkg_geometry_columns;";

        using var cmd = new SQLiteCommand(query, conn);
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            tableGeometryColumns[reader.GetString(0)] = reader.GetString(1);
        }

        return tableGeometryColumns;
    }

    /// <summary>
    /// Validates all geometries in a specific table of a GeoPackage.
    /// </summary>
    /// <param name="conn">The SQLite connection to the GeoPackage database.</param>
    /// <param name="tableName">The name of the table containing geometries.</param>
    /// <param name="geometryColumn">The name of the geometry column in the table.</param>
    /// <param name="reader">The GeoPackageGeoReader instance for reading geometries.</param>
    /// <returns>True if all geometries are valid else false.</returns>
    internal async Task<bool> AreAllGeometriesValidInTableAsync(SQLiteConnection conn, string tableName, string geometryColumn, GeoPackageGeoReader reader)
    {
        string query = $"SELECT \"{geometryColumn}\" FROM \"{tableName}\";";
        using var cmd = new SQLiteCommand(query, conn);
        using var dataReader = await cmd.ExecuteReaderAsync();

        while (await dataReader.ReadAsync())
        {
            if (!await IsGeometryValidAsync(dataReader, geometryColumn, reader))
            {
                // Return false if any invalid geometry is found
                return false;
            }
        }

        // All geometries in the table are valid
        return true;
    }

    /// <summary>
    /// Checks if a specific geometry is valid.
    /// </summary>
    /// <param name="reader">The data reader containing the geometry data.</param>
    /// <param name="geometryColumn">The name of the geometry column.</param>
    /// <param name="geoReader">The GeoPackageGeoReader used to read geometries.</param>
    /// <returns>True if the geometry is valid else false.</returns>
    internal async Task<bool> IsGeometryValidAsync(DbDataReader reader, string geometryColumn, GeoPackageGeoReader geoReader)
    {
        // Null geometries are treated as valid
        if (await reader.IsDBNullAsync(reader.GetOrdinal(geometryColumn)))
        {
            return true;
        }

        byte[] geomData = (byte[])reader[geometryColumn];
        try
        {
            var geometry = geoReader.Read(geomData);
            return geometry.IsValid;
        }
        catch
        {
            // Treats any exception during reading as an invalid geometry
            return false;
        }
    }
}