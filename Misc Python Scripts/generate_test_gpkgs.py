import os
import geopandas as gpd
from shapely.geometry import Polygon
import argparse


def create_invalid_file_too_large_gpkg(output_folder, file_size_limit, valid_gdf, original_layer_name):
    """
    Creates a GeoPackage with enough small polygons to exceed the file size limit,
    ensuring the coordinate system is SRID 3035.

    :param output_folder: Path to the output folder where the invalid GeoPackage will be saved.
    :param file_size_limit: The file size limit in bytes.
    :param valid_gdf: The valid GeoDataFrame loaded from the original GeoPackage.
    :param original_layer_name: The name of the original layer in the valid GeoPackage.
    """
    layer_name = original_layer_name + "_INVALID_FILE_TOO_LARGE"
    small_polygon = Polygon([(0, 0), (0, 1), (1, 1), (1, 0), (0, 0)])  # A small square polygon

    # Start with an empty GeoDataFrame with the desired CRS
    gdf = gpd.GeoDataFrame(columns=valid_gdf.columns, crs="EPSG:3035")
    gdf.set_geometry('geometry', inplace=True)

    file_path = os.path.join(output_folder, 'INVALID_FILE_TOO_LARGE.gpkg')

    # Write initial small GeoDataFrame to file
    gdf.to_file(file_path, layer=layer_name, driver='GPKG', mode='w')

    # Estimate the number of features needed to exceed the file size limit
    estimated_num_features = file_size_limit // 100

    # Create a GeoDataFrame with the estimated number of features and the desired CRS
    large_gdf = gpd.GeoDataFrame({'geometry': [small_polygon] * estimated_num_features}, crs="EPSG:3035")
    large_gdf.to_file(file_path, layer=layer_name, driver='GPKG', mode='w')

    print(f"Created file {file_path} with size exceeding the limit of {file_size_limit} bytes.")


def create_invalid_more_than_one_layer_gpkg(output_folder, valid_gdf, original_layer_name):
    """
    Creates a GeoPackage with more than one layer.

    :param output_folder: Path to the output folder where the invalid GeoPackage will be saved.
    :param valid_gdf: The valid GeoDataFrame loaded from the original GeoPackage.
    :param original_layer_name: The name of the original layer in the valid GeoPackage.
    """
    layer_name = original_layer_name + "_INVALID_MORE_THAN_ONE_LAYER"
    gdf = valid_gdf.copy()
    gdf.to_file(os.path.join(output_folder, 'INVALID_MORE_THAN_ONE_LAYER.gpkg'), layer=layer_name, driver='GPKG')

    # Add a second layer with a different geometry
    gdf['geometry'] = gdf['geometry'].buffer(1)
    gdf.to_file(os.path.join(output_folder, 'INVALID_MORE_THAN_ONE_LAYER.gpkg'), layer=layer_name + '_2', driver='GPKG',
                append=True)

    print(f"Created file {os.path.join(output_folder, 'INVALID_MORE_THAN_ONE_LAYER.gpkg')} with more than one layer.")


def create_invalid_no_features_gpkg(output_folder, valid_gdf, original_layer_name):
    """
    Creates a GeoPackage with the required schema but no features.

    :param output_folder: Path to the output folder where the invalid GeoPackage will be saved.
    :param valid_gdf: The valid GeoDataFrame loaded from the original GeoPackage.
    :param original_layer_name: The name of the original layer in the valid GeoPackage.
    """
    layer_name = original_layer_name + "_INVALID_NO_FEATURES"
    invalid_gpkg_path = os.path.join(output_folder, 'INVALID_NO_FEATURES.gpkg')

    # Create an empty GeoDataFrame with the same schema
    empty_gdf = gpd.GeoDataFrame(columns=valid_gdf.columns)
    empty_gdf.set_geometry('geometry', inplace=True)

    # Save the empty GeoDataFrame to a new GeoPackage
    empty_gdf.to_file(invalid_gpkg_path, layer=layer_name, driver='GPKG')

    print(f"Created file {invalid_gpkg_path} with no features.")


def create_invalid_srs_gpkg(output_folder, valid_gdf, original_layer_name):
    """
    Creates a GeoPackage with an incorrect SRS (27700 instead of 3035).

    :param output_folder: Path to the output folder where the invalid GeoPackage will be saved.
    :param valid_gdf: The valid GeoDataFrame loaded from the original GeoPackage.
    :param original_layer_name: The name of the original layer in the valid GeoPackage.
    """
    layer_name = original_layer_name + "_INVALID_SRS"
    invalid_gpkg_path = os.path.join(output_folder, 'INVALID_SRS.gpkg')

    # Transform the CRS to EPSG:27700 (British National Grid) instead of 3035
    invalid_gdf = valid_gdf.copy()
    invalid_gdf = invalid_gdf.to_crs(epsg=27700)

    # Save the GeoDataFrame with the incorrect CRS to a new GeoPackage
    invalid_gdf.to_file(invalid_gpkg_path, layer=layer_name, driver='GPKG')

    print(f"Created file {invalid_gpkg_path} with incorrect SRS (27700).")


def create_corrupt_gpkg(output_folder, valid_gdf, original_layer_name):
    """
    Creates a corrupt GeoPackage by prepending specific bytes to a valid GeoPackage.

    :param output_folder: Path to the output folder where the corrupt GeoPackage will be saved.
    :param valid_gdf: The valid GeoDataFrame loaded from the original GeoPackage.
    :param original_layer_name: The name of the original layer in the valid GeoPackage.
    """
    layer_name = original_layer_name + "_CORRUPT"
    valid_gpkg_path = os.path.join(output_folder, 'VALID.gpkg')
    corrupt_gpkg_path = os.path.join(output_folder, 'INVALID_CORRUPT_DATA.gpkg')

    # Save the valid GeoDataFrame to a temporary valid GeoPackage
    valid_gdf.to_file(valid_gpkg_path, layer=layer_name, driver='GPKG')

    # Prepend specific bytes to corrupt the GeoPackage
    with open(valid_gpkg_path, 'rb') as f:
        data = f.read()

    corrupt_bytes=b'BADBYTES'

    with open(corrupt_gpkg_path, 'wb') as f:
        # Prepend specific bytes
        f.write(corrupt_bytes)  # Prepend specific bytes
        f.write(data)

    print(f"Created corrupt file {corrupt_gpkg_path} by prepending specific bytes.")


def create_invalid_geometry_gpkg(output_folder, valid_gdf, original_layer_name):
    """
    Creates a GeoPackage with invalid geometries.

    :param output_folder: Path to the output folder where the invalid GeoPackage will be saved.
    :param valid_gdf: The valid GeoDataFrame loaded from the original GeoPackage.
    :param original_layer_name: The name of the original layer in the valid GeoPackage.
    """
    layer_name = original_layer_name + "_INVALID_GEOMETRY"
    invalid_gpkg_path = os.path.join(output_folder, 'INVALID_GEOMETRY.gpkg')

    # Create a GeoDataFrame with an invalid geometry (self-intersecting polygon)
    invalid_polygon = Polygon([(0, 0), (1, 1), (1, 0), (0, 1), (0, 0)])  # This creates a bowtie shape which is invalid
    invalid_gdf = gpd.GeoDataFrame({'geometry': [invalid_polygon]}, columns=valid_gdf.columns)
    invalid_gdf.set_crs(valid_gdf.crs, inplace=True)

    # Save the GeoDataFrame with invalid geometry to a new GeoPackage
    invalid_gdf.to_file(invalid_gpkg_path, layer=layer_name, driver='GPKG')

    print(f"Created file {invalid_gpkg_path} with invalid geometries.")


def main():
    parser = argparse.ArgumentParser(description="Create invalid GeoPackages for testing purposes.")
    parser.add_argument("--input_gpkg", type=str, required=True, help="Path to the valid input GeoPackage.")
    parser.add_argument("--output_folder", type=str, required=True, help="Path to the output folder.")
    parser.add_argument("--file_size_limit", type=int, default=200 * 1024 * 1024,
                        help="File size limit in bytes (default: 1MB).")

    args = parser.parse_args()

    # Read the valid GeoPackage
    valid_gdf = gpd.read_file(args.input_gpkg)
    original_layer_name = os.path.splitext(os.path.basename(args.input_gpkg))[0]

    # Create various invalid GeoPackages
    create_invalid_file_too_large_gpkg(args.output_folder, args.file_size_limit, valid_gdf, original_layer_name)
    # create_invalid_more_than_one_layer_gpkg(args.output_folder, valid_gdf, original_layer_name)
    # create_invalid_no_features_gpkg(args.output_folder, valid_gdf, original_layer_name)
    # create_invalid_srs_gpkg(args.output_folder, valid_gdf, original_layer_name)
    # create_corrupt_gpkg(args.output_folder, valid_gdf, original_layer_name)
    # create_invalid_geometry_gpkg(args.output_folder, valid_gdf, original_layer_name)


if __name__ == "__main__":
    main()
