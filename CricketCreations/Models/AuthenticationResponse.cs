namespace CricketCreations.Models
{
    /// <summary>
    /// Represent the AuthenticationResponse class.
    /// </summary>
    public class AuthenticationResponse
    {
        /// <summary>
        /// Gets or sets Token.
        /// </summary>
        public string Token { get; set; }

        /// <summary>
        /// Gets or sets RefreshToken.
        /// </summary>
        public string RefreshToken { get; set; }

        /// <summary>
        /// Gets or sets Avatar.
        /// </summary>
        public string Avatar { get; set; }
    }
}
