using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using CricketCreations.Interfaces;
using CricketCreations.Models;
using CricketCreationsRepository.Interfaces;
using CricketCreationsRepository.Models;

namespace CricketCreations.Services
{
    /// <summary>
    /// Represent the TagService class.
    /// </summary>
    public class TagService : ITagService
    {
        private readonly ITagRepository _tagRepository;
        private readonly IMapper _mapper;

        /// <summary>
        /// Initialize a new instance of the TagService class.
        /// </summary>
        public TagService(ITagRepository tagRepository, IMapper mapper)
        {
            _tagRepository = tagRepository;
            _mapper = mapper;
        }

        /// <inheritdoc />
        public async Task<Tag> Create(Tag tag, int blogPostId, int userId)
        {
            TagDTO tagDTO = _convertToTagDTO(tag);
            TagDTO updatedTagDTO = await _tagRepository.Create(tagDTO, blogPostId, userId);
            return _convertToTag(updatedTagDTO);
        }

        /// <inheritdoc />
        public async Task<bool> Delete(int id)
        {
            return await _tagRepository.Delete(id);
        }

        /// <inheritdoc />
        public async Task<Tag> Read(int id)
        {
            TagDTO tagDTO = await _tagRepository.Read(id);
            return _convertToTag(tagDTO);
        }

        /// <inheritdoc />
        public async Task<List<Tag>> Read(int page, int count)
        {
            List<TagDTO> tagDTOs = await _tagRepository.Read(page, count);
            return tagDTOs.Select(t => _convertToTag(t)).ToList();
        }

        /// <inheritdoc />
        public async Task<List<Tag>> Read(int page, int count, int userId)
        {
            List<TagDTO> tagDTOs = await _tagRepository.Read(page, count, userId);
            return tagDTOs.Select(t => _convertToTag(t)).ToList();
        }

        /// <inheritdoc />
        public async Task<Tag> Update(Tag tag, int userId)
        {
            TagDTO tagDTO = _convertToTagDTO(tag);
            TagDTO updatedTagDTO = await _tagRepository.Update(tagDTO, userId);
            return _convertToTag(updatedTagDTO);
        }

        /// <inheritdoc />
        public Task<Tag> Create(Tag t, int userId)
        {
            throw new NotImplementedException();
        }

        /// <inheritdoc />
        public async Task<int> GetCount()
        {
            return await _tagRepository.GetCount();
        }

        /// <inheritdoc />
        public async Task<int> GetCount(int id)
        {
            return await _tagRepository.GetCount(id);
        }

        /// <inheritdoc />
        public async Task<int> GetCountOfBlogPosts(string tagName)
        {
            return await _tagRepository.GetCountOfBlogPosts(tagName);
        }

        private TagDTO _convertToTagDTO(Tag tag)
        {
            if (tag == null)
            {
                return null;
            }

            return _mapper.Map<Tag, TagDTO>(tag);
        }

        private Tag _convertToTag(TagDTO tagDTO)
        {
            if (tagDTO == null)
            {
                return null;
            }

            return _mapper.Map<TagDTO, Tag>(tagDTO);
        }
    }
}
