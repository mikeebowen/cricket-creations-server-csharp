using System.Threading.Tasks;
using CricketCreationsRepository.Models;

namespace CricketCreationsRepository.Interfaces
{
    public interface IUserRepository
    {
        /// <summary>
        /// Retrieves a user by identifier.
        /// </summary>
        /// <param name="id">The identifier of the user.</param>
        /// <returns>The matching user, if found.</returns>
        public abstract Task<UserDTO> GetUser(int id);

        /// <summary>
        /// Checks a user's credentials.
        /// </summary>
        /// <param name="userName">The user's name.</param>
        /// <param name="password">The submitted password.</param>
        /// <returns>The matching user, if the credentials are valid.</returns>
        public abstract Task<UserDTO> CheckPassword(string userName, string password);

        /// <summary>
        /// Changes a user's password.
        /// </summary>
        /// <param name="userId">The identifier of the user.</param>
        /// <param name="password">The new password.</param>
        /// <returns><see langword="true"/> if the password was changed; otherwise, <see langword="false"/>.</returns>
        public abstract Task<bool> UpdatePassword(int userId, string password);

        /// <summary>
        /// Creates a user with the supplied password.
        /// </summary>
        /// <param name="userDTO">The user data to create.</param>
        /// <param name="password">The user's password.</param>
        /// <returns>The created user.</returns>
        public abstract Task<UserDTO> Create(UserDTO userDTO, string password);

        /// <summary>
        /// Updates a user's stored data.
        /// </summary>
        /// <param name="userDTO">The user data to update.</param>
        /// <returns>The updated user, if the update succeeds.</returns>
        public abstract Task<UserDTO> Update(UserDTO userDTO);

        /// <summary>
        /// Validates a refresh token for a user.
        /// </summary>
        /// <param name="id">The identifier of the user.</param>
        /// <param name="token">The refresh token to validate.</param>
        /// <returns>The user when the refresh token is valid.</returns>
        public abstract Task<UserDTO> CheckRefreshToken(int id, string token);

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
        public abstract Task<UserDTO> ValidateResetCode(int id, string resetCode);
    }
}
