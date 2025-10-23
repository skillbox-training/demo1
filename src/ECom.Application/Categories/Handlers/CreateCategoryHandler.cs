using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using MediatR;
using ECom.Application.Categories.Commands;
using ECom.Application.Categories.DTOs;
using ECom.Application.Abstractions;
using ECom.Domain.Entities;

namespace ECom.Application.Categories.Handlers;

public class CreateCategoryHandler : IRequestHandler<CreateCategory, CategoryDto>
{
    private readonly ICategoryRepository _repository;
    private readonly ICategoryEventPublisher _eventPublisher;
    private readonly IMapper _mapper;

    public CreateCategoryHandler(ICategoryRepository repository, ICategoryEventPublisher eventPublisher, IMapper mapper)
    {
        _repository = repository;
        _eventPublisher = eventPublisher;
        _mapper = mapper;
    }

    public async Task<CategoryDto> Handle(CreateCategory request, CancellationToken cancellationToken)
    {
        var category = new Category(request.Name, request.Description, request.ParentId);
        await _repository.AddAsync(category, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);
        await _eventPublisher.PublishCreatedAsync(category, cancellationToken);
        return _mapper.Map<CategoryDto>(category);
    }
}
