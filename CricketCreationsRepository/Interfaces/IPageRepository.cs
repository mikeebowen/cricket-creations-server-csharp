using System.Collections.Generic;
using System.Threading.Tasks;
using CricketCreationsRepository.Models;

namespace CricketCreationsRepository.Interfaces
{
    public interface IPageRepository : IRepository<PageDTO>
    {
        /// <summary>
        /// Creates a page for a user.
        /// </summary>
        /// <param name="pageDTO">The page data to create.</param>
        /// <param name="userId">The identifier of the user.</param>
        /// <returns>The created page.</returns>
        public abstract Task<PageDTO> Create(PageDTO pageDTO, int userId);

        /// <summary>
        /// Determines whether a page heading is unused.
        /// </summary>
        /// <param name="pageHeading">The heading to check.</param>
        /// <returns><see langword="true"/> if the heading is unused; otherwise, <see langword="false"/>.</returns>
        public abstract bool IsUniquePageHeading(string pageHeading);

        /// <summary>
        /// Determines whether a page heading is unused by another page.
        /// </summary>
        /// <param name="pageHeading">The heading to check.</param>
        /// <param name="id">The identifier of the page to exclude.</param>
        /// <returns><see langword="true"/> if the heading is unused by another page; otherwise, <see langword="false"/>.</returns>
        public abstract bool IsUniquePageHeading(string pageHeading, int id);

        /// <summary>
        /// Retrieves pages for administration by user.
        /// </summary>
        /// <param name="id">The identifier of the user.</param>
        /// <returns>The pages available to the user for administration.</returns>
        public abstract Task<List<PageDTO>> AdminRead(int id);
    }
}
