using System.Security.Claims;
using System.Threading.Tasks;
using CricketCreations.Models;

namespace CricketCreations.Interfaces
{
    /// <summary>
    /// Represent the IUserService interface.
    /// </summary>
    public interface IUserService
    {
        /// <summary>
        /// Retrieves a user by identifier.
        /// </summary>
        /// <param name="id">The identifier of the user.</param>
        /// <returns>The matching user, if found.</returns>
        public abstract Task<User> GetUser(int id);

        /// <summary>
        /// Creates a user from the supplied registration details.
        /// </summary>
        /// <param name="newUser">The user registration details.</param>
        /// <returns>The created user.</returns>
        public abstract Task<User> Create(NewUser newUser);

        /// <summary>
        /// Updates a user's profile.
        /// </summary>
        /// <param name="user">The profile values to apply.</param>
        /// <param name="id">The identifier of the user.</param>
        /// <returns>The updated user, if the update succeeds.</returns>
        public abstract Task<User> Update(NewUser user, int id);

        /// <summary>
        /// Checks a user's credentials.
        /// </summary>
        /// <param name="userName">The user's name.</param>
        /// <param name="password">The submitted password.</param>
        /// <returns>The matching user, if the credentials are valid.</returns>
        public abstract Task<User> CheckPassword(string userName, string password);

        /// <summary>
        /// Changes a user's password.
        /// </summary>
        /// <param name="userId">The identifier of the user.</param>
        /// <param name="password">The new password.</param>
        /// <returns><see langword="true"/> if the password was changed; otherwise, <see langword="false"/>.</returns>
        public abstract Task<bool> UpdatePassword(int userId, string password);

        /// <summary>
        /// Validates a refresh token and returns refreshed authentication data.
        /// </summary>
        /// <param name="id">The identifier of the user.</param>
        /// <param name="refreshToken">The refresh token to validate.</param>
        /// <returns>Authentication data when the refresh token is valid.</returns>
        public abstract Task<AuthenticationResponse> CheckRefreshToken(int id, string refreshToken);

        /// <summary>
        /// Determines whether a user identifier exists.
        /// </summary>
        /// <param name="id">The identifier to check.</param>
        /// <returns><see langword="true"/> if the identifier is valid; otherwise, <see langword="false"/>.</returns>
        public abstract Task<bool> IsValidId(int id);

        /// <summary>
        /// Logs a user out by invalidating their authentication state.
        /// </summary>
        /// <param name="id">The identifier of the user.</param>
        /// <returns><see langword="true"/> if the user was logged out; otherwise, <see langword="false"/>.</returns>
        public abstract Task<bool> Logout(int id);

        /// <summary>
        /// Gets the user identifier from the claims principal.
        /// </summary>
        /// <param name="user">The authenticated principal.</param>
        /// <returns>A flag indicating whether the identifier was parsed and the parsed identifier.</returns>
        public abstract (bool IdBool, int IdInt) GetId(ClaimsPrincipal user);

        /// <summary>
        /// Sends a password reset code to the specified email address.
        /// </summary>
        /// <param name="emailAddress">The email address of the user.</param>
        /// <returns><see langword="true"/> if the reset code request was accepted; otherwise, <see langword="false"/>.</returns>
        public abstract Task<bool> SetResetPasswordCode(string emailAddress);

        /// <summary>
        /// Validates a password reset code for a user.
        /// </summary>
        /// <param name="id">The identifier of the user.</param>
        /// <param name="resetCode">The reset code to validate.</param>
        /// <returns>The user associated with the valid reset code, if any.</returns>
        public abstract Task<User> ValidateResetCode(int id, string resetCode);
    }
}
