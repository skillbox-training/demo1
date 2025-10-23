using System;
using MediatR;
using ECom.Application.Categories.DTOs;

namespace ECom.Application.Categories.Commands;

public record UpdateCategory(Guid Id, string Name, string? Description, Guid? ParentId, bool? IsActive) : IRequest<CategoryDto>;
