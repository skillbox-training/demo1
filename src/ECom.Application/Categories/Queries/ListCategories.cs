using System.Collections.Generic;
using MediatR;
using ECom.Application.Categories.DTOs;

namespace ECom.Application.Categories.Queries;

public record ListCategories : IRequest<List<CategoryDto>>;
