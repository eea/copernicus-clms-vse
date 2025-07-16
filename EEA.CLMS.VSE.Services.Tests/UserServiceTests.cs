using System.ComponentModel;
using System.Security.Claims;
using AutoFixture;
using AutoFixture.AutoNSubstitute;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.CustomExceptions;
using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using EEA.CLMS.VSE.Services.MailerServices;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using NSubstitute;

namespace EEA.CLMS.VSE.Services.Tests;

public class UserServiceTests
{
    private readonly Fixture _fixture;
    private readonly UserManager<AspNetUser> _userManager;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly HttpContext _httpContext;
    private readonly ClaimsPrincipal _user;
    private readonly ClaimsIdentity _identity;
    private readonly IVseMailerService _vseMailerService;
    private readonly IAspNetUserRepository _aspNetUserRepository;

    protected UserServiceTests()
    {
        _fixture = new Fixture();
        _fixture.Customize(new AutoNSubstituteCustomization());


        // Mock the dependencies GetCurrentUserInfo() depends on

        // Mock and register a mock UserManager with required dependencies
        // Set the dependencies of the UserManager to NULL as they are not required
        _userManager = Substitute.For<UserManager<AspNetUser>>(
            Substitute.For<IUserStore<AspNetUser>>(),
            null, null, null, null, null, null, null, null);
        _fixture.Register(() => _userManager);
        _vseMailerService = _fixture.Freeze<IVseMailerService>();
        _aspNetUserRepository = _fixture.Freeze<IAspNetUserRepository>();

        // Mock and register a HttpContext, ClaimsPrincipal and ClaimsIdentity
        _httpContext = Substitute.For<HttpContext>();

        // Set the user as being authenticated
        _identity = Substitute.For<ClaimsIdentity>();
        _identity.IsAuthenticated.Returns(true);

        _user = Substitute.For<ClaimsPrincipal>();
        _fixture.Register(() => _httpContext);
        _fixture.Register(() => _user);

        _user.Identity.Returns(_identity);

        // Set HttpContextAccessor to return the substituted HttpContext, which returns the substituted user
        _httpContextAccessor = _fixture.Freeze<IHttpContextAccessor>();
        _httpContextAccessor.HttpContext.Returns(_httpContext);
        _httpContext.User.Returns(_user);

        // Set UserManager to return a specific AspNetUser
        var aspNetUser = _fixture.Create<AspNetUser>();
        _userManager.GetUserAsync(_user).Returns(aspNetUser);
    }

    public class GetAllApplicationUsers : UserServiceTests
    {
        [Fact]
        [Description("Ensures we are able to get all users returned from the data layer")]
        public async void EnsureAllRetrieved()
        {
            // arrange
            var lastLogin = DateTime.UtcNow;
            var lastLoginHourAgo = DateTime.UtcNow.AddHours(-1);

            // mock the DAL to return a list of 3 expected users with a known last login
            // Standard user
            var standardUser = _fixture.Create<AspNetUser>();
            _userManager.GetRolesAsync(standardUser).Returns(new List<string> { "User" });
            standardUser.LastLogin = lastLoginHourAgo;

            // Administrator
            var adminUser = _fixture.Create<AspNetUser>();
            _userManager.GetRolesAsync(adminUser).Returns(new List<string> { "Admin" });
            adminUser.LastLogin = lastLogin;

            // Invited user
            var invitedUser = _fixture.Create<AspNetUser>();

            // Invited user
            var invitedAdministrator = _fixture.Create<AspNetUser>();

            // InvitedUsers are still treated as standard users in user service
            // InvitedAdministrators are still treated as standard administrators in user service
            // InvitedUsers have a null LastLogin
            _userManager.GetRolesAsync(invitedUser).Returns(new List<string> { "User" });
            _userManager.GetRolesAsync(invitedAdministrator).Returns(new List<string> { "Admin" });
            invitedUser.LastLogin = null;
            invitedAdministrator.LastLogin = null;

            _fixture.Freeze<IAspNetUserRepository>()
                .GetAll()
                .Returns(new List<AspNetUser>
                {
                    standardUser, adminUser, invitedUser, invitedAdministrator
                });

            var userService = _fixture.Create<UserService>();

            // act
            var users = await userService.GetAllApplicationUsers();

            // assert
            Assert.NotEmpty(users);
            Assert.Equal(4, users.Length);

            // ensure we return one of each user, to ensure we're setting the UserType correctly
            Assert.Single(users.Where(a => a.ApplicationUserType == ApplicationUserType.Administrator));
            Assert.Single(users.Where(a => a.ApplicationUserType == ApplicationUserType.User));
            Assert.Single(users.Where(a => a.ApplicationUserType == ApplicationUserType.InvitedUser));
            Assert.Single(users.Where(a => a.ApplicationUserType == ApplicationUserType.InvitedAdministrator));

            // ensure the string properties being set correctly (NSubstitute will prefix mocked values with the property name, e.g. "Id99247606-ca4c-4cd1-a8cf-9a75581c856d"
            Assert.Equal(4, users.Count(a => a.Id.StartsWith("Id")));
            Assert.Equal(4, users.Count(a => a.Username.StartsWith("UserName")));
            Assert.Equal(4, users.Count(a => a.Name.StartsWith("Name")));

            // ensure we can handle null and specified last logins
            Assert.Equal(2, users.Count(a => a.LastLogin == null));
            Assert.Single(users.Where(a => a.LastLogin == lastLogin));
            Assert.Single(users.Where(a => a.LastLogin == lastLoginHourAgo));
        }
    }

    public class GetCurrentUserInfo : UserServiceTests
    {
        [Fact]
        [Description("Ensures the expected user is returned.")]
        public async void EnsureCurrentUserIsRetrieved()
        {
            // Arrange
            var expectedUser = _fixture.Create<AspNetUser>();
            _userManager.GetUserAsync(_user).Returns(expectedUser);
            var userService = _fixture.Create<UserService>();

            // Act
            var result = await userService.GetCurrentUserInfo();

            // Assert
            Assert.Equal(expectedUser, result);
        }

        [Fact]
        [Description("Ensures InvalidOperationException is thrown when HttpContext is null.")]
        public async Task EnsureExceptionThrownWhenHttpContextIsNull()
        {
            // Arrange
            _httpContextAccessor.HttpContext.Returns((HttpContext)null);
            var userService = _fixture.Create<UserService>();

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => userService.GetCurrentUserInfo());
            Assert.Equal("HttpContext is not available. This method must be called from a web request.", exception.Message);
        }

        [Fact]
        [Description("Ensures InvalidOperationException is thrown when HttpContext.User is null.")]
        public async Task EnsureExceptionThrownWhenHttpContextUserIsNull()
        {
            // Arrange
            _httpContext.User.Returns((ClaimsPrincipal)null);
            var userService = _fixture.Create<UserService>();

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => userService.GetCurrentUserInfo());
            Assert.Equal("HttpContext User is not available.", exception.Message);
        }

        [Fact]
        [Description("Ensures null is returned when the current user is not authenticated.")]
        public async Task EnsureNullIsReturnedWhenNonAuthenticatedUser()
        {
            // Arrange
            _identity.IsAuthenticated.Returns(false);

            var userService = _fixture.Create<UserService>();

            // Act
            var result = await userService.GetCurrentUserInfo();

            // Assert
            Assert.Null(result);
        }
    }

    public class GenerateDisplayLastLogin : UserServiceTests
    {
        [Fact]
        [Description("Ensures the correct ISO 8601 formatted string is returned when lastLogin has a value.")]
        public void EnsureFormattedDateIsReturned()
        {
            // Arrange
            var lastLogin = DateTime.UtcNow;
            string expected = lastLogin.ToString("o");
            var userService = _fixture.Create<UserService>();

            // Act
            string result = userService.GenerateDisplayLastLogin(lastLogin);

            // Assert
            Assert.Equal(expected, result);
        }

        [Fact]
        [Description("Ensure null is returned when lastLogin is null.")]
        public void EnsureNAIsReturned()
        {
            // Arrange
            DateTime? lastLogin = null;
            var userService = _fixture.Create<UserService>();

            // Act
            string result = userService.GenerateDisplayLastLogin(lastLogin);

            // Assert
            Assert.Null(result);
        }
    }

    public class GetActionsForUser : UserServiceTests
    {
        [Fact]
        [Description("Ensures an empty list is returned when comparisonUserId is the same as currentUserId.")]
        public void EnsureNoActionsReturnedWhenSameUser()
        {
            // Arrange
            string comparisonUserId = "test_user_123";
            string currentUserId = "test_user_123";
            var userService = _fixture.Create<UserService>();

            // Act
            var result = userService.GetActionsForUser(comparisonUserId, currentUserId, ApplicationUserType.User);

            // Assert
            Assert.Empty(result);
        }

        [Fact]
        [Description("Ensures a list of default actions are returned when comparisonUserId is different from currentUserId.")]
        public void EnsureDefaultActionsReturnedWhenUsersDiffer()
        {
            // Arrange
            string comparisonUserId = "test_user_123";
            string currentUserId = "test_user_456";
            var expectedActions = new List<ActionType>
            {
                ActionType.Edit,
                ActionType.Delete
            };
            var userService = _fixture.Create<UserService>();

            // Act
            var result = userService.GetActionsForUser(comparisonUserId, currentUserId, ApplicationUserType.User);

            // Assert
            Assert.Equal(expectedActions, result);
        }

        [Fact]
        [Description("Ensures ResendInvite action is returned when supplied role type is Invited.")]
        public void EnsureResendInviteActionReturnedForInvitedUserRole()
        {
            // Arrange
            string comparisonUserId = "test_user_123";
            string currentUserId = "test_user_456";
            var expectedActions = new List<ActionType>
            {
                ActionType.Edit,
                ActionType.Delete,
                ActionType.ResendInvite
            };
            var userService = _fixture.Create<UserService>();

            // Act
            var result = userService.GetActionsForUser(comparisonUserId, currentUserId, ApplicationUserType.InvitedUser);

            // Assert
            Assert.Equal(expectedActions, result);
        }
        [Fact]
        [Description("Ensures ResendInvite action is returned when supplied role type is Invited.")]
        public void EnsureResendInviteActionReturnedForInvitedAdministratorRole()
        {
            // Arrange
            string comparisonUserId = "test_user_123";
            string currentUserId = "test_user_456";
            var expectedActions = new List<ActionType>
            {
                ActionType.Edit,
                ActionType.Delete,
                ActionType.ResendInvite
            };
            var userService = _fixture.Create<UserService>();

            // Act
            var result = userService.GetActionsForUser(comparisonUserId, currentUserId, ApplicationUserType.InvitedAdministrator);

            // Assert
            Assert.Equal(expectedActions, result);
        }
    }

    public class CreateUser : UserServiceTests
    {
        [Fact]
        [Description("Tests the successful creation of a standard user. Checks that the UserManager.CreateAsync method is called with the correct user details, and checks the correct role is assigned.")]
        public async Task CheckCreateUserSucceeds()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string email = "test@test.com";
            var userType = ApplicationUserType.User;
            string expectedRoleName = "User";
            string expectedName = "Name";

            var identityResult = IdentityResult.Success;
            _userManager.CreateAsync(Arg.Any<AspNetUser>()).Returns(identityResult);
            _userManager.AddToRoleAsync(Arg.Any<AspNetUser>(), Arg.Any<string>()).Returns(identityResult);

            // Act
            await userService.CreateUser(email, expectedName, userType);

            // Assert

            // Check user creation is called with correct email
            var userArgument = await _userManager.Received(1).CreateAsync(Arg.Is<AspNetUser>(u =>
                u.Email == email &&
                u.NormalizedEmail == email.ToUpperInvariant() &&
                u.Name == expectedName));

            // Check user role is set to correct email
            await _userManager.Received(1).AddToRoleAsync(Arg.Is<AspNetUser>(u =>
                u.Email == email &&
                u.NormalizedEmail == email.ToUpperInvariant() &&
                u.Name == expectedName), expectedRoleName);
        }

        [Fact]
        [Description("Tests the creation of an invited user. Checks that the UserManager.CreateAsync method is called with the correct user details when an invited user type is provided.")]
        public async Task EnsureInvitedUserIsCreated()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string email = "inviteduser@test.com";
            var userType = ApplicationUserType.InvitedUser;
            string expectedRoleName = "User";
            string expectedName = "Name";

            var identityResult = IdentityResult.Success;
            _userManager.CreateAsync(Arg.Any<AspNetUser>()).Returns(identityResult);
            _userManager.AddToRoleAsync(Arg.Any<AspNetUser>(), Arg.Any<string>()).Returns(identityResult);

            // Act
            await userService.CreateUser(email, expectedName, userType);

            // Assert

            // Check user creation is called with correct email
            var userArgument = await _userManager.Received(1).CreateAsync(Arg.Is<AspNetUser>(u =>
                u.Email == email &&
                u.NormalizedEmail == email.ToUpperInvariant()));

            // Check user role is set to correct email
            await _userManager.Received(1).AddToRoleAsync(Arg.Is<AspNetUser>(u =>
                u.Email == email &&
                u.NormalizedEmail == email.ToUpperInvariant() &&
                u.Name == expectedName), expectedRoleName);
        }

        [Fact]
        [Description("Tests the creation of an administrator user. Checks that the UserManager.CreateAsync method is called with the correct user details when an admin user type is provided.")]
        public async Task EnsureAdministratorIsCreated()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string email = "admin@test.com";
            var userType = ApplicationUserType.Administrator;
            string expectedRoleName = "Admin";
            string expectedName = "Name";


            var identityResult = IdentityResult.Success;
            _userManager.CreateAsync(Arg.Any<AspNetUser>()).Returns(identityResult);
            _userManager.AddToRoleAsync(Arg.Any<AspNetUser>(), Arg.Any<string>()).Returns(identityResult);

            // Act
            await userService.CreateUser(email, expectedName, userType);

            // Assert

            // Check user creation is called with correct email
            await _userManager.Received(1).CreateAsync(Arg.Is<AspNetUser>(u =>
                u.Email == email &&
                u.NormalizedEmail == email.ToUpperInvariant() &&
                u.Name == expectedName));

            // Check user role is set to correct email
            await _userManager.Received(1).AddToRoleAsync(Arg.Is<AspNetUser>(u =>
                u.Email == email &&
                u.NormalizedEmail == email.ToUpperInvariant() &&
                u.Name == expectedName), expectedRoleName);
        }

        [Fact]
        [Description("Checks that an InvalidOperationException is thrown when attempting to create a user with a duplicate username. Checks that the exception message indicates there is a duplicate username.")]
        public async Task EnsureExceptionThrownWhenUsernameAlreadyExists()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string email = "test@test.com";
            var userType = ApplicationUserType.User;
            string expectedName = "Name";

            var identityResult = IdentityResult.Failed(new IdentityError { Code = nameof(IdentityErrorDescriber.DuplicateUserName) });
            _userManager.CreateAsync(Arg.Any<AspNetUser>()).Returns(identityResult);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => userService.CreateUser(email, expectedName, userType));
            Assert.Equal($"User with username {email} already exists.", exception.Message);
        }

        [Fact]
        [Description("Checks that an InvalidOperationException is thrown when attempting to create a user with a duplicate email. Checks that the exception message indicates there is a duplicate email.")]
        public async Task EnsureExceptionThrownWhenEmailAlreadyExists()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string email = "test@test.com";
            var userType = ApplicationUserType.User;
            string expectedName = "Name";

            var identityResult = IdentityResult.Failed(new IdentityError { Code = nameof(IdentityErrorDescriber.DuplicateEmail) });
            _userManager.CreateAsync(Arg.Any<AspNetUser>()).Returns(identityResult);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => userService.CreateUser(email, expectedName, userType));
            Assert.Equal($"User with email {email} already exists.", exception.Message);
        }

        [Fact]
        [Description("Checks that an InvalidOperationException is thrown when other errors occur during user creation. Checks that the exception message concatenates all error descriptions.")]
        public async Task EnsureExceptionThrownWhenOtherErrorsOccur()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string email = "test@test.com";
            var userType = ApplicationUserType.User;
            string expectedName = "Name";

            var identityResult = IdentityResult.Failed(
                new IdentityError { Description = "Error 1" },
                new IdentityError { Description = "Error 2" }
            );
            _userManager.CreateAsync(Arg.Any<AspNetUser>()).Returns(identityResult);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => userService.CreateUser(email, expectedName, userType));
            Assert.Equal($"Error(s) creating user {email}: Error 1, Error 2", exception.Message);
        }

        [Fact]
        [Description("Checks that a UserIsDeactivatedException is thrown when attempting to create a user with an email that already exists but is deactivated.")]
        public async Task EnsureExceptionThrownWhenUserIsDeactivated()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string email = "deactivated@test.com";
            var userType = ApplicationUserType.User;
            string expectedName = "Name";

            var deactivatedUser = _fixture.Build<AspNetUser>()
                .With(u => u.Email, email)
                .With(u => u.NormalizedEmail, email.ToUpperInvariant())
                .With(u => u.IsActive, false)
                .With(u => u.Id, "deactivatedUserId")
                .Create();

            _userManager.FindByEmailAsync(email).Returns(deactivatedUser);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<UserIsDeactivatedException>(() => userService.CreateUser(email, expectedName, userType));
            Assert.Equal("deactivatedUserId", exception.UserId);
        }
    }

    public class DeleteUser : UserServiceTests
    {
        [Fact]
        [Description("Ensures an ArgumentException is thrown when the given user ID is null or empty.")]
        public async Task EnsureExceptionThrownWhenUserIdIsNullOrEmpty()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(() => userService.DeleteUser(null));
            Assert.Equal("User ID cannot be null or empty.", exception.Message);

            exception = await Assert.ThrowsAsync<ArgumentException>(() => userService.DeleteUser(string.Empty));
            Assert.Equal("User ID cannot be null or empty.", exception.Message);
        }

        [Fact]
        [Description("Ensures an InvalidOperationException is thrown when the user is not found.")]
        public async Task EnsureExceptionThrownWhenUserNotFound()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            _userManager.FindByIdAsync(Arg.Any<string>()).Returns((AspNetUser)null);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => userService.DeleteUser("invalid_id"));
            Assert.Equal("User with ID invalid_id not found.", exception.Message);
        }

        [Fact]
        [Description("Ensures the user is deleted / set to inactive successfully.")]
        public async Task EnsureUserSetToInactiveSuccessfully()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string userId = "valid_id";
            var aspNetUser = _fixture.Create<AspNetUser>();
            aspNetUser.IsActive = true;
            _userManager.FindByIdAsync(userId).Returns(aspNetUser);
            _userManager.UpdateAsync(aspNetUser).Returns(IdentityResult.Success);

            // Act
            await userService.DeleteUser(userId);

            // Assert
            Assert.False(aspNetUser.IsActive);
            await _userManager.Received(1).UpdateAsync(aspNetUser);
        }

        [Fact]
        [Description("Ensures an InvalidOperationException is thrown when errors occur during user update.")]
        public async Task EnsureExceptionThrownWhenUpdateFails()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string userId = "valid_id";
            var aspNetUser = _fixture.Create<AspNetUser>();
            _userManager.FindByIdAsync(userId).Returns(aspNetUser);
            var identityResult = IdentityResult.Failed(new IdentityError { Description = "Example error" });
            _userManager.UpdateAsync(aspNetUser).Returns(identityResult);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => userService.DeleteUser(userId));
            Assert.Equal($"Error(s) deleting user with ID {userId}: Example error", exception.Message);
        }
    }

    public class ReactivateUser : UserServiceTests
    {
        [Fact]
        [Description("Ensures an ArgumentException is thrown when the provided user ID is null or empty.")]
        public async Task EnsureExceptionThrownWhenUserIdIsNullOrEmpty()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(() => userService.ReactivateUser(null));
            Assert.Equal("User ID cannot be null or empty.", exception.Message);

            exception = await Assert.ThrowsAsync<ArgumentException>(() => userService.ReactivateUser(string.Empty));
            Assert.Equal("User ID cannot be null or empty.", exception.Message);
        }

        [Fact]
        [Description("Ensures an InvalidOperationException is thrown when the user is not found.")]
        public async Task EnsureExceptionThrownWhenUserNotFound()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            _userManager.FindByIdAsync(Arg.Any<string>()).Returns((AspNetUser)null);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => userService.ReactivateUser("invalid_id"));
            Assert.Equal("User with ID invalid_id not found.", exception.Message);
        }

        [Fact]
        [Description("Ensures an InvalidOperationException is thrown when the user is already active.")]
        public async Task EnsureExceptionThrownWhenUserIsAlreadyActive()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string userId = "activeUserId";

            var activeUser = _fixture.Create<AspNetUser>();
            activeUser.Id = userId;
            activeUser.IsActive = true;

            _userManager.FindByIdAsync(userId).Returns(activeUser);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => userService.ReactivateUser(userId));
            Assert.Equal($"User with ID {userId} is already active, cannot reactivate the user.", exception.Message);
        }

        [Fact]
        [Description("Ensures the user is reactivated successfully.")]
        public async Task EnsureUserReactivatedSuccessfully()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string userId = "inactiveUserId";
            var aspNetUser = _fixture.Create<AspNetUser>();
            aspNetUser.IsActive = false;
            _userManager.FindByIdAsync(userId).Returns(aspNetUser);
            _userManager.UpdateAsync(aspNetUser).Returns(IdentityResult.Success);

            // Act
            await userService.ReactivateUser(userId);

            // Assert
            Assert.True(aspNetUser.IsActive);
            await _userManager.Received(1).UpdateAsync(aspNetUser);
            await _vseMailerService.Received(1).SendAccountCreatedEmail(aspNetUser.Id);

        }

        [Fact]
        [Description("Ensures an InvalidOperationException is thrown when errors occur during user update.")]
        public async Task EnsureExceptionThrownWhenUpdateFails()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string userId = "inactiveUserId";

            var inactiveUser = _fixture.Create<AspNetUser>();
            inactiveUser.Id = userId;
            inactiveUser.IsActive = false;

            _userManager.FindByIdAsync(userId).Returns(inactiveUser);
            var identityResult = IdentityResult.Failed(new IdentityError { Description = "Example error" });
            _userManager.UpdateAsync(inactiveUser).Returns(identityResult);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => userService.ReactivateUser(userId));
            Assert.Equal($"Error(s) reactivating user with ID {userId}: Example error", exception.Message);
        }
    }

    public class UpdateUser : UserServiceTests
    {
        [Fact]
        [Description("Ensures the user is updated successfully.")]
        public async Task EnsureUserUpdatedSuccessfully()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string? id = _fixture.Create<string>();
            var user = _fixture.Create<AspNetUser>();

            var updateUserModel = new UserInputModel
            {
                Email = "test@example.com",
                UserType = ApplicationUserType.User
            };

            _userManager.FindByIdAsync(id).Returns(user);
            _userManager.GetRolesAsync(user).Returns(new List<string> { "User" });
            _userManager.UpdateAsync(user).Returns(IdentityResult.Success);

            // Act
            await userService.UpdateUser(id, updateUserModel);

            // Assert
            await _userManager.Received(1).UpdateAsync(user);
        }

        [Fact]
        [Description("Ensures the user is updated successfully and their role is updated.")]
        public async Task EnsureUserUpdatedSuccessfullyAndRoleUpdated()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string? id = _fixture.Create<string>();
            var user = _fixture.Create<AspNetUser>();

            var updateUserModel = new UserInputModel
            {
                Email = "test@example.com",
                UserType = ApplicationUserType.Administrator // Assume we are changing the user to an admin
            };

            string oldRole = "User";
            string newRole = "Admin";

            _userManager.FindByIdAsync(id).Returns(user);
            _userManager.GetRolesAsync(user).Returns(new List<string> { oldRole });
            _userManager.FindByEmailAsync(updateUserModel.Email).Returns((AspNetUser)null); // No other user with the new email
            _userManager.RemoveFromRoleAsync(user, oldRole).Returns(IdentityResult.Success);
            _userManager.AddToRoleAsync(user, newRole).Returns(IdentityResult.Success);
            _userManager.UpdateAsync(user).Returns(IdentityResult.Success);

            // Act
            await userService.UpdateUser(id, updateUserModel);

            // Assert
            await _userManager.Received(1).FindByIdAsync(id);
            await _userManager.Received(1).UpdateAsync(Arg.Is<AspNetUser>(u =>
                u.Email == updateUserModel.Email &&
                u.NormalizedEmail == updateUserModel.Email.ToUpperInvariant()));

            await _userManager.Received(1).GetRolesAsync(user);
            await _userManager.Received(1).RemoveFromRoleAsync(user, oldRole);
            await _userManager.Received(1).AddToRoleAsync(user, newRole);
        }

        [Fact]
        [Description("Ensures an ArgumentException is thrown when the given user ID is null or empty.")]
        public async Task EnsureExceptionThrownWhenUserIdIsNullOrEmpty()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            var updateUserModel = _fixture.Create<UserInputModel>();

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(() => userService.UpdateUser(null, updateUserModel));
            Assert.Equal("User ID cannot be null or empty.", exception.Message);

            exception = await Assert.ThrowsAsync<ArgumentException>(() => userService.UpdateUser(string.Empty, updateUserModel));
            Assert.Equal("User ID cannot be null or empty.", exception.Message);
        }

        [Fact]
        [Description("Ensures an InvalidOperationException is thrown when the user is not found.")]
        public async Task EnsureExceptionThrownWhenUserNotFound()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string id = "user_id_that_does_not_exist";
            var updateUserModel = _fixture.Create<UserInputModel>();

            _userManager.FindByIdAsync(id).Returns((AspNetUser)null);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => userService.UpdateUser(id, updateUserModel));
            Assert.Equal($"User with ID {id} not found.", exception.Message);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        [Description("Ensures an InvalidOperationException is thrown when the user does not have exactly one role.")]
        public async Task EnsureExceptionThrownBasedOnRoleCount(int roleCount)
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string id = "test_user_id";
            var user = _fixture.Create<AspNetUser>();
            var updateUserModel = _fixture.Create<UserInputModel>();

            _userManager.FindByIdAsync(id).Returns(user);

            var roles = new List<string>();
            for (int i = 0; i < roleCount; i++)
            {
                roles.Add($"ExampleRole{i}");
            }
            _userManager.GetRolesAsync(user).Returns(roles);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => userService.UpdateUser(id, updateUserModel));
            Assert.Equal("Current user does not have exactly one role assigned.", exception.Message);
        }

        [Fact]
        [Description("Ensures an InvalidOperationException is thrown when the email to update with is already assigned to another user.")]
        public async Task EnsureExceptionThrownWhenEmailAlreadyInUse()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string? id = _fixture.Create<string>();
            var user = _fixture.Create<AspNetUser>();
            var updateUserModel = _fixture.Create<UserInputModel>();

            var existingUser = _fixture.Create<AspNetUser>();

            _userManager.FindByIdAsync(id).Returns(user);
            _userManager.GetRolesAsync(user).Returns(new List<string> { "User" });
            _userManager.FindByEmailAsync(updateUserModel.Email).Returns(existingUser);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => userService.UpdateUser(id, updateUserModel));
            Assert.Equal($"Email '{updateUserModel.Email}' is already assigned to another user.", exception.Message);
        }

        [Theory]
        [InlineData(null, ApplicationUserType.User)]
        [InlineData("test@example.com", null)]
        [InlineData(null, null)]
        [Description("Ensures an ArgumentException is thrown when the UserInputModel has null values.")]
        public async Task EnsureExceptionThrownWhenUserInputModelHasNullValues(string email, ApplicationUserType? userType)
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string? id = _fixture.Create<string>();
            var user = _fixture.Create<AspNetUser>();
            string expectedName = "Name";

            var updateUserModel = new UserInputModel
            {
                Email = email,
                Name = expectedName,
                UserType = userType
            };

            _userManager.FindByIdAsync(id).Returns(user);
            _userManager.GetRolesAsync(user).Returns(new List<string> { "User" });

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(() => userService.UpdateUser(id, updateUserModel));
            Assert.Equal("Found null values in the user input", exception.Message);
        }

        [Fact]
        [Description("Ensures an ArgumentException is thrown when the email format is invalid.")]

        // IsValidEmail() is tested as part of StringExtensionsTests, so no need to test many different parameters here
        public async Task EnsureExceptionThrownWhenEmailIsInvalid()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string? id = _fixture.Create<string>();
            var user = _fixture.Create<AspNetUser>();
            string expectedName = "Name";

            var updateUserModel = new UserInputModel
            {
                Email = "invalid/email",
                Name = expectedName,
                UserType = ApplicationUserType.User
            };

            _userManager.FindByIdAsync(id).Returns(user);
            _userManager.GetRolesAsync(user).Returns(new List<string> { "User" });

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(() => userService.UpdateUser(id, updateUserModel));
            Assert.Equal("Invalid email format.", exception.Message);
        }

        [Fact]
        [Description("Ensures an InvalidOperationException is thrown when no changes are detected.")]
        public async Task EnsureExceptionThrownWhenNoChangesDetected()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string? id = _fixture.Create<string>();
            var user = _fixture.Create<AspNetUser>();
            string expectedName = "Name";

            string existingEmail = "example@test.com";
            user.Email = existingEmail;
            user.Name = expectedName;

            var updateUserModel = new UserInputModel
            {
                // Email will be null in this model and the returned AspNetUser
                Email = existingEmail,
                Name = expectedName,
                UserType = ApplicationUserType.User
            };

            _userManager.FindByIdAsync(id).Returns(user);
            _userManager.GetRolesAsync(user).Returns(new List<string> { "User" });

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => userService.UpdateUser(id, updateUserModel));
            Assert.Equal("No user properties are set to be updated.", exception.Message);
        }

        [Fact]
        [Description("Ensures an InvalidOperationException is thrown when errors occur during user role removal.")]
        public async Task EnsureExceptionThrownWhenRemoveUserRoleFails()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string? id = _fixture.Create<string>();
            var user = _fixture.Create<AspNetUser>();

            var updateUserModel = new UserInputModel
            {
                Email = "example@test.com",
                UserType = ApplicationUserType.Administrator
            };

            _userManager.FindByIdAsync(id).Returns(user);
            _userManager.GetRolesAsync(user).Returns(new List<string> { "User" });
            _userManager.UpdateAsync(user).Returns(IdentityResult.Success);
            _userManager.RemoveFromRoleAsync(user, "User").Returns(IdentityResult.Failed(new IdentityError { Description = "Failed to remove role" }));

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => userService.UpdateUser(id, updateUserModel));
            Assert.Equal("Failed to remove user from the 'User' role.", exception.Message);
        }

        [Fact]
        [Description("Ensures an InvalidOperationException is thrown when errors occur during user role addition.")]
        public async Task EnsureExceptionThrownWhenAddUserRoleFails()
        {
            // Arrange
            var userService = _fixture.Create<UserService>();
            string? id = _fixture.Create<string>();
            var user = _fixture.Create<AspNetUser>();

            var updateUserModel = new UserInputModel
            {
                Email = "example@test.com",
                UserType = ApplicationUserType.Administrator
            };

            _userManager.FindByIdAsync(id).Returns(user);
            _userManager.GetRolesAsync(user).Returns(new List<string> { "User" });
            _userManager.UpdateAsync(user).Returns(IdentityResult.Success);
            _userManager.RemoveFromRoleAsync(user, "User").Returns(IdentityResult.Success);
            _userManager.AddToRoleAsync(user, "Admin").Returns(IdentityResult.Failed(new IdentityError { Description = "Failed to add role" }));

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => userService.UpdateUser(id, updateUserModel));
            Assert.Equal("Failed to add user to the 'Admin' role. The user may now be in an inconsistent state with no role assigned after removing the user from the 'User' role.", exception.Message);
        }
    }
    public class GetDisplayNameForUserId : UserServiceTests
    {
        [Fact]
        [Description("Ensures the expected name is returned.")]
        public async void EnsureUsernameIsRetrieved()
        {
            // Arrange
            var userId = _fixture.Create<string>();
            var expectedUser = _fixture.Create<AspNetUser>();
            expectedUser.Id = userId;
            _aspNetUserRepository.GetById(userId, true).Returns(expectedUser);

            var userService = _fixture.Create<UserService>();

            // Act
            var result = await userService.GetDisplayNameForUserId(userId);

            // Assert
            Assert.Equal(expectedUser.Name, result);
        }
        [Fact]
        [Description("Ensures the expected UserName is returned if a user has no name.")]
        public async void EnsureUserNameIsRetrievedIfNameNotPresent()
        {
            // Arrange
            var userId = _fixture.Create<string>();
            var expectedUser = _fixture.Create<AspNetUser>();
            expectedUser.Id = userId;
            expectedUser.Name = null;
            _aspNetUserRepository.GetById(userId, true).Returns(expectedUser);

            var userService = _fixture.Create<UserService>();

            // Act
            var result = await userService.GetDisplayNameForUserId(userId);

            // Assert
            Assert.Equal(expectedUser.UserName, result);
        }
    }

    public class ResendEmailInvitationTests : UserServiceTests
    {
        [Fact]
        [Description("Ensures the expected name is returned.")]
        public async void EnsureInvitationIsResent()
        {
            // Arrange
            var recipient = _fixture.Create<AspNetUser>();
            recipient.LastLogin = null;
            _aspNetUserRepository.GetById(recipient.Id, true).Returns(recipient);

            var userService = _fixture.Create<UserService>();

            // Act
            var result = await userService.ResendEmailInvitation(recipient.Id);

            // Assert
            await _vseMailerService.Received(1).SendAccountCreatedEmail(recipient.Id);
        }

        [Fact]
        [Description("Ensures the expected name is returned.")]
        public async void EnsureInvitationIsResent_ThrowsOnAccountActive()
        {
            // Arrange
            var recipient = _fixture.Create<AspNetUser>();
            recipient.LastLogin = DateTime.UtcNow;
            _aspNetUserRepository.GetById(recipient.Id, true).Returns(recipient);

            var userService = _fixture.Create<UserService>();

            // Act & Assert
            await Assert.ThrowsAsync<Exception>(() => userService.ResendEmailInvitation(recipient.Id));
        }
    }
}
