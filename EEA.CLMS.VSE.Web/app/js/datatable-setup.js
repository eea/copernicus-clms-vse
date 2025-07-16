
/**
 * Initialise a DataTable with the specified options.
 *
 * @param {string} tableId - The ID of the table element to initialise as a DataTable.
 * @param {boolean} enableClientSorting - Set whether the client is able to sort the table.
 * @param {number|null} sortColumnIndex - The index of the column to sort by initially. If null, no initial sorting is applied.
 * @param {Object} options - Additional options to override the default settings.
 */
function initialiseDatatable(tableId, enableClientSorting, sortColumnIndex = null, options = {}) {

    // Set default options then override with any provided options
    const defaultOptions = {
        "ordering": false,      // Disables sorting by the client
        "lengthChange": false,  // Disables the ability to change results number per page
        "paging": false,        // Disables pagination
        "info": false,          // Hides the 'Showing 1 to X of Y entries' info
        "searching": false,      // Disable search bar filtering
        order: sortColumnIndex ? [[sortColumnIndex, 'asc']] : [],
        // By default, a row will be added warning there is no data when the tale to init is empty
        // Remove this warning as we may expect an empty table that will be populated after the init of the DataTable
        "language": {
            "emptyTable": " "
        }
    };

    const finalOptions = { ...defaultOptions, ...options };

    $(`#${tableId}`).DataTable(finalOptions);
}

// Add functions to the global scope to access them via JS interop calls such as from razor pages
window.initialiseDatatable = initialiseDatatable;
