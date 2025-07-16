using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.CustomExceptions;
using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Core.ServiceData;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using EEA.CLMS.VSE.Services.MailerServices;
using EEA.CLMS.VSE.Core.Extensions;
using Microsoft.AspNetCore.Identity;

namespace EEA.CLMS.VSE.Services;

public class UserService : IUserService
{
    private readonly IAspNetUserRepository _aspNetUserRepository;
    private readonly UserManager<AspNetUser> _userManager;
    private readonly IVseMailerService _vseMailerService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<UserService> _logger;

    public UserService(IAspNetUserRepository aspNetUserRepository, UserManager<AspNetUser> userManager, IVseMailerService vseMailerService, IHttpContextAccessor httpContextAccessor, ILogger<UserService> logger)
    {
        _aspNetUserRepository = aspNetUserRepository;
        _userManager = userManager;
        _vseMailerService = vseMailerService;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    public async Task<ApplicationUser[]> GetAllApplicationUsers()
    {
        var usersInDatabase = await _aspNetUserRepository.GetAll();

        var roles = await _userManager.GetRolesAsync(usersInDatabase[0]);

        var currentUser = await GetCurrentUserInfo();

        var applicationUsers = new List<ApplicationUser>();

        foreach (var user in usersInDatabase)
        {
            // We base a user's AppicationUserType on their role in the asp_net_roles table
            // A User is consider an InvitedUser if their LastLogin is NULL (they have never logged in before)
            string role = await GetUserRoleAsync(user);
            var userType = MapRoleToApplicationUserType(role, user.LastLogin);
            applicationUsers.Add(new ApplicationUser
            {
                Id = user.Id,
                LastLogin = user.LastLogin,
                DisplayLastLogin = GenerateDisplayLastLogin(user.LastLogin),
                ApplicationUserType = userType,
                Username = user.UserName,
                Name = user.Name,
                Actions = GetActionsForUser(user.Id, currentUser.Id, userType)
            });
        }

        return applicationUsers.ToArray();
    }

    /// <summary>
    /// Retrieves the single role for the specified user.
    /// Throws an exception if the user has more than one role or no roles.
    /// </summary>
    /// <param name="user">The user whose role should be retrived.</param>
    /// <returns>The user's role as a string.</returns>
    public async Task<string> GetUserRoleAsync(AspNetUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);

        if (roles.Count == 0)
        {
            throw new InvalidOperationException($"User {user.UserName} has no roles assigned.");
        }
        if (roles.Count > 1)
        {
            throw new InvalidOperationException($"User {user.UserName} has more than one role.");
        }

        return roles[0];
    }


    /// <summary>
    /// Generates a display string for the specified last login date.
    /// </summary>
    /// <param name="lastLogin">The last login date as a nullable DateTime.</param>
    /// <returns>
    /// A string representing the last login date in ISO 8601 format if the date has a value,
    /// else return null.
    /// </returns>
    public string? GenerateDisplayLastLogin(DateTime? lastLogin)
    {
        return lastLogin.HasValue ? lastLogin.Value.ToString("o") : null;
    }

    /// <summary>
    /// Get actions that can be applied to a specified user.
    /// </summary>
    /// <param name="comparisonUserId">The user ID to check against the current user ID.</param>
    /// <param name="currentUserId">The current logged-in user's ID, can be null.</param>
    /// <returns>
    /// A list of actions that can be applied to the specified user.
    /// </returns>
    public List<ActionType> GetActionsForUser(string comparisonUserId, string currentUserId, ApplicationUserType role)
    {
        // If currentUserId is null or comparisonUserId is the same as currentUserId,
        // instantiate an empty Actions list, otherwise add the default actions for the user.
        // The assumption is that if the currentUserId is null then they won't be able to perform any actions on any of the users.
        // Likewise, a user shouldn't be able to perform actions on themselves.
        var actions = new List<ActionType>();
        if (!string.IsNullOrEmpty(currentUserId) && comparisonUserId != currentUserId)
        {
            actions.Add(ActionType.Edit);
            actions.Add(ActionType.Delete);
        }
        if (role == ApplicationUserType.InvitedUser || role == ApplicationUserType.InvitedAdministrator)
        {
            actions.Add(ActionType.ResendInvite);
        }

        return actions;
    }

    /// <summary>
    /// Retrieves the current logged-in user's information.
    /// </summary>
    /// <returns>
    /// The current logged-in user's information, or null if the user is not authenticated.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the HttpContext is null or when the user is logged in but no user is found.
    /// </exception>
    public async Task<IdentityUser> GetCurrentUserInfo()
    {
        // If the HttpContext is not available then throw an exception
        if (_httpContextAccessor.HttpContext == null)
        {
            throw new InvalidOperationException("HttpContext is not available. This method must be called from a web request.");
        }


        // Also throw an exception if no user is found
        var user = await _userManager.GetUserAsync(_httpContextAccessor.HttpContext.User);
        if (user == null)
        {
            throw new InvalidOperationException("HttpContext User is not available.");
        }

        // Check if the user is authenticated
        if (!_httpContextAccessor.HttpContext.User.Identity.IsAuthenticated)
        {
            // Return null or handle the unauthenticated state as needed
            return null;
        }

        return user;
    }

    /// <summary>
    /// Create a new user using the User Manager.
    /// </summary>
    public async Task<string> CreateUser(string email, string name, ApplicationUserType userType)
    {
        string normalizedEmail = email.ToUpperInvariant();

        // Check if the user already exists and is deactivated
        var existingUser = await _userManager.FindByEmailAsync(email);
        if (existingUser != null)
        {
            if (!existingUser.IsActive)
            {
                throw new UserIsDeactivatedException(existingUser.Id);
            }
        }

        var user = new AspNetUser
        {
            UserName = email,
            Name = name,
            Email = email,
            NormalizedUserName = normalizedEmail,
            NormalizedEmail = normalizedEmail
        };

        // Figure out the asp net role to assign based on the given ApplicationUserType
        string roleName = GetUserRoleName(userType);

        var result = await _userManager.CreateAsync(user);

        if (result.Succeeded)
        {
            var creatorUser = await GetCurrentUserInfo();
            await _vseMailerService.SendAccountCreatedEmail(user.Id, creatorUser.Email);

            // User creation was successful
            _logger.LogInformation($"User created with ID {user.Id}.");

            var roleResult = await _userManager.AddToRoleAsync(user, roleName);

            _logger.LogInformation($"{roleName} role assigned to user.");
        }
        else
        {
            string errorMessage = "";

            // Check for specific common errors
            if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.DuplicateUserName)))
            {
                errorMessage = $"User with username {user.UserName} already exists.";
            }
            else if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.DuplicateEmail)))
            {
                errorMessage = $"User with email {user.Email} already exists.";
            }

            // Add all error messages to one string if they don't contain a common error
            else
            {
                var errorMessages = result.Errors.Select(e => e.Description).ToList();
                errorMessage = $"Error(s) creating user {user.UserName}: {string.Join(", ", errorMessages)}";
            }

            throw new InvalidOperationException(errorMessage);
        }
        return user.Id;
    }

    /// <summary>
    /// Delete a user by setting the user as inactive.
    /// </summary>
    public async Task<string> DeleteUser(string id)
    {
        // Check if the provided id is null or empty
        if (string.IsNullOrEmpty(id))
        {
            throw new ArgumentException("User ID cannot be null or empty.");
        }

        // Retrieve the user by their ID
        var user = await _userManager.FindByIdAsync(id);

        // Check if the user exists in the database
        if (user == null)
        {
            throw new InvalidOperationException($"User with ID {id} not found.");
        }

        // Delete the user - this is done by setting the user as inactive rather than deleting from the database
        // Set the user as inactive
        user.IsActive = false;
        var result = await _userManager.UpdateAsync(user);

        if (result.Succeeded)
        {
            _logger.LogInformation($"User with ID {user.Id} deleted.");
        }
        else
        {
            // Concatenate all error messages
            var errorMessages = result.Errors.Select(e => e.Description).ToList();
            string errorMessage = $"Error(s) deleting user with ID {id}: {string.Join(", ", errorMessages)}";

            throw new InvalidOperationException(errorMessage);
        }
        return user.Id;
    }

    /// <summary>
    /// Reactivate a user by setting the user as active.
    /// </summary>
    public async Task<string> ReactivateUser(string id)
    {
        // Check if the provided id is null or empty
        if (string.IsNullOrEmpty(id))
        {
            throw new ArgumentException("User ID cannot be null or empty.");
        }

        // Retrieve the user by their ID
        var user = await _userManager.FindByIdAsync(id);

        // Check if the user exists in the database
        if (user == null)
        {
            throw new InvalidOperationException($"User with ID {id} not found.");
        }

        // Check the user is currently inactive
        if (user.IsActive)
        {
            throw new InvalidOperationException($"User with ID {id} is already active, cannot reactivate the user.");
        }

        // Reactivate the user
        user.IsActive = true;
        var result = await _userManager.UpdateAsync(user);

        if (result.Succeeded)
        {
            _logger.LogInformation($"User with ID {user.Id} reactivated.");
            await _vseMailerService.SendAccountCreatedEmail(user.Id);
        }
        else
        {
            // Concatenate all error messages
            var errorMessages = result.Errors.Select(e => e.Description).ToList();
            string errorMessage = $"Error(s) reactivating user with ID {id}: {string.Join(", ", errorMessages)}";

            throw new InvalidOperationException(errorMessage);
        }
        return user.Id;
    }

    /// <summary>
    /// Update a user using the User Manager.
    /// </summary>
    public async Task<string> UpdateUser(string id, UserInputModel updateUserModel)
    {
        // Check if the provided id is null or empty
        if (string.IsNullOrEmpty(id))
        {
            throw new ArgumentException("User ID cannot be null or empty.");
        }

        // Retrieve the user by their ID
        var user = await _userManager.FindByIdAsync(id);

        // Check if the user exists in the database
        if (user == null)
        {
            throw new InvalidOperationException($"User with ID {id} not found.");
        }

        // Check the user has a single role in the database
        var currentRoles = await _userManager.GetRolesAsync(user);

        if (currentRoles.Count() != 1)
        {
            throw new InvalidOperationException("Current user does not have exactly one role assigned.");
        }

        // Check the email to use isn't already assigned to another user
        var existingUser = await _userManager.FindByEmailAsync(updateUserModel.Email);
        if (existingUser != null && existingUser.Id != user.Id)
        {
            throw new InvalidOperationException($"Email '{updateUserModel.Email}' is already assigned to another user.");
        }

        // Check for null values
        if (updateUserModel.Email == null || updateUserModel.Name == null || updateUserModel.UserType == null)
        {
            throw new ArgumentException("Found null values in the user input");
        }

        // Validate email format
        if (!updateUserModel.Email.IsValidEmail())
        {
            throw new ArgumentException("Invalid email format.");
        }

        // Get the current and new role to assign
        string currentRole = currentRoles.Single();

        var newUserType = updateUserModel.UserType.Value; // Convert to non-nullable type
        string newRole = GetUserRoleName(newUserType);

        // Check for at least one difference between the current user details and the details to update
        if (user.Email == updateUserModel.Email && currentRole == newRole && user.Name == updateUserModel.Name)
        {
            throw new InvalidOperationException("No user properties are set to be updated.");
        }

        // Update user properties
        user.Email = updateUserModel.Email;
        user.NormalizedEmail = updateUserModel.Email.ToUpperInvariant();

        // UserName is set to the email address
        user.UserName = updateUserModel.Email;
        user.NormalizedUserName = updateUserModel.Email.ToUpperInvariant();

        user.Name = updateUserModel.Name;

        // Update the user in the database
        var result = await _userManager.UpdateAsync(user);

        if (result.Succeeded)
        {
            _logger.LogInformation($"User with ID {user.Id} updated.");

            // Now that the user table has been updated, update the user's role if needed
            if (currentRole != newRole)
            {
                var removeResult = await _userManager.RemoveFromRoleAsync(user, currentRole);
                if (!removeResult.Succeeded)
                {
                    throw new InvalidOperationException($"Failed to remove user from the '{currentRole}' role.");
                }

                var addResult = await _userManager.AddToRoleAsync(user, newRole);
                if (!addResult.Succeeded)
                {
                    throw new InvalidOperationException($"Failed to add user to the '{newRole}' role. The user may now be in an inconsistent state with no role assigned after removing the user from the '{currentRole}' role.");
                }

                _logger.LogInformation($"Role updated for user with ID {user.Id}.");
            }
        }
        else
        {
            // Concatenate all error messages
            var errorMessages = result.Errors.Select(e => e.Description).ToList();
            string errorMessage = $"Error(s) updating user with ID {id}: {string.Join(", ", errorMessages)}";

            throw new InvalidOperationException(errorMessage);
        }
        return user.Id;
    }

    public async Task<bool> ResendEmailInvitation(string id)
    {
        var user = await _aspNetUserRepository.GetById(id, true);
        if (user.LastLogin == null)
        {
            return await _vseMailerService.SendAccountCreatedEmail(user.Id);
        }
        throw new Exception("Cannot resend email invitation, user has already accepted.");
    }

    public async Task<string> GetDisplayNameForUserId(string userId)
    {
        var user = await _aspNetUserRepository.GetById(userId, true);
        return $"{user.Name ?? user.UserName}";
    }

    /// <summary>
    /// Converts a role and LastLogin value to the corresponding ApplicationUserType.
    /// </summary>
    /// <param name="role">The role of the user matching a role in the asp_net_roles table.</param>
    /// <param name="lastLogin">The last login date of the user.</param>
    /// <returns>The corresponding ApplicationUserType.</returns>
    private ApplicationUserType MapRoleToApplicationUserType(string role, DateTime? lastLogin)
    {
        if (role == "Admin")
        {
            return lastLogin.HasValue ? ApplicationUserType.Administrator : ApplicationUserType.InvitedAdministrator;
        }
        if (role == "User")
        {
            return lastLogin.HasValue ? ApplicationUserType.User : ApplicationUserType.InvitedUser;
        }
        throw new InvalidOperationException($"Unknown role: {role}");
    }

    private string GetUserRoleName(ApplicationUserType userType)
    {
        string roleName = userType == ApplicationUserType.Administrator ? "Admin" : "User";
        return roleName;
    }
}
