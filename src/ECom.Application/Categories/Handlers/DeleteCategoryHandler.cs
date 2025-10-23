using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using ECom.Application.Categories.Commands;
using ECom.Application.Abstractions;

namespace ECom.Application.Categories.Handlers;

public class DeleteCategoryHandler : IRequestHandler<DeleteCategory>
{
    private readonly ICategoryRepository _repository;
    private readonly ICategoryEventPublisher _eventPublisher;

    public DeleteCategoryHandler(ICategoryRepository repository, ICategoryEventPublisher eventPublisher)
    {
        _repository = repository;
        _eventPublisher = eventPublisher;
    }

    public async Task Handle(DeleteCategory request, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetByIdAsync(request.Id, includeChildren: false, cancellationToken);
        if (existing is null)
        {
            return; // idempotent delete
        }

        await _repository.DeleteAsync(existing, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);
        await _eventPublisher.PublishDeletedAsync(request.Id, cancellationToken);
    }
}
