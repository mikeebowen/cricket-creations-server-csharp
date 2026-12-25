using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CricketCreations.Interfaces
{
    /// <summary>
    /// Represent the ILoggerService interface.
    /// </summary>
    public interface ILoggerService
    {
        /// <summary>
        /// Creates an error response for a database update exception.
        /// </summary>
        /// <param name="ex">The database update exception.</param>
        /// <returns>An object result describing the database update error.</returns>
        public abstract ObjectResult Info(DbUpdateException ex);

        /// <summary>
        /// Logs an exception and creates an internal-server-error response.
        /// </summary>
        /// <param name="ex">The exception to log.</param>
        /// <returns>A status-code result for the server error.</returns>
        public abstract StatusCodeResult Error(Exception ex);
    }
}
