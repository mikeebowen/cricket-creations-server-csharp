using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using CricketCreationsDatabase;
using CricketCreationsDatabase.Models;
using CricketCreationsRepository.Interfaces;
using CricketCreationsRepository.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.Logging.Abstractions;

namespace CricketCreationsRepository.Repositories
{
    public class TagRepository : ITagRepository
    {
        private static readonly MapperConfiguration _config = new MapperConfiguration(
            config =>
                config.CreateMap<Tag, TagDTO>()
                    .ForMember(dest => dest.BlogPosts, opt => opt.MapFrom(tag => tag.BlogPosts.Select(b => _convertToBlogPostDTO(b))))
                    .ReverseMap()
                    .ForMember(dest => dest.BlogPosts, opt => opt.MapFrom(tag => tag.BlogPosts.Select(b => _convertToBlogPost(b)))),
            NullLoggerFactory.Instance);

        private static readonly MapperConfiguration _config2 = new MapperConfiguration(
            config =>
                config.CreateMap<BlogPost, BlogPostDTO>()
                    .ForMember(dest => dest.Tags, opt => opt.Ignore())
                    .ReverseMap(),
            NullLoggerFactory.Instance);

        private static readonly IMapper _mapper = _config.CreateMapper();
        private static readonly IMapper _blogPostMapper = _config2.CreateMapper();

        private readonly CricketCreationsContext _context;

        public TagRepository(CricketCreationsContext context)
        {
            _context = context;
        }

        /// <inheritdoc />
        public async Task<List<TagDTO>> Read()
        {
            List<Tag> tags = await _context.Tag.Where(t => t.Deleted == false).ToListAsync();

            List<TagDTO> tagDTOs = tags.Select(t => _convertToTagDTO(t)).ToList();
            return tagDTOs;
        }

        /// <inheritdoc />
        public async Task<TagDTO> Read(int tagId)
        {
            Tag tag = await _context.Tag.Where(tag => tag.Id == tagId).Include(t => t.BlogPosts).AsNoTracking().FirstAsync();
            tag.BlogPosts = tag.BlogPosts.Select(b => new BlogPost()
            {
                Id = b.Id,
                LastUpdated = b.LastUpdated,
                Title = b.Title,
            }).ToList();
            return _convertToTagDTO(tag);
        }

        /// <inheritdoc />
        public async Task<List<TagDTO>> Read(int page, int count)
        {
            List<Tag> tags = await _context.Tag.Skip((page - 1) * count).Take(count).ToListAsync();
            return tags.Select(b => _convertToTagDTO(b)).ToList();
        }

        /// <inheritdoc />
        public async Task<TagDTO> Create(TagDTO tagDTO, int blogPostId, int userId)
        {
            User user = await _context.User.FindAsync(userId);
            BlogPost blogPost = await _context.BlogPost.FindAsync(blogPostId);
            Tag newTag;

            Tag dbTag = await _context.Tag.Where(t => t.Name == tagDTO.Name).FirstOrDefaultAsync();

            if (dbTag == null)
            {
                newTag = _convertToTag(tagDTO);
            }
            else
            {
                newTag = dbTag;
            }

            blogPost.Tags.Add(newTag);
            user.Tags.Add(newTag);

            if (newTag.Users == null)
            {
                newTag.Users = new List<User>();
            }

            newTag.Users.Add(user);
            newTag.BlogPosts.Add(blogPost);

            _context.Tag.Add(newTag);
            await _context.SaveChangesAsync();
            return _convertToTagDTO(newTag);
        }

        /// <inheritdoc />
        public async Task<int> GetCount()
        {
            return await _context.Tag.Where(t => t.Deleted == false).CountAsync();
        }

        /// <inheritdoc />
        public async Task<int> GetCount(int id)
        {
            User user = await _context.User.FindAsync(id);
            return user.Tags.Where(t => t.Deleted == false).Count();
        }

        /// <inheritdoc />
        public async Task<int> GetCountOfBlogPosts(string tagName)
        {
            List<Tag> tags = await _context.Tag.Where(t => t.Name == tagName).Include(x => x.BlogPosts).ToListAsync();
            int total = 0;

            foreach (Tag tag in tags)
            {
                if (tag.BlogPosts != null)
                {
                    total += tag.BlogPosts.Count();
                }
            }

            return total;
        }

        /// <summary>
        /// Gets the number of tags with the specified name.
        /// </summary>
        /// <param name="tagName">The tag name to count.</param>
        /// <returns>The number of tags with the specified name.</returns>
        public async Task<int> GetCount(string tagName)
        {
            return await _context.Tag.Where(t => t.Name == tagName).CountAsync();
        }

        /// <inheritdoc />
        public async Task<List<TagDTO>> Read(int page, int count, int id)
        {
            User user = await _context.User.FindAsync(id);
            List<Tag> tags = user.Tags.Where(t => t.Deleted == false).Skip((page - 1) * count).Take(count).ToList();
            return tags.Select(b => _convertToTagDTO(b)).ToList();
        }

        /// <summary>
        /// Retrieves a page of blog posts associated with a tag name.
        /// </summary>
        /// <param name="page">The one-based page number.</param>
        /// <param name="count">The maximum number of blog posts to return.</param>
        /// <param name="tagName">The name of the tag.</param>
        /// <returns>The requested page of associated blog posts.</returns>
        public async Task<List<BlogPostDTO>> Read(int page, int count, string tagName)
        {
            List<Tag> tags = await _context.Tag.Where(t => t.Name == tagName).ToListAsync();
            List<BlogPost> blogPosts = new List<BlogPost>();

            foreach (Tag tag in tags)
            {
                foreach (BlogPost blogPost in tag.BlogPosts)
                {
                    blogPosts.Add(blogPost);
                }
            }

            return blogPosts.Skip((page - 1) * count).Take(count).Select(x => _convertToBlogPostDTO(x)).ToList();
        }

        /// <inheritdoc />
        public async Task<TagDTO> Update(TagDTO tagDTO, int userId)
        {
            User user = await _context.User.FindAsync(userId);

            Tag tag = await _context.Tag.Where(tag => tag.Id == tagDTO.Id).Include(t => t.BlogPosts).FirstAsync();
            List<BlogPost> newBlogPosts = null;
            if (tagDTO.BlogPosts != null)
            {
                newBlogPosts = tagDTO.BlogPosts.Select(b =>
                {
                    BlogPost blogPost;
                    if (b.Id != null)
                    {
                        blogPost = _context.BlogPost.Where(bb => bb.Id == b.Id).First();
                        return blogPost;
                    }
                    else
                    {
                        blogPost = _convertToBlogPost(b);
                        return blogPost;
                    }
                }).ToList();
            }

            if (tag != null && (user.Role == Role.Administrator || tag.Users.Contains(user)))
            {
                Tag updatedTag = _convertToTag(tagDTO);
                _context.Entry(tag).CurrentValues.SetValues(updatedTag);
                if (newBlogPosts != null)
                {
                    tag.BlogPosts = newBlogPosts;
                }

                PropertyEntry property = _context.Entry(tag).Property("Created");

                if (property != null)
                {
                    _context.Entry(tag).Property("Created").IsModified = false;
                }

                await _context.SaveChangesAsync();
                return _convertToTagDTO(tag);
            }

            return null;
        }

        /// <inheritdoc />
        public async Task<bool> Delete(int id)
        {
            Tag tag = await _context.Tag.FindAsync(id);
            if (tag != null)
            {
                tag.Deleted = true;
                await _context.SaveChangesAsync();
                return true;
            }

            return false;
        }

        private static BlogPost _convertToBlogPost(BlogPostDTO blogPostDTO)
        {
            if (blogPostDTO == null)
            {
                return null;
            }

            return _blogPostMapper.Map<BlogPost>(blogPostDTO);
        }

        private static BlogPostDTO _convertToBlogPostDTO(BlogPost blogPost)
        {
            if (blogPost == null)
            {
                return null;
            }

            return _blogPostMapper.Map<BlogPostDTO>(blogPost);
        }

        private TagDTO _convertToTagDTO(Tag tag)
        {
            if (tag == null)
            {
                return null;
            }

            return _mapper.Map<TagDTO>(tag);
        }

        private Tag _convertToTag(TagDTO tagDTO)
        {
            if (tagDTO == null)
            {
                return null;
            }

            return _mapper.Map<Tag>(tagDTO);
        }
    }
}
