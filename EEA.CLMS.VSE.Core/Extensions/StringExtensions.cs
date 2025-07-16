using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace EEA.CLMS.VSE.Core.Extensions;

public static class StringExtensions
{
    public static string ToSnakeCase(this string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return input;
        }
        string specialCharReplace = Regex.Replace(input, @"\W+", "_"); // i.e. remove all chars which are not letters, numbers or underscores hello-world => hello_world
        string numberBreakSplit = Regex.Replace(specialCharReplace, @"([a-zA-Z])([0-9])", "$1_$2"); // i.e. OS250K => OS_250K
        string inputCapRecase = Regex.Replace(numberBreakSplit, @"([A-Z]{2,})([A-Z])([a-z0-9])", "$1_$2$3"); // i.e. JBAOffices => JBA_Offices
        string inputCapSplit = Regex.Replace(inputCapRecase, @"([a-z0-9])([A-Z])", "$1_$2").ToLower(); // i.e. ColumnName_2 -> column_name_2
        return inputCapSplit;
    }

    /// <summary>
    /// Return true if the string represents a valid email address.
    /// </summary>
    /// <param name="input">The string to validate.</param>
    /// Copied from https://stackoverflow.com/questions/1365407/c-sharp-code-to-validate-email-address
    public static bool IsValidEmail(this string email)
    {
        string expression = "\\w+([-+.']\\w+)*@\\w+([-.]\\w+)*\\.\\w+([-.]\\w+)*";

        if (Regex.IsMatch(email, expression))
        {
            if (Regex.Replace(email, expression, string.Empty).Length == 0)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Build an HTML element ID based on the given string.
    /// </summary>
    public static string ToElementId(this string input)
    {
        // Remove leading and trailing whitespaces
        input = input.Trim();

        // Replace spaces and hyphens with empty string
        input = Regex.Replace(input, @"[\s-]+", string.Empty);

        // Remove any invalid starting characters (e.g., numbers)
        if (char.IsDigit(input.FirstOrDefault()))
        {
            input = Regex.Replace(input, @"^\d+", string.Empty);
        }

        // Convert the first letter to lowercase
        if (!string.IsNullOrEmpty(input))
        {
            input = char.ToLower(input[0]) + input.Substring(1);
        }

        return input;
    }
}
