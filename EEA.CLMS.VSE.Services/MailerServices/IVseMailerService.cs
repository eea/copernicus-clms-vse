using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Services.MailerServices;

public interface IVseMailerService
{
    /// <summary>
    /// Sends a new user "Welcome" email to the listed recipient. 
    /// Directs to the "ResetPassword" page, and provides some information about external logins.
    /// </summary>
    /// <param name="recipientId">The user ID to recieve the email.</param>
    /// <param name="creatorEmail">The email address of the account creator, will be BCCed into the email.</param>
    /// <returns>Returns a task completion.</returns>
    Task<bool> SendAccountCreatedEmail(string recipientId, string? creatorEmail = null);

    /// <summary>
    /// Sends a "Forgot Password" email to the listed recipient. 
    /// Directs to the "ResetPassword" page.
    /// </summary>
    /// <param name="recipientId">The user ID to recieve the email.</param>
    /// <returns>Returns a task completion.</returns>
    Task<bool> SendPasswordResetEmail(string recipientId);

    /// <summary>
    /// Sends a generic "Confirmation" email to the listed recipient. 
    /// Directs to the "ConfirmEmail" page.
    /// </summary>
    /// <param name="recipientId">The user ID to recieve the email.</param>
    /// <returns>Returns a task completion.</returns>
    Task<bool> SendConfirmationEmail(string recipientId);

    /// <summary>
    /// Sends a "New email address" email to the listed recipient. 
    /// Directs to the "ConfirmEmailChange" page.
    /// </summary>
    /// <param name="recipientId">The user ID to recieve the email.</param>
    /// <param name="newEmail">The new email address to be associated with the user.</param>
    /// <returns>Returns a task completion.</returns>
    Task<bool> SendEmailChangedEmail(string recipientId, string newEmail);
}
