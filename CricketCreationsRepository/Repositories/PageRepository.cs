using System;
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
    public class PageRepository : IPageRepository
    {
        private static readonly MapperConfiguration _config = new MapperConfiguration(c => c.CreateMap<Page, PageDTO>().ReverseMap(), NullLoggerFactory.Instance);
        private static readonly IMapper _mapper = _config.CreateMapper();

        private readonly CricketCreationsContext _context;

        public PageRepository(CricketCreationsContext context)
        {
            _context = context;
        }

        /// <inheritdoc />
        public async Task<bool> Delete(int id)
        {
            Page page = await _context.Page.FindAsync(id);
            if (page != null)
            {
                page.Deleted = true;
                await _context.SaveChangesAsync();
                return true;
            }

            return false;
        }

        /// <inheritdoc />
        public async Task<int> GetCount()
        {
            return await _context.Page.Where(p => p.Deleted == false).CountAsync();
        }

        /// <inheritdoc />
        public Task<int> GetCount(int id)
        {
            throw new NotImplementedException();
        }

        /// <inheritdoc />
        public async Task<List<PageDTO>> Read()
        {
            List<Page> pages = await _context.Page.Where(p => p.Deleted == false && p.Published == true).ToListAsync();
            List<PageDTO> pageDTOs = pages.Select(p => _convertToPageDTO(p)).ToList();
            return pageDTOs;
        }

        /// <inheritdoc />
        public async Task<List<PageDTO>> Read(int page, int count)
        {
            List<Page> pages = await _context.Page.Where(p => p.Published == true && p.Deleted == false).Skip((page - 1) * count).Take(count).ToListAsync();
            return pages.Select(p => _convertToPageDTO(p)).ToList();
        }

        /// <inheritdoc />
        public async Task<List<PageDTO>> Read(int page, int count, int id)
        {
            List<Page> pages = await _context.Page.Where(p => p.User.Id == id && p.Published && p.Deleted == false).Skip((page - 1) * count).Take(count).ToListAsync();
            return pages.Select(p => _convertToPageDTO(p)).ToList();
        }

        /// <inheritdoc />
        public async Task<PageDTO> Read(int id)
        {
            Page page = await _context.Page.Where(p => p.Id == id && p.Published && p.Deleted == false).FirstOrDefaultAsync();
            return _convertToPageDTO(page);
        }

        /// <inheritdoc />
        public async Task<List<PageDTO>> AdminRead(int id)
        {
            List<Page> pages = await _context.Page.Where(p => p.User.Id == id && p.Deleted == false).ToListAsync();
            return pages.Select(p => _convertToPageDTO(p)).ToList();
        }

        /// <inheritdoc />
        public async Task<PageDTO> Update(PageDTO pageDTO, int userId)
        {
            User user = await _context.User.FindAsync(userId);
            if (user != null && user.Role == Role.Administrator)
            {
                Page page = await _context.Page.FindAsync(pageDTO.Id);

                if (page != null)
                {
                    Page updatedPage = _convertToPage(pageDTO);
                    _context.Entry(page).CurrentValues.SetValues(updatedPage);
                    PropertyEntry propertyEntry = _context.Entry(page).Property("Created");

                    if (propertyEntry != null)
                    {
                        _context.Entry(page).Property("Created").IsModified = false;
                    }

                    await _context.SaveChangesAsync();
                    return _convertToPageDTO(page);
                }
            }

            return null;
        }

        /// <inheritdoc />
        public async Task<PageDTO> Create(PageDTO pageDTO, int userId)
        {
            Page page = _convertToPage(pageDTO);
            User user = await _context.User.FindAsync(userId);
            user.Pages = user.Pages ?? new List<Page>();
            Page existingPage = await _context.Page.Where(p => p.Heading == page.Heading).FirstOrDefaultAsync();

            if (existingPage == null || existingPage.Deleted == false)
            {
                user.Pages.Add(page);
                page.User = user;

                _context.Page.Add(page);
                await _context.SaveChangesAsync();
                return _convertToPageDTO(page);
            }
            else
            {
                existingPage.Deleted = false;
                await _context.SaveChangesAsync();
                return _convertToPageDTO(existingPage);
            }
        }

        /// <inheritdoc />
        public bool IsUniquePageHeading(string pageHeading)
        {
            Page page = _context.Page.Where(p => p.Heading == pageHeading).FirstOrDefault();

            if (page == null || page.Deleted == true)
            {
                return true;
            }

            return false;
        }

        /// <inheritdoc />
        public bool IsUniquePageHeading(string pageHeading, int id)
        {
            Page page = _context.Page.Where(p => p.Heading == pageHeading).FirstOrDefault();

            if (page == null || page.Id == id || page.Deleted == true)
            {
                return true;
            }

            return false;
        }

        private static PageDTO _convertToPageDTO(Page page)
        {
            if (page == null)
            {
                return null;
            }

            return _mapper.Map<PageDTO>(page);
        }

        private static Page _convertToPage(PageDTO pageDTO)
        {
            if (pageDTO == null)
            {
                return null;
            }

            return _mapper.Map<Page>(pageDTO);
        }
    }
}
