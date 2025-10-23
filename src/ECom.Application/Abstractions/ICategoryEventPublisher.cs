using System;
using System.Threading;
using System.Threading.Tasks;
using ECom.Domain.Entities;

namespace ECom.Application.Abstractions;

public interface ICategoryEventPublisher
{
    Task PublishCreatedAsync(Category category, CancellationToken cancellationToken);
    Task PublishUpdatedAsync(Category category, CancellationToken cancellationToken);
    Task PublishDeletedAsync(Guid categoryId, CancellationToken cancellationToken);
}
