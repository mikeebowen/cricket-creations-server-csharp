using System.Collections.Generic;
using System.Threading.Tasks;
using CricketCreations.Models;

namespace CricketCreations.Interfaces
{
    /// <summary>
    /// Represent the IPageService interface.
    /// </summary>
    public interface IPageService : IApiService<Page>
    {
        /// <summary>
        /// Retrieves all available pages.
        /// </summary>
        /// <returns>The available pages.</returns>
        public abstract Task<List<Page>> Read();

        /// <summary>
        /// Retrieves pages for administration by user.
        /// </summary>
        /// <param name="userId">The identifier of the user.</param>
        /// <returns>The pages available to the user for administration.</returns>
        public abstract Task<List<Page>> AdminRead(int userId);
    }
}
