using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using CricketCreations.Interfaces;
using CricketCreations.Models;
using CricketCreationsRepository.Interfaces;
using CricketCreationsRepository.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace CricketCreations.Services
{
    /// <summary>
    /// Represent the PageService class.
    /// </summary>
    public class PageService : IPageService
    {
        private static readonly MapperConfiguration _config = new MapperConfiguration(c => c.CreateMap<Page, PageDTO>().ReverseMap(), NullLoggerFactory.Instance);
        private static readonly IMapper _mapper = _config.CreateMapper();

        private readonly IPageRepository _pageRepository;

        /// <summary>
        /// Initialize a new instance of the PageService class.
        /// </summary>
        public PageService(IPageRepository pageRepository)
        {
            _pageRepository = pageRepository;
        }

        /// <inheritdoc />
        public async Task<List<Page>> Read()
        {
            List<PageDTO> pageDTOs = await _pageRepository.Read();
            return pageDTOs.Select(p => _convertToPage(p)).ToList();
        }

        /// <inheritdoc />
        public async Task<Page> Read(int id)
        {
            PageDTO pageDTO = await _pageRepository.Read(id);
            return _convertToPage(pageDTO);
        }

        /// <inheritdoc />
        public Task<List<Page>> Read(int page, int count)
        {
            throw new NotImplementedException();
        }

        /// <inheritdoc />
        public Task<List<Page>> Read(int page, int count, int userId)
        {
            throw new NotImplementedException();
        }

        /// <inheritdoc />
        public async Task<List<Page>> AdminRead(int userId)
        {
            List<PageDTO> pageDTOs = await _pageRepository.AdminRead(userId);
            return pageDTOs.Select(p => _convertToPage(p)).ToList();
        }

        /// <inheritdoc />
        public async Task<Page> Update(Page page, int userId)
        {
            PageDTO pageDTO = _convertToPageDTO(page);
            PageDTO updatedPageDTO = await _pageRepository.Update(pageDTO, userId);
            return _convertToPage(updatedPageDTO);
        }

        /// <inheritdoc />
        public async Task<Page> Create(Page page, int userId)
        {
            PageDTO pageDTO = _convertToPageDTO(page);
            PageDTO updatedPageDTO = await _pageRepository.Create(pageDTO, userId);
            return _convertToPage(updatedPageDTO);
        }

        /// <inheritdoc />
        public async Task<bool> Delete(int id)
        {
            return await _pageRepository.Delete(id);
        }

        /// <inheritdoc />
        public async Task<int> GetCount()
        {
            return await _pageRepository.GetCount();
        }

        /// <inheritdoc />
        public Task<int> GetCount(int id)
        {
            throw new NotImplementedException();
        }

        private PageDTO _convertToPageDTO(Page page)
        {
            if (page == null)
            {
                return null;
            }

            return _mapper.Map<PageDTO>(page);
        }

        private Page _convertToPage(PageDTO pageDTO)
        {
            if (pageDTO == null)
            {
                return null;
            }

            return _mapper.Map<Page>(pageDTO);
        }
    }
}
