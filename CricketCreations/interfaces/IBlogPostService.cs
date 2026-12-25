using System.Collections.Generic;
using System.Threading.Tasks;
using CricketCreations.Models;

namespace CricketCreations.Interfaces
{
    /// <summary>
    /// Represent the IBlogPostService interface.
    /// </summary>
    public interface IBlogPostService : IApiService<BlogPost>
    {
        /// <summary>
        /// Retrieves a page of blog posts for administration.
        /// </summary>
        /// <param name="page">The one-based page number.</param>
        /// <param name="count">The maximum number of blog posts to return.</param>
        /// <param name="userId">The identifier of the author.</param>
        /// <returns>The requested page of blog posts.</returns>
        public abstract Task<List<BlogPost>> AdminRead(int page, int count, int userId);

        /// <summary>
        /// Gets the number of published blog posts for a user.
        /// </summary>
        /// <param name="userId">The identifier of the author.</param>
        /// <returns>The number of published blog posts.</returns>
        public abstract Task<int> GetPublishedCount(int userId);

        /// <summary>
        /// Retrieves a page of published blog posts with the specified tag.
        /// </summary>
        /// <param name="page">The one-based page number.</param>
        /// <param name="count">The maximum number of blog posts to return.</param>
        /// <param name="tagName">The tag name to filter by.</param>
        /// <returns>The matching published blog posts.</returns>
        public abstract Task<List<BlogPost>> ReadByTagName(int page, int count, string tagName);
    }
}
