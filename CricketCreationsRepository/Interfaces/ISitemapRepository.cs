using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CricketCreationsRepository.Models;

namespace CricketCreationsRepository.Interfaces
{
    public interface ISitemapRepository
    {
        /// <summary>
        /// Retrieves the URLs used to build the sitemap.
        /// </summary>
        /// <returns>The sitemap URLs.</returns>
        public abstract List<SitemapUrlDTO> GetSitemapUrls();
    }
}
