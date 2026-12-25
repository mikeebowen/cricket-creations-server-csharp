namespace CricketCreations.Models
{
    /// <summary>
    /// Represent the NewUser class.
    /// </summary>
    public class NewUser
    {
        // [Required]
        // [MaxLength(200)]
        /// <summary>
        /// Gets or sets Name.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets Surname.
        /// </summary>
        public string Surname { get; set; }

        // [Required]
        // [MaxLength(200)]
        // [EmailAddress]
        /// <summary>
        /// Gets or sets Email.
        /// </summary>
        public string Email { get; set; }

        // [Required]
        // [MaxLength(200)]
        /// <summary>
        /// Gets or sets UserName.
        /// </summary>
        public string UserName { get; set; }

        // [Required]
        // [MaxLength(200)]
        /// <summary>
        /// Gets or sets Password.
        /// </summary>
        public string Password { get; set; }

        /// <summary>
        /// Gets or sets Avatar.
        /// </summary>
        [IsValidBase64]
        public string Avatar { get; set; }
    }
}
