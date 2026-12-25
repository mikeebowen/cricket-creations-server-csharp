using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace CricketCreations.Interfaces
{
    /// <summary>
    /// Represent the IImageService interface.
    /// </summary>
    public interface IImageService
    {
        /// <summary>
        /// Saves an uploaded image and returns its stored details.
        /// </summary>
        /// <param name="formFile">The uploaded image file.</param>
        /// <param name="host">The host used to create the image URL.</param>
        /// <returns>The stored image details.</returns>
        public abstract Task<Dictionary<string, string>> Save(IFormFile formFile, string host);
    }
}
