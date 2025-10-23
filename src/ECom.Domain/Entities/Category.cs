using System;
using System.Collections.Generic;

namespace ECom.Domain.Entities;

public class Category
{
    public Guid Id { get; private set; }
    public string Name { get; private set; }
    public string? Description { get; private set; }

    public Guid? ParentId { get; private set; }
    public Category? Parent { get; private set; }
    public List<Category> Children { get; private set; } = new();

    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    protected Category() { }

    public Category(string name, string? description = null, Guid? parentId = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Name must be provided", nameof(name));
        }

        Id = Guid.NewGuid();
        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description!.Trim();
        ParentId = parentId;
        var now = DateTime.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public void Rename(string newName)
    {
        if (string.IsNullOrWhiteSpace(newName))
        {
            throw new ArgumentException("Name must be provided", nameof(newName));
        }
        Name = newName.Trim();
        Touch();
    }

    public void ChangeDescription(string? description)
    {
        Description = string.IsNullOrWhiteSpace(description) ? null : description!.Trim();
        Touch();
    }

    public void SetParent(Guid? parentId)
    {
        if (parentId == Id)
        {
            throw new InvalidOperationException("Category cannot be its own parent");
        }
        ParentId = parentId;
        Touch();
    }

    public void Deactivate()
    {
        IsActive = false;
        Touch();
    }

    public void Activate()
    {
        IsActive = true;
        Touch();
    }

    public void AddChild(Category child)
    {
        if (child is null) throw new ArgumentNullException(nameof(child));
        if (child.Id == Id) throw new InvalidOperationException("Category cannot be its own child");
        child.SetParent(Id);
        Children.Add(child);
        Touch();
    }

    private void Touch()
    {
        UpdatedAt = DateTime.UtcNow;
    }
}
