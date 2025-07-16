/**
 * Triggers the download of a file using a stream provided by the Blazor application.
 * Creates a temporary object URL for the file stream and then automatically triggers the browser to download the file.
 * 
 * @param {string} fileName The name to give to the downloaded file.
 * @param {DotNetStreamReference} streamRef The file stream provided by Blazor.
 * @returns {Promise} Resolves when the download is triggered or rejects if an error occurs.
 */
async function DownloadFile(fileName, streamRef, mimeType) {
    // Create a Blob with the correct MIME type
    const data = await streamRef.arrayBuffer();
    const blob = new Blob([data], { type: mimeType });

    // Create a temporary URL for the Blob
    const url = URL.createObjectURL(blob);

    // Create a hidden anchor element to trigger the download
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.style.display = 'none';  // Ensure the link doesn't appear on the page

    // Append the link to the body, trigger the download, and remove the link
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);

    // Clean up the temporary URL
    URL.revokeObjectURL(url);

    // Resolve the promise once the download is triggered
    return Promise.resolve();
}

// Add functions to the global scope to access them via JS interop calls such as from razor pages
window.DownloadFile = DownloadFile;