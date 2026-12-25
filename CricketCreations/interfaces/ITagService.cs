using System.Threading.Tasks;
using CricketCreations.Models;

namespace CricketCreations.Interfaces
{
    /// <summary>
    /// Represent the ITagService interface.
    /// </summary>
    public interface ITagService : IApiService<Tag>
    {
        /// <summary>
        /// Creates a tag and associates it with a blog post and user.
        /// </summary>
        /// <param name="tag">The tag to create.</param>
        /// <param name="blogPostId">The identifier of the blog post.</param>
        /// <param name="userId">The identifier of the user.</param>
        /// <returns>The created tag.</returns>
        public abstract Task<Tag> Create(Tag tag, int blogPostId, int userId);

        /// <summary>
        /// Gets the number of blog posts associated with a tag.
        /// </summary>
        /// <param name="tagName">The name of the tag.</param>
        /// <returns>The number of associated blog posts.</returns>
        public abstract Task<int> GetCountOfBlogPosts(string tagName);
    }
}
