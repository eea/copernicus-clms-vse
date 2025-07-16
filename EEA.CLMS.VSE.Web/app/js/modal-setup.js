/**
 * Shows the modal with the given modalId.
 *
 * @param {string} modalId - The ID of the modal to show.
 */
function showModal(modalId) {
    const $modal = $('#' + modalId);

    // Show the modal while disallowing the modal to be closed via clicking the backdrop or via the keyboard
    // Would be good to renable this but need to work out how to capture these events for any callbacks in the c# code
    $modal.modal({
        backdrop: 'static',
        keyboard: false
    });

    $modal.modal('show');
}

/**
 * Hides the modal with the given modalId.
 *
 * @param {string} modalId - The ID of the modal to hide.
 */
function hideModal(modalId) {
    const $modal = $('#' + modalId);

    // Hide the modal
    $modal.modal('hide');
}

// Add functions to the global scope to access them via JS interop calls such as from razor pages
window.showModal = showModal;
window.hideModal = hideModal;