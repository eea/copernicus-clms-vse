
namespace EEA.CLMS.VSE.Core.Services.MailerServices;

public interface IMailerService
{
    /// <summary>
    /// Sends an email to the listed recipients
    /// </summary>
    /// <param name="subject">Subject line of the email.</param>
    /// <param name="body">Body of the email. Allows HTML formatting.</param>
    /// <param name="recipients">List of email addresses to recieve the email.</param>
    /// <returns>Returns a task completion.</returns>
    Task<bool> SendEmail(string subject, string body, List<string> recipients);

    /// <summary>
    /// Sends an email to the listed recipients
    /// </summary>
    /// <param name="subject">Subject line of the email.</param>
    /// <param name="body">Body of the email. Allows HTML formatting.</param>
    /// <param name="recipients">List of email addresses to recieve the email.</param>
    /// <param name="cc">List of email addresses to be CCed into the email.</param>
    /// <returns>Returns a task completion.</returns>
    Task<bool> SendEmail(string subject, string body, List<string> recipients, List<string> cc);


    /// <summary>
    /// Sends an email to the listed recipients
    /// </summary>
    /// <param name="subject">Subject line of the email.</param>
    /// <param name="body">Body of the email. Allows HTML formatting.</param>
    /// <param name="recipients">List of email addresses to recieve the email.</param>
    /// <param name="cc">List of email addresses to be CCed into the email.</param>
    /// <param name="bcc">List of email addresses to be BCCed into the email.</param>
    /// <returns>Returns a task completion.</returns>
    Task<bool> SendEmail(string subject, string body, List<string> recipients, List<string> cc, List<string> bcc);
}
