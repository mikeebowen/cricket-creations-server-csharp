using System.Threading.Tasks;
using CricketCreationsRepository.Models;

namespace CricketCreationsRepository.Interfaces
{
    public interface ITagRepository : IRepository<TagDTO>
    {
        /// <summary>
        /// Creates a tag and associates it with a blog post and user.
        /// </summary>
        /// <param name="tagDTO">The tag data to create.</param>
        /// <param name="blogPostId">The identifier of the blog post.</param>
        /// <param name="userId">The identifier of the user.</param>
        /// <returns>The created tag.</returns>
        public abstract Task<TagDTO> Create(TagDTO tagDTO, int blogPostId, int userId);

        /// <summary>
        /// Gets the number of blog posts associated with a tag.
        /// </summary>
        /// <param name="tagName">The name of the tag.</param>
        /// <returns>The number of associated blog posts.</returns>
        public abstract Task<int> GetCountOfBlogPosts(string tagName);
    }
}
