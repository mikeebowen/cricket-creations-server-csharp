using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CricketCreations.Models
{
    /// <summary>
    /// Represent the BlogPost class.
    /// </summary>
    public class BlogPost
    {
        /// <summary>
        /// Gets or sets Id.
        /// </summary>
        public int? Id { get; set; }

        /// <summary>
        /// Gets or sets Created.
        /// </summary>
        public DateTime Created { get; set; }

        /// <summary>
        /// Gets or sets LastUpdated.
        /// </summary>
        public DateTime LastUpdated { get; set; }

        /// <summary>
        /// Gets or sets Author.
        /// </summary>
        public string Author { get; set; }

        /// <summary>
        /// Gets or sets Title.
        /// </summary>
        [Required]
        public string Title { get; set; }

        /// <summary>
        /// Gets or sets Subtitle.
        /// </summary>
        public string Subtitle { get; set; }

        /// <summary>
        /// Gets or sets Content.
        /// </summary>
        public string Content { get; set; }

        /// <summary>
        /// Gets or sets Image.
        /// </summary>
        public string Image { get; set; }

        /// <summary>
        /// Gets or sets Published.
        /// </summary>
        public bool Published { get; set; } = false;

        /// <summary>
        /// Gets or sets Tags.
        /// </summary>
        public List<Tag> Tags { get; set; } = new List<Tag>();
    }
}
