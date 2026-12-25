using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using CricketCreations.Services;

namespace CricketCreations.Models
{
    /// <summary>
    /// Represent the User class.
    /// </summary>
    public class User
    {
        /// <summary>
        /// Gets or sets Id.
        /// </summary>
        [Key]
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets RefreshToken.
        /// </summary>
        public string RefreshToken { get; set; }

        /// <summary>
        /// Gets or sets RefreshTokenExpiration.
        /// </summary>
        public DateTime RefreshTokenExpiration { get; set; }

        /// <summary>
        /// Gets or sets Token.
        /// </summary>
        public string Token { get; set; }

        /// <summary>
        /// Gets or sets Name.
        /// </summary>
        [MaxLength(200)]
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets Surname.
        /// </summary>
        public string Surname { get; set; }

        /// <summary>
        /// Gets or sets Email.
        /// </summary>
        [MaxLength(200)]
        [EmailAddress]
        public string Email { get; set; }

        /// <summary>
        /// Gets or sets UserName.
        /// </summary>
        [MaxLength(200)]
        public string UserName { get; set; }

        /// <summary>
        /// Gets or sets Avatar.
        /// </summary>
        [IsValidBase64]
        public string Avatar { get; set; }

        /// <summary>
        /// Gets or sets Role.
        /// </summary>
        public Role Role { get; set; }

        /// <summary>
        /// Gets or sets BlogPosts.
        /// </summary>
        public List<BlogPost> BlogPosts { get; set; } = new List<BlogPost>();

        /// <summary>
        /// Gets or sets Created.
        /// </summary>
        public DateTime Created { get; set; }

        /// <summary>
        /// Gets or sets LastUpdated.
        /// </summary>
        public DateTime LastUpdated { get; set; }

        /// <summary>
        /// Gets or sets ResetCode.
        /// </summary>
        public string ResetCode { get; set; }

        /// <summary>
        /// Gets or sets ResetCodeExpiration.
        /// </summary>
        public DateTime ResetCodeExpiration { get; set; }
    }
}
