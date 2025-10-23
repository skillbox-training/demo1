using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using MediatR;
using ECom.Application.Categories.Queries;
using ECom.Application.Categories.DTOs;
using ECom.Application.Abstractions;

namespace ECom.Application.Categories.Handlers;

public class ListCategoriesHandler : IRequestHandler<ListCategories, List<CategoryDto>>
{
    private readonly ICategoryRepository _repository;
    private readonly IMapper _mapper;

    public ListCategoriesHandler(ICategoryRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<List<CategoryDto>> Handle(ListCategories request, CancellationToken cancellationToken)
    {
        var entities = await _repository.ListAsync(cancellationToken);
        return _mapper.Map<List<CategoryDto>>(entities);
    }
}
