using System;
using System.ComponentModel.DataAnnotations;

namespace CricketCreations.Models
{
    /// <summary>
    /// Represent the Page class.
    /// </summary>
    public class Page
    {
        /// <summary>
        /// Gets or sets Id.
        /// </summary>
        [Key]
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets Deleted.
        /// </summary>
        public bool Deleted { get; set; } = false;

        /// <summary>
        /// Gets or sets Published.
        /// </summary>
        public bool Published { get; set; } = false;

        /// <summary>
        /// Gets or sets Heading.
        /// </summary>
        [Required]
        [IsUniquePageHeading]
        public string Heading { get; set; }

        /// <summary>
        /// Gets or sets Title.
        /// </summary>
        [Required]
        public string Title { get; set; }

        /// <summary>
        /// Gets or sets Content.
        /// </summary>
        [Required]
        public string Content { get; set; }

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
