using System;
using MediatR;

namespace ECom.Application.Categories.Commands;

public record DeleteCategory(Guid Id) : IRequest;
