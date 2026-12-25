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
    /// Represent the PageController class.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class PageController : ControllerBase
    {
        private readonly IPageService _pageService;
        private readonly IUserService _userService;
        private readonly ILoggerService _loggerService;

        /// <summary>
        /// Initialize a new instance of the PageController class.
        /// </summary>
        public PageController(IPageService pageService, IUserService userService, ILoggerService loggerService)
        {
            _pageService = pageService;
            _userService = userService;
            _loggerService = loggerService;
        }

        /// <summary>
        /// Retrieves all published pages.
        /// </summary>
        /// <returns>An HTTP response containing the published pages.</returns>
        [HttpGet]
        public async Task<IActionResult> Get()
        {
            try
            {
                List<Page> pages = await _pageService.Read();
                return new OkObjectResult(new ResponseBody<List<Page>>(pages, typeof(Page).Name.ToString(), pages.Count()));
            }
            catch (Exception ex)
            {
                return _loggerService.Error(ex);
            }
        }

        /// <summary>
        /// Retrieves a page by identifier.
        /// </summary>
        /// <param name="id">The identifier of the page.</param>
        /// <returns>An HTTP response containing the page.</returns>
        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            try
            {
                Page page = await _pageService.Read(id);
                return new OkObjectResult(new ResponseBody<Page>(page, typeof(Page).Name.ToString(), await _pageService.GetCount()));
            }
            catch (Exception ex)
            {
                return _loggerService.Error(ex);
            }
        }

        /// <summary>
        /// Retrieves pages, including unpublished pages, for the authenticated user.
        /// </summary>
        /// <returns>An HTTP response containing the user's pages.</returns>
        [Authorize]
        [HttpGet("include-unpublished")]
        public async Task<IActionResult> AdminGet()
        {
            try
            {
                (bool isInt, int id) = _userService.GetId(User);

                if (!isInt)
                {
                    return new BadRequestResult();
                }

                List<Page> pages = await _pageService.AdminRead(id);
                return new OkObjectResult(new ResponseBody<List<Page>>(pages, typeof(Page).Name.ToString(), pages.Count()));
            }
            catch (Exception ex)
            {
                return _loggerService.Error(ex);
            }
        }

        /// <summary>
        /// Creates a page for the authenticated user.
        /// </summary>
        /// <param name="page">The page data to create.</param>
        /// <returns>An HTTP response containing the created page.</returns>
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Post([FromBody] Page page)
        {
            try
            {
                (bool isInt, int id) = _userService.GetId(User);

                if (!isInt)
                {
                    return new BadRequestResult();
                }

                Page createdPage = await _pageService.Create(page, id);
                return new CreatedResult($"api/page/{createdPage.Id}", createdPage);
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
        /// Updates a page owned by the authenticated user.
        /// </summary>
        /// <param name="page">The page data to update.</param>
        /// <returns>An HTTP response containing the updated page.</returns>
        [Authorize]
        [HttpPatch]
        public async Task<IActionResult> Patch([FromBody] Page page)
        {
            try
            {
                (bool isInt, int id) = _userService.GetId(User);

                if (!isInt)
                {
                    return new BadRequestResult();
                }

                Page updatedPage = await _pageService.Update(page, id);

                if (updatedPage == null)
                {
                    return new BadRequestResult();
                }

                return new OkObjectResult(new ResponseBody<Page>(updatedPage, typeof(Page).Name.ToString(), null));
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
        /// Deletes a page by identifier.
        /// </summary>
        /// <param name="id">The identifier of the page.</param>
        /// <returns>An HTTP response indicating whether the page was deleted.</returns>
        [Authorize]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (await _pageService.Delete(id))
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
