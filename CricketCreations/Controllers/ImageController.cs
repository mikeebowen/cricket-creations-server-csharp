using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using CricketCreations.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace CricketCreations.Controllers
{
    /// <summary>
    /// Represent the ImageController class.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class ImageController : ControllerBase
    {
        private readonly IImageService _imageService;

        /// <summary>
        /// Initialize a new instance of the ImageController class.
        /// </summary>
        public ImageController(IImageService imageService)
        {
            _imageService = imageService;
        }

        /// <summary>
        /// Uploads an image and returns its stored details.
        /// </summary>
        /// <param name="file">The image file to upload.</param>
        /// <param name="host">The host used to create the image URL.</param>
        /// <returns>The stored image details.</returns>
        [Authorize]
        [HttpPost]
        public async Task<Dictionary<string, string>> UploadFile([FromForm] IFormFile file, [FromHeader] string host)
        {
            Dictionary<string, string> dict = await _imageService.Save(file, host);
            return dict;
        }
    }
}
