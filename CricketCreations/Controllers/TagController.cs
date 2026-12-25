using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using CricketCreations.Interfaces;
using CricketCreations.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace CricketCreations.Controllers
{
    /// <summary>
    /// Represent the TagController class.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class TagController : ControllerBase
    {
        private readonly ITagService _tagService;
        private readonly IUserService _userService;
        private readonly ILoggerService _loggerService;
        private readonly IBlogPostService _blogPostService;

        /// <summary>
        /// Initialize a new instance of the TagController class.
        /// </summary>
        public TagController(ITagService tagService, IUserService userService, ILoggerService loggerService, IBlogPostService blogPostService)
        {
            _tagService = tagService;
            _userService = userService;
            _loggerService = loggerService;
            _blogPostService = blogPostService;
        }

        /// <summary>
        /// Retrieves a page of tags, optionally filtered by user.
        /// </summary>
        /// <param name="page">The one-based page number.</param>
        /// <param name="count">The maximum number of tags to return.</param>
        /// <param name="userId">An optional user identifier to filter by.</param>
        /// <returns>An HTTP response containing the requested tags and total count.</returns>
        [HttpGet]
        public async Task<IActionResult> Get([FromQuery(Name = "page")] string page, [FromQuery(Name = "count")] string count, [FromQuery(Name = "userId")] string userId)
        {
            try
            {
                bool validPage = int.TryParse(page, out int pg);
                bool validCount = int.TryParse(count, out int cnt);
                bool validIdInt = int.TryParse(userId, out int id);
                int blogPostCount = userId != null && validIdInt ? await _tagService.GetCount(id) : await _tagService.GetCount();
                bool inRange = blogPostCount - (pg * cnt) >= ((cnt * -1) + 1);

                if ((page == null || !validPage) || (count == null || !validCount) || (blogPostCount > 0 && !inRange) || (userId != null && (!validIdInt || !(await _userService.IsValidId(id)))))
                {
                    return new StatusCodeResult(StatusCodes.Status406NotAcceptable);
                }

                List<Tag> tags;
                if (userId != null && page != null && count != null)
                {
                    tags = await _tagService.Read(pg, cnt, id);
                }
                else
                {
                    tags = await _tagService.Read(pg, cnt);
                }

                if (tags.Count == 0)
                {
                    return new OkObjectResult(new ResponseBody<List<Tag>>(new List<Tag>(), typeof(Tag).Name.ToString(), blogPostCount));
                }

                return new OkObjectResult(new ResponseBody<List<Tag>>(tags, typeof(Tag).Name.ToString(), blogPostCount));
            }
            catch (Exception ex)
            {
                return _loggerService.Error(ex);
            }
        }

        /// <summary>
        /// Retrieves a page of blog posts associated with a tag.
        /// </summary>
        /// <param name="page">The one-based page number.</param>
        /// <param name="count">The maximum number of blog posts to return.</param>
        /// <param name="tagName">The tag name to filter by.</param>
        /// <returns>An HTTP response containing the matching blog posts and total count.</returns>
        [HttpGet("blogposts")]
        public async Task<IActionResult> GetBlogPosts([FromQuery(Name = "page")] string page, [FromQuery(Name = "count")] string count, [FromQuery(Name = "tagName")] string tagName)
        {
            try
            {
                bool validPage = int.TryParse(page, out int pg);
                bool validCount = int.TryParse(count, out int cnt);
                int blogPostCount = tagName != null ? await _tagService.GetCountOfBlogPosts(tagName) : await _tagService.GetCount();
                bool inRange = blogPostCount - (pg * cnt) >= ((cnt * -1) + 1);

                if ((page == null || !validPage) || (count == null || !validCount) || (blogPostCount > 0 && !inRange))
                {
                    return new StatusCodeResult(StatusCodes.Status406NotAcceptable);
                }

                List<BlogPost> blogPosts;

                if (tagName != null && page != null && count != null)
                {
                    blogPosts = await _blogPostService.ReadByTagName(pg, cnt, tagName);
                }
                else
                {
                    return new StatusCodeResult(StatusCodes.Status406NotAcceptable);
                }

                if (blogPosts.Count == 0)
                {
                    return new OkObjectResult(new ResponseBody<List<BlogPost>>(new List<BlogPost>(), typeof(BlogPost).Name.ToString(), blogPostCount));
                }

                return new OkObjectResult(new ResponseBody<List<BlogPost>>(blogPosts, typeof(BlogPost).Name.ToString(), blogPostCount));
            }
            catch (Exception ex)
            {
                return _loggerService.Error(ex);
            }
        }

        /// <summary>
        /// Retrieves a tag by identifier.
        /// </summary>
        /// <param name="id">The identifier of the tag.</param>
        /// <returns>An HTTP response containing the tag.</returns>
        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            try
            {
                Tag tag = await _tagService.Read(id);
                return new OkObjectResult(new ResponseBody<Tag>(tag, typeof(Tag).Name.ToString(), null));
            }
            catch (Exception ex)
            {
                return _loggerService.Error(ex);
            }
        }

        /// <summary>
        /// Creates a tag and associates it with a blog post for the authenticated user.
        /// </summary>
        /// <param name="data">The tag and blog post details.</param>
        /// <returns>An HTTP response containing the created tag.</returns>
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Post([FromBody] TagData data)
        {
            try
            {
                (bool isInt, int id) = _userService.GetId(User);

                if (!isInt)
                {
                    return new BadRequestResult();
                }

                Tag newTag = await _tagService.Create(new Tag() { Name = data.Name }, data.BlogPostId, id);
                return new CreatedResult($"api/tag/{newTag.Id}", newTag);
            }
            catch (DbUpdateException ex)
            {
                return _loggerService.Info(ex);
            }
            catch (Exception ex)
            {
                return _loggerService.Error(ex);
            }
        }

        /// <summary>
        /// Updates a tag for the authenticated user.
        /// </summary>
        /// <param name="tag">The tag data to update.</param>
        /// <returns>An HTTP response containing the updated tag.</returns>
        [Authorize]
        [HttpPatch]
        public async Task<IActionResult> Patch([FromBody] Tag tag)
        {
            try
            {
                (bool isInt, int id) = _userService.GetId(User);

                if (!isInt)
                {
                    return new BadRequestResult();
                }

                Tag updatedTag = await _tagService.Update(tag, id);

                if (updatedTag == null)
                {
                    return new BadRequestResult();
                }

                return new OkObjectResult(new ResponseBody<Tag>(updatedTag, typeof(Tag).Name.ToString(), null));
            }
            catch (DbUpdateException ex)
            {
                return _loggerService.Info(ex);
            }
            catch (Exception ex)
            {
                return _loggerService.Error(ex);
            }
        }

        /// <summary>
        /// Deletes a tag by identifier.
        /// </summary>
        /// <param name="id">The identifier of the tag.</param>
        /// <returns>An HTTP response indicating whether the tag was deleted.</returns>
        [Authorize]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (await _tagService.Delete(id))
                {
                    return new StatusCodeResult(StatusCodes.Status204NoContent);
                }
                else
                {
                    return new NotFoundResult();
                }
            }
            catch (DbUpdateException ex)
            {
                return _loggerService.Info(ex);
            }
            catch (Exception ex)
            {
                return _loggerService.Error(ex);
            }
        }

        /// <summary>
        /// Represent the TagData class.
        /// </summary>
        public class TagData : IValidatableObject
        {
            /// <summary>
            /// Gets or sets Name.
            /// </summary>
            [Required]
            public string Name { get; set; }

            /// <summary>
            /// Gets or sets UserId.
            /// </summary>
            [Required]
            public int UserId { get; set; }

            /// <summary>
            /// Gets or sets BlogPostId.
            /// </summary>
            [Required]
            public int BlogPostId { get; set; }

            /// <summary>
            /// Validates the tag data before it is accepted.
            /// </summary>
            /// <param name="validationContext">The validation context.</param>
            /// <returns>The validation errors, if any.</returns>
            public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
            {
                List<ValidationResult> validationResults = new List<ValidationResult>();
                if (UserId == 0)
                {
                    validationResults.Add(new ValidationResult("The UserId field is required"));
                }

                if (BlogPostId == 0)
                {
                    validationResults.Add(new ValidationResult("The BlogPostId field is required"));
                }

                return validationResults;
            }
        }
    }
}
