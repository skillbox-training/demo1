using System;
using MediatR;
using ECom.Application.Categories.DTOs;

namespace ECom.Application.Categories.Queries;

public record GetCategoryById(Guid Id) : IRequest<CategoryDto?>;
