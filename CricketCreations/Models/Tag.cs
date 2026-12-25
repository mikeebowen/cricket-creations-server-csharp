using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CricketCreations.Models
{
    /// <summary>
    /// Represent the Tag class.
    /// </summary>
    public class Tag
    {
        /// <summary>
        /// Gets or sets Id.
        /// </summary>
        public int? Id { get; set; }

        /// <summary>
        /// Gets or sets Name.
        /// </summary>
        [Required]
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets BlogPosts.
        /// </summary>
        public ICollection<BlogPost> BlogPosts { get; set; } = new List<BlogPost>();

        /// <summary>
        /// Gets or sets Created.
        /// </summary>
        public DateTime Created { get; set; }

        /// <summary>
        /// Gets or sets LastUpdated.
        /// </summary>
        public DateTime LastUpdated { get; set; }
    }
}
