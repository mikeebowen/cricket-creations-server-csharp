using CricketCreationsRepository.Models;

namespace CricketCreations.Interfaces
{
    /// <summary>
    /// Represent the IJwtService interface.
    /// </summary>
    public interface IJwtService
    {
        /// <summary>
        /// Creates a security token for a user.
        /// </summary>
        /// <param name="userDTO">The user information to encode in the token.</param>
        /// <returns>The generated security token.</returns>
        public abstract string GenerateSecurityToken(UserDTO userDTO);

        /// <summary>
        /// Creates a refresh token.
        /// </summary>
        /// <returns>The generated refresh token.</returns>
        public abstract string GenerateRefreshToken();
    }
}
