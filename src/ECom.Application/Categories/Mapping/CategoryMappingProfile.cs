using AutoMapper;
using E = ECom.Domain.Entities;
using ECom.Application.Categories.DTOs;

namespace ECom.Application.Categories.Mapping;

public class CategoryMappingProfile : Profile
{
    public CategoryMappingProfile()
    {
        CreateMap<E.Category, CategoryDto>()
            .ForMember(d => d.Children, opt => opt.MapFrom(s => s.Children));
    }
}
