using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CricketCreations.Models
{
    /// <summary>
    /// Represent the PasswordReset class.
    /// </summary>
    public class PasswordReset
    {
        /// <summary>
        /// Gets or sets EmailAddress.
        /// </summary>
        public string EmailAddress { get; set; }

        /// <summary>
        /// Gets or sets ResetCode.
        /// </summary>
        public string ResetCode { get; set; }
    }
}
