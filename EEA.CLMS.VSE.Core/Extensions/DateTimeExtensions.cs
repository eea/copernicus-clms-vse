using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace EEA.CLMS.VSE.Core.Extensions;

public static class DateTimeExtensions
{
    // <summary>
    /// Formats a datetime as "X years/months/etc ago"
    /// </summary>
    /// <param name="input">The datetime to convert.</param>
    /// Copied from https://www.codeproject.com/Articles/770323/How-to-Convert-a-Date-Time-to-X-minutes-ago-in-Csh
    public static string ToDaysAgo(this DateTime input, DateTime since)
    {
        TimeSpan span = since - input;
        if (span.Days > 365)
        {
            int years = (span.Days / 365);
            return String.Format("{0} {1} ago",
            years, years == 1 ? "year" : "years");
        }
        if (span.Days > 30)
        {
            int months = (span.Days / 30);
            return String.Format("{0} {1} ago",
            months, months == 1 ? "month" : "months");
        }
        if (span.Days > 0)
            return String.Format("{0} {1} ago",
            span.Days, span.Days == 1 ? "day" : "days");
        if (span.Hours > 0)
            return String.Format("{0} {1} ago",
            span.Hours, span.Hours == 1 ? "hour" : "hours");
        if (span.Minutes > 0)
            return String.Format("{0} {1} ago",
            span.Minutes, span.Minutes == 1 ? "minute" : "minutes");
        if (span.Seconds > 5)
            return String.Format("{0} seconds ago", span.Seconds);
        if (span.Seconds <= 5 && span.TotalSeconds >= 0)
            return "Just now";
        return string.Empty;
    }

    /// <summary>
    /// Formats a DateTime and version number as "Latest (vYYYYMMDD.VersionNumber)" or "vYYYYMMDD.VersionNumber".
    /// </summary>
    /// <param name="versionTimestamp">The datetime representing the version timestamp.</param>
    /// <param name="versionNumber">The version number to include in the formatted string.</param>
    /// <param name="isFirstRecordInDropdown">Whether to indicate this as the latest version when the formatted string is to be used in a dropdown.</param>
    /// <returns>A formatted string with the version timestamp and version number.</returns>
    public static string GetFormattedVersion(this DateTime versionTimestamp, int versionNumber, bool isFirstRecordInDropdown = false)
    {
        return isFirstRecordInDropdown ? $"Latest (v{versionTimestamp:yyyyMMdd}.{versionNumber})" : $"v{versionTimestamp:yyyyMMdd}.{versionNumber}";
    }
}
