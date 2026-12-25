using System.Collections.Generic;
using System.Threading.Tasks;
using CricketCreationsRepository.Models;

namespace CricketCreationsRepository.Interfaces
{
    public interface IBlogPostRepository : IRepository<BlogPostDTO>
    {
        /// <summary>
        /// Creates a blog post for a user.
        /// </summary>
        /// <param name="blogPostDTO">The blog post data to create.</param>
        /// <param name="userId">The identifier of the author.</param>
        /// <returns>The created blog post.</returns>
        public abstract Task<BlogPostDTO> Create(BlogPostDTO blogPostDTO, int userId);

        /// <summary>
        /// Retrieves a page of blog posts for administration.
        /// </summary>
        /// <param name="page">The one-based page number.</param>
        /// <param name="count">The maximum number of blog posts to return.</param>
        /// <param name="id">The identifier of the author.</param>
        /// <returns>The requested page of blog posts.</returns>
        public abstract Task<List<BlogPostDTO>> AdminRead(int page, int count, int id);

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
        public abstract Task<List<BlogPostDTO>> ReadByTagName(int page, int count, string tagName);
    }
}
