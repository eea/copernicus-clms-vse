import { formatDistanceToNow } from 'date-fns';

/**
 * Returns a human-readable relative time format string.
 * For example, "3 days ago", "10 minutes ago", or "Less than a minute ago".
 * Calculates the difference between the input datetime and the current datetime.
 * 
 * @param {string} dateTimeString The ISO date string to be formatted into relative time.
 * @returns {string} The relative time formatted string.
 */
function formatRelativeDateTime(dateTimeString) {
    const dateTime = new Date(dateTimeString);
    if (isNaN(dateTime.getTime())) {
        console.error(`Invalid datetime string: '${dateTimeString}'.`);
        return "Invalid datetime";
    }

    // Use date-fns to calculate and format the relative time
    const relativeTimePhrase = formatDistanceToNow(dateTime, { addSuffix: true });
    return relativeTimePhrase;
}

// Add functions to the global scope to access them via JS interop calls such as from razor pages
window.formatRelativeDateTime = formatRelativeDateTime;