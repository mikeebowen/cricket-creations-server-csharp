namespace CricketCreations.Models
{
    /// <summary>
    /// Represent the CheckRefreshTokenRequest class.
    /// </summary>
    public class CheckRefreshTokenRequest
    {
        /// <summary>
        /// Gets or sets Id.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets RefreshToken.
        /// </summary>
        public string RefreshToken { get; set; }
    }
}
