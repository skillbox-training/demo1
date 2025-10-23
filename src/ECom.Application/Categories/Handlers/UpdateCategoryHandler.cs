using System;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using MediatR;
using ECom.Application.Categories.Commands;
using ECom.Application.Categories.DTOs;
using ECom.Application.Abstractions;

namespace ECom.Application.Categories.Handlers;

public class UpdateCategoryHandler : IRequestHandler<UpdateCategory, CategoryDto>
{
    private readonly ICategoryRepository _repository;
    private readonly ICategoryEventPublisher _eventPublisher;
    private readonly IMapper _mapper;

    public UpdateCategoryHandler(ICategoryRepository repository, ICategoryEventPublisher eventPublisher, IMapper mapper)
    {
        _repository = repository;
        _eventPublisher = eventPublisher;
        _mapper = mapper;
    }

    public async Task<CategoryDto> Handle(UpdateCategory request, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetByIdAsync(request.Id, includeChildren: true, cancellationToken);
        if (existing is null)
        {
            throw new KeyNotFoundException($"Category {request.Id} not found");
        }

        existing.Rename(request.Name);
        existing.ChangeDescription(request.Description);
        existing.SetParent(request.ParentId);
        if (request.IsActive.HasValue)
        {
            if (request.IsActive.Value) existing.Activate(); else existing.Deactivate();
        }

        await _repository.UpdateAsync(existing, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);
        await _eventPublisher.PublishUpdatedAsync(existing, cancellationToken);

        return _mapper.Map<CategoryDto>(existing);
    }
}
