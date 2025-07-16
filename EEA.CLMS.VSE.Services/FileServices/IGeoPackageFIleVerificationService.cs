using System.Data.Common;
using System.Data.SQLite;
using System.Threading.Tasks;
using EEA.CLMS.VSE.Core.Services.FileServices;
using Microsoft.AspNetCore.Components.Forms;
using NetTopologySuite.IO;

namespace EEA.CLMS.VSE.Services.FileServices;

public interface IGeoPackageFileVerificationService : IFileVerificationService
{
    /// <summary>
    /// Checks if the GeoPackage is valid.
    /// </summary>
    /// <param name="file">The GeoPackage file to validate.</param>
    /// <param name="checkForSingleLayer">Specifies whether to perform the single-layer check.</param>
    /// <returns>A string detailing the validation result of the GeoPackage.</returns>
    Task<string> IsValidGeoPackageAsync(IBrowserFile file, bool checkForSingleLayer = true);

    /// <summary>
    /// Checks if the GeoPackage contains valid geometries.
    /// </summary>
    /// <param name="conn">The SQLite connection representing the GeoPackage.</param>
    Task<bool> CheckForValidGeometriesAsync(SQLiteConnection conn);

    /// <summary>
    /// Checks if the GeoPackage contains valid Spatial Reference Systems (SRS).
    /// </summary>
    /// <param name="conn">The SQLite connection representing the GeoPackage.</param>
    Task<bool> CheckForValidSrsAsync(SQLiteConnection conn);

    /// <summary>
    /// Checks if the GeoPackage is not empty.
    /// </summary>
    /// <param name="conn">The SQLite connection representing the GeoPackage.</param>
    Task<bool> CheckForNonEmptyGeoPackageAsync(SQLiteConnection conn);

    /// <summary>
    /// Checks if the GeoPackage contains exactly one layer.
    /// </summary>
    /// <param name="conn">The SQLite connection representing the GeoPackage.</param>
    Task<bool> CheckForSingleLayerAsync(SQLiteConnection conn);
}