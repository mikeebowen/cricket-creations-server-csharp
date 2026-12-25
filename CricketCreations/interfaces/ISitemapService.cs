using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CricketCreations.Models;

namespace CricketCreations.interfaces
{
    /// <summary>
    /// Represent the ISitemapService interface.
    /// </summary>
    public interface ISitemapService
    {
        /// <summary>
        /// Gets the URLs used to build the sitemap.
        /// </summary>
        /// <returns>The sitemap URLs.</returns>
        public abstract List<SitemapUrl> GetSiteMap();
    }
}
