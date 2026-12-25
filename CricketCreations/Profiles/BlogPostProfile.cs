using AutoMapper;
using CricketCreations.Interfaces;
using CricketCreations.Models;
using CricketCreationsRepository.Models;

namespace CricketCreations.Profiles
{
    /// <summary>
    /// Represent the BlogPostProfile class.
    /// </summary>
    public class BlogPostProfile : Profile
    {
        /// <summary>
        /// Initialize a new instance of the BlogPostProfile class.
        /// </summary>
        public BlogPostProfile(/*ITagService tagService*/)
        {
            // _tagService = tagService;

            CreateMap<BlogPost, BlogPostDTO>();

            // .ForMember(dest => dest.Tags, opt => opt.MapFrom(b => b.Tags.Select(t => _mapper.Map<Tag, TagDTO>(t))));

            CreateMap<BlogPostDTO, BlogPost>();

            // .ForMember(dest => dest.Tags, opt => opt.MapFrom(b => b.Tags.Select(t => _tagService.ConvertToTag(t))));
        }
    }
}
