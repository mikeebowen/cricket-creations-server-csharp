using System;
using System.Collections.Generic;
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
    /// Represent the BlogPostController class.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class BlogPostController : ControllerBase
    {
        private readonly IBlogPostService _blogPostService;
        private readonly IUserService _userService;
        private readonly ILoggerService _loggerService;

        /// <summary>
        /// Initialize a new instance of the BlogPostController class.
        /// </summary>
        public BlogPostController(IBlogPostService blogPostService, IUserService userService, ILoggerService loggerService)
        {
            _blogPostService = blogPostService;
            _userService = userService;
            _loggerService = loggerService;
        }

        /// <summary>
        /// Retrieves a page of published blog posts, optionally filtered by author.
        /// </summary>
        /// <param name="page">The one-based page number.</param>
        /// <param name="count">The maximum number of blog posts to return.</param>
        /// <param name="userId">An optional user identifier to filter by.</param>
        /// <returns>An HTTP response containing the requested blog posts and total count.</returns>
        [HttpGet]
        public async Task<IActionResult> Get([FromQuery(Name = "page")] string page, [FromQuery(Name = "count")] string count, [FromQuery(Name = "userId")] string userId)
        {
            try
            {
                bool validPage = int.TryParse(page, out int pg);
                bool validCount = int.TryParse(count, out int cnt);
                if (!validPage || pg < 1 || !validCount || cnt < 1)
                {
                    return new StatusCodeResult(StatusCodes.Status406NotAcceptable);
                }

                long offset = ((long)pg - 1) * cnt;
                if (offset > int.MaxValue)
                {
                    return new StatusCodeResult(StatusCodes.Status406NotAcceptable);
                }

                bool validIdInt = int.TryParse(userId, out int id);
                (bool isIntAdminId, int adminUserId) = _userService.GetId(User);
                if (userId != null && (!validIdInt || !await _userService.IsValidId(id)))
                {
                    return new StatusCodeResult(StatusCodes.Status406NotAcceptable);
                }

                int blogPostCount = isIntAdminId
                    ? await _blogPostService.GetCount(adminUserId)
                    : validIdInt ? await _blogPostService.GetPublishedCount(id) : await _blogPostService.GetCount();
                if (offset > 0 && offset >= blogPostCount)
                {
                    return new StatusCodeResult(StatusCodes.Status406NotAcceptable);
                }

                List<BlogPost> blogPosts;
                if (validIdInt && !isIntAdminId)
                {
                    blogPosts = await _blogPostService.Read(pg, cnt, id);
                }
                else if (isIntAdminId)
                {
                    blogPosts = await _blogPostService.AdminRead(pg, cnt, adminUserId);
                }
                else
                {
                    blogPosts = await _blogPostService.Read(pg, cnt);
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
        /// Retrieves a published blog post by identifier.
        /// </summary>
        /// <param name="id">The identifier of the blog post.</param>
        /// <returns>An HTTP response containing the blog post or a not-found result.</returns>
        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            try
            {
                BlogPost blogPost = await _blogPostService.Read(id);
                if (blogPost != null)
                {
                    return new OkObjectResult(new ResponseBody<BlogPost>(blogPost, typeof(BlogPost).Name.ToString(), null));
                }
                else
                {
                    return new NotFoundResult();
                }
            }
            catch (Exception ex)
            {
                return _loggerService.Error(ex);
            }
        }

        /// <summary>
        /// Creates a blog post for the authenticated user.
        /// </summary>
        /// <param name="blogPost">The blog post data to create.</param>
        /// <returns>An HTTP response containing the created blog post.</returns>
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Post([FromBody] BlogPost blogPost)
        {
            try
            {
                (bool idInfo, int id) = _userService.GetId(User);

                if (!idInfo)
                {
                    return new BadRequestResult();
                }

                BlogPost createdBlogPost = await _blogPostService.Create(blogPost, id);
                return new CreatedResult($"api/blogpost/{createdBlogPost.Id}", new ResponseBody<BlogPost>(createdBlogPost, typeof(BlogPost).Name.ToString(), null));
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
        /// Updates a blog post owned by the authenticated user.
        /// </summary>
        /// <param name="blogPost">The blog post data to update.</param>
        /// <returns>An HTTP response containing the updated blog post.</returns>
        [Authorize]
        [HttpPatch]
        public async Task<IActionResult> Patch([FromBody] BlogPost blogPost)
        {
            try
            {
                (bool isInt, int id) = _userService.GetId(User);

                if (!isInt)
                {
                    return new BadRequestResult();
                }

                BlogPost updatedBlogPost = await _blogPostService.Update(blogPost, id);

                if (updatedBlogPost == null)
                {
                    return new BadRequestResult();
                }

                return new OkObjectResult(new ResponseBody<BlogPost>(updatedBlogPost, typeof(BlogPost).Name.ToString(), null));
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
        /// Deletes a blog post by identifier.
        /// </summary>
        /// <param name="id">The identifier of the blog post.</param>
        /// <returns>An HTTP response indicating whether the blog post was deleted.</returns>
        [Authorize]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (await _blogPostService.Delete(id))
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
    }
}
