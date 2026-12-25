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
    public class BlogPostRepository : IBlogPostRepository
    {
        private static readonly MapperConfiguration _config = new MapperConfiguration(
            c =>
            {
                c.CreateMap<BlogPost, BlogPostDTO>()
                .ForMember(dest => dest.Tags, opt => opt.MapFrom(b => b.Tags.Select(t => _convertToTagDTO(t))))
                .ForMember(dest => dest.Author, opt => opt.MapFrom(bp => string.Concat(bp.User.Name, ' ', bp.User.Surname)))
                .ReverseMap()
                .ForMember(dest => dest.Tags, opt => opt.MapFrom(b => b.Tags.Select(t => _convertToTag(t))))
                .ForMember(dest => dest.Created, opt => opt.Ignore());
            },
            NullLoggerFactory.Instance);

        private static readonly MapperConfiguration _tagConfig = new MapperConfiguration(
            context =>
                context.CreateMap<Tag, TagDTO>()
                    .ForMember(t => t.BlogPosts, options => options.Ignore())
                    .ReverseMap(),
            NullLoggerFactory.Instance);

        private static readonly IMapper _mapper = _config.CreateMapper();
        private static readonly IMapper _tagMapper = _tagConfig.CreateMapper();

        private readonly CricketCreationsContext _context;

        public BlogPostRepository(CricketCreationsContext context)
        {
            _context = context;
        }

        /// <inheritdoc />
        public async Task<List<BlogPostDTO>> Read()
        {
            List<BlogPost> blogPosts = await _context.BlogPost.Where(x => !x.Deleted && x.Published).Include(b => b.Tags).Include(bb => bb.User).ToListAsync();
            return blogPosts.Select(b => _convertToBlogPostDTO(b)).ToList();
        }

        /// <inheritdoc />
        public async Task<List<BlogPostDTO>> Read(int page, int count)
        {
            List<BlogPost> blogPosts = await _context.BlogPost
                                        .Where(b => b.Deleted == false && b.Published == true)
                                        .OrderByDescending(s => s.Created)
                                        .Skip((page - 1) * count)
                                        .Take(count)
                                        .Include(b => b.Tags)
                                        .Include(b => b.User)
                                        .ToListAsync();

            return blogPosts.Select(b => _convertToBlogPostDTO(b)).ToList();
        }

        /// <inheritdoc />
        public async Task<List<BlogPostDTO>> Read(int page, int count, int id)
        {
            List<BlogPost> blogPosts = await _context.BlogPost
                                        .Include(b => b.User)
                                        .Where(b => !b.Deleted && b.Published && b.User.Id == id)
                                        .OrderByDescending(s => s.Created)
                                        .Skip((page - 1) * count)
                                        .Take(count)
                                        .Include(b => b.Tags)
                                        .Include(b => b.User)
                                        .ToListAsync();

            return blogPosts.Select(b => _convertToBlogPostDTO(b)).ToList();
        }

        /// <inheritdoc />
        public async Task<List<BlogPostDTO>> AdminRead(int page, int count, int id)
        {
            List<BlogPost> blogPosts = await _context.BlogPost
                                        .Include(b => b.User)
                                        .Where(b => !b.Deleted && b.User.Id == id)
                                        .OrderByDescending(s => s.Created)
                                        .Skip((page - 1) * count)
                                        .Take(count)
                                        .Include(b => b.Tags)
                                        .Include(b => b.User)
                                        .ToListAsync();

            return blogPosts.Select(b => _convertToBlogPostDTO(b)).ToList();
        }

        /// <inheritdoc />
        public async Task<List<BlogPostDTO>> ReadByTagName(int page, int count, string tagName)
        {
            Tag tag = await _context.Tag.Where(t => t.Name.ToLower() == tagName.ToLower()).FirstOrDefaultAsync();
            List<BlogPost> blogPosts = null;

            if (tag != null)
            {
                blogPosts = await _context.BlogPost
                                           .Include(b => b.Tags)
                                           .Include(b => b.User)
                                           .Where(b => b.Deleted == false && b.Published == true && b.Tags.Contains(tag))
                                           .OrderByDescending(s => s.Created)
                                           .Skip((page - 1) * count).Take(count)
                                           .ToListAsync();
            }
            else
            {
                blogPosts = await _context.BlogPost
                                           .Include(b => b.Tags)
                                           .Include(b => b.User)
                                           .Where(b => b.Deleted == false && b.Published)
                                           .OrderByDescending(s => s.Created)
                                           .Skip((page - 1) * count).Take(count)
                                           .ToListAsync();
            }

            return blogPosts.Select(b => _convertToBlogPostDTO(b)).ToList();
        }

        /// <inheritdoc />
        public async Task<BlogPostDTO> Read(int id)
        {
            BlogPost blogPost = await _context.BlogPost.Include(bp => bp.User).Where(b => b.Id == id && !b.Deleted && b.Published).FirstOrDefaultAsync();
            return _convertToBlogPostDTO(blogPost);
        }

        /// <inheritdoc />
        public async Task<BlogPostDTO> Create(BlogPostDTO blogPostDTO, int userId)
        {
            BlogPost blogPost = _convertToBlogPost(blogPostDTO);

            User user = await _context.User.FindAsync(userId);

            if (user.BlogPosts == null)
            {
                user.BlogPosts = new List<BlogPost>();
            }

            user.BlogPosts.Add(blogPost);
            blogPost.User = user;

            List<Tag> newTags = blogPostDTO.Tags.Select(t =>
            {
                Tag tag;
                if (t.Id != null)
                {
                    tag = _context.Tag.Include(tg => tg.Users).Where(tag => tag.Id == t.Id).FirstOrDefault();
                    return tag;
                }
                else
                {
                    Tag existingTag = _context.Tag.Include(tg => tg.Users).Where(x => x.Name == t.Name).FirstOrDefault();

                    if (existingTag == null)
                    {
                        tag = _convertToTag(t);
                    }
                    else
                    {
                        tag = existingTag;
                    }

                    if (tag.Users == null)
                    {
                        tag.Users = new List<User>();
                    }

                    if (!tag.Users.Contains(user))
                    {
                        tag.Users.Add(user);
                    }

                    return tag;
                }
            }).ToList();

            blogPost.Tags = newTags;

            var blog = await _context.BlogPost.AddAsync(blogPost);

            await _context.SaveChangesAsync();
            return _convertToBlogPostDTO(blog.Entity);
        }

        /// <inheritdoc />
        public async Task<BlogPostDTO> Update(BlogPostDTO blogPostDto, int userId)
        {
            BlogPost blogPost = await _context.BlogPost.Where(bp => bp.Id == blogPostDto.Id).Include(b => b.Tags).FirstOrDefaultAsync();
            User user = await _context.User.FindAsync(userId);

            if (blogPost == null || user == null)
            {
                return null;
            }

            List<Tag> newTags = blogPostDto.Tags.Select(t =>
            {
                Tag tag;

                if (t.Id != null)
                {
                    tag = _context.Tag.Include(t => t.Users).Where(x => x.Id == t.Id).FirstOrDefault();
                    return tag;
                }
                else
                {
                    Tag existingTag = _context.Tag.Include(t => t.Users).Where(x => x.Name == t.Name).FirstOrDefault();

                    if (existingTag == null)
                    {
                        tag = _convertToTag(t);
                    }
                    else
                    {
                        tag = existingTag;
                    }

                    if (tag.Users == null)
                    {
                        tag.Users = new List<User>();
                    }

                    if (!tag.Users.Contains(user))
                    {
                        tag.Users.Add(user);
                    }

                    return tag;
                }
            }).ToList();

            BlogPost updatedBlogPost = _convertToBlogPost(blogPostDto);
            PropertyEntry createdProperty = _context.Entry(blogPost).Property("Created");
            updatedBlogPost.Id = blogPost.Id;
            _context.Entry(blogPost).CurrentValues.SetValues(updatedBlogPost);

            if (createdProperty != null)
            {
                _context.Entry(blogPost).Property("Created").IsModified = false;
            }

            blogPost.Tags = newTags;
            user.Tags = user.Tags ?? new List<Tag>();

            await _context.SaveChangesAsync();
            return _convertToBlogPostDTO(blogPost);
        }

        /// <inheritdoc />
        public async Task<bool> Delete(int id)
        {
            BlogPost blogPost = await _context.BlogPost.FindAsync(id);
            if (blogPost != null)
            {
                blogPost.Deleted = true;
                await _context.SaveChangesAsync();
                return true;
            }

            return false;
        }

        /// <inheritdoc />
        public async Task<int> GetCount()
        {
            return await _context.BlogPost.Where(b => b.Deleted == false && b.Published == true).CountAsync();
        }

        /// <inheritdoc />
        public async Task<int> GetCount(int id)
        {
            return await _context.BlogPost.Where(b => b.Deleted == false && b.User.Id == id).CountAsync();
        }

        /// <inheritdoc />
        public async Task<int> GetPublishedCount(int userId)
        {
            return await _context.BlogPost.Where(b => !b.Deleted && b.Published && b.User.Id == userId).CountAsync();
        }

        private static BlogPostDTO _convertToBlogPostDTO(BlogPost blogPost)
        {
            if (blogPost == null)
            {
                return null;
            }

            BlogPostDTO blogPostDTO = _mapper.Map<BlogPost, BlogPostDTO>(blogPost);
            blogPostDTO.Author = string.Concat(blogPost.User.Name, " ", blogPost.User.Surname);

            return blogPostDTO;
        }

        private static Tag _convertToTag(TagDTO tagDTO)
        {
            if (tagDTO == null)
            {
                return null;
            }

            return _tagMapper.Map<Tag>(tagDTO);
        }

        private static TagDTO _convertToTagDTO(Tag tag)
        {
            if (tag == null)
            {
                return null;
            }

            return _tagMapper.Map<TagDTO>(tag);
        }

        private BlogPost _convertToBlogPost(BlogPostDTO blogPostDTO)
        {
            BlogPost blogPost = _mapper.Map<BlogPostDTO, BlogPost>(blogPostDTO);
            return blogPost;
        }
    }
}
