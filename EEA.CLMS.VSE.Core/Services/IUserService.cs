using EEA.CLMS.VSE.Core.CustomExceptions;
using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Core.ServiceData;
using Microsoft.AspNetCore.Identity;

namespace EEA.CLMS.VSE.Core.Services;

/// <summary>
/// Service contract definitions for interacting with users
/// </summary>
public interface IUserService
{
    /// <summary>
    /// Returns only active users
    /// </summary>
    /// <returns>An array of all Application Users</returns>
    Task<ApplicationUser[]> GetAllApplicationUsers();

    /// <summary>
    /// Create a new user
    /// </summary>
    /// <param name="email">The email of the user</param>
    /// <param name="userType">The user type to assign the user to</param>
    /// <returns>The ID of the created user</returns>
    /// <exception cref="UserIsDeactivatedException">Thrown if the user already exists but is deactivated</exception>
    Task<string> CreateUser(string email, string name, ApplicationUserType userType);

    /// <summary>
    /// Update an existing user
    /// </summary>
    /// <param name="id">The ID of the user to update</param>
    /// <param name="userInputModel">An object defining the fields to update with their corresponding values</param>
    /// <returns>The ID of the updated user</returns>
    Task<string> UpdateUser(string id, UserInputModel userInputModel);

    /// <summary>
    /// Delete an existing user
    /// </summary>
    /// <param name="id">The ID of the user to delete</param>
    /// <returns>The ID of the deleted user</returns>
    Task<string> DeleteUser(string id);


    /// <summary>
    /// Reactivate/undelete an existing user
    /// </summary>
    /// <param name="id">The ID of the user to reactivate</param>
    /// <returns>The ID of the reactivated user</returns>
    Task<string> ReactivateUser(string id);

    /// <summary>
    /// Gets the current user, based on the HttpContext
    /// </summary>
    /// <returns></returns>
    Task<IdentityUser> GetCurrentUserInfo();

    /// <summary>
    /// Gets the user's name formatted as FirstName LastName, based on the passed userId
    /// </summary>
    /// <returns></returns>
    Task<string> GetDisplayNameForUserId (string userId);

    /// <summary>
    /// Resends the email invitation for an invited user.
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public Task<bool> ResendEmailInvitation(string id);
}
