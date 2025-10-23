using System;
using MediatR;
using ECom.Application.Categories.DTOs;

namespace ECom.Application.Categories.Commands;

public record CreateCategory(string Name, string? Description, Guid? ParentId) : IRequest<CategoryDto>;
