using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using MediatR;
using ECom.Application.Categories.Queries;
using ECom.Application.Categories.DTOs;
using ECom.Application.Abstractions;

namespace ECom.Application.Categories.Handlers;

public class GetCategoryByIdHandler : IRequestHandler<GetCategoryById, CategoryDto?>
{
    private readonly ICategoryRepository _repository;
    private readonly IMapper _mapper;

    public GetCategoryByIdHandler(ICategoryRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<CategoryDto?> Handle(GetCategoryById request, CancellationToken cancellationToken)
    {
        var entity = await _repository.GetByIdAsync(request.Id, includeChildren: true, cancellationToken);
        return entity is null ? null : _mapper.Map<CategoryDto>(entity);
    }
}
