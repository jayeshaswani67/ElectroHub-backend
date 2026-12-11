
using Marketplace.Api.Data;
using Marketplace.Api.DTOs.Categories;
using Marketplace.Api.Models;
using MongoDB.Driver;
using System.Text.RegularExpressions;

namespace Marketplace.Api.Services;

public class CategoryService
{
    private readonly MongoDbContext _context;

    public CategoryService(MongoDbContext context)
    {
        _context = context;
    }

    // Public: Get active categories
    public async Task<List<CategoryResponseDto>> GetPublicCategoriesAsync()
    {
        var categories = await _context.Categories
            .Find(x => x.Status == "Active")
            .SortBy(x => x.Name)
            .ToListAsync();

        return categories.Select(MapToDto).ToList();
    }

    // Admin: Get all categories
    public async Task<List<CategoryResponseDto>> GetAllCategoriesAsync()
    {
        var categories = await _context.Categories
            .Find(_ => true)
            .SortBy(x => x.Name)
            .ToListAsync();

        return categories.Select(MapToDto).ToList();
    }

    // Admin: Get category by ID
    public async Task<CategoryResponseDto?> GetCategoryByIdAsync(string id)
    {
        var category = await _context.Categories
            .Find(x => x.Id == id)
            .FirstOrDefaultAsync();

        return category == null ? null : MapToDto(category);
    }

    // Admin: Create category
    public async Task<CategoryResponseDto> CreateCategoryAsync(
        CategoryRequestDto request)
    {
        var name = request.Name.Trim();

        var existing = await _context.Categories
            .Find(x => x.Name.ToLower() == name.ToLower())
            .FirstOrDefaultAsync();

        if (existing != null)
            throw new InvalidOperationException(
                "A category with this name already exists.");

        await ValidateParentCategoryAsync(request.ParentCategoryId);

        var slug = await GenerateUniqueSlugAsync(name);

        var category = new Category
        {
            Name = name,
            Slug = slug,
            Description = request.Description?.Trim(),
            ParentCategoryId = request.ParentCategoryId,
            Status = "Active",
            CreatedAt = DateTime.UtcNow
        };

        await _context.Categories.InsertOneAsync(category);

        return MapToDto(category);
    }

    // Admin: Update category
    public async Task<CategoryResponseDto?> UpdateCategoryAsync(
        string id,
        CategoryRequestDto request)
    {
        var category = await _context.Categories
            .Find(x => x.Id == id)
            .FirstOrDefaultAsync();

        if (category == null)
            return null;

        var name = request.Name.Trim();

        var duplicate = await _context.Categories
            .Find(x => x.Id != id && x.Name.ToLower() == name.ToLower())
            .FirstOrDefaultAsync();

        if (duplicate != null)
            throw new InvalidOperationException(
                "Another category with this name already exists.");

        if (request.ParentCategoryId == id)
            throw new InvalidOperationException(
                "A category cannot be its own parent.");

        await ValidateParentCategoryAsync(request.ParentCategoryId);
        await ValidateNoCircularHierarchyAsync(id, request.ParentCategoryId);

        var slug = category.Name.Equals(name, StringComparison.OrdinalIgnoreCase)
            ? category.Slug
            : await GenerateUniqueSlugAsync(name, id);

        var update = Builders<Category>.Update
            .Set(x => x.Name, name)
            .Set(x => x.Slug, slug)
            .Set(x => x.Description, request.Description?.Trim())
            .Set(x => x.ParentCategoryId, request.ParentCategoryId);

        await _context.Categories.UpdateOneAsync(
            x => x.Id == id,
            update);

        category.Name = name;
        category.Slug = slug;
        category.Description = request.Description?.Trim();
        category.ParentCategoryId = request.ParentCategoryId;

        return MapToDto(category);
    }

    // Admin: Delete category
    public async Task<bool> DeleteCategoryAsync(string id)
    {
        var category = await _context.Categories
            .Find(x => x.Id == id)
            .FirstOrDefaultAsync();

        if (category == null)
            return false;

        var hasChildren = await _context.Categories
            .Find(x => x.ParentCategoryId == id)
            .AnyAsync();

        if (hasChildren)
            throw new InvalidOperationException(
                "Delete or move its subcategories before deleting this category.");

        var hasProducts = await _context.Products
            .Find(x => x.CategoryId == id)
            .AnyAsync();

        if (hasProducts)
            throw new InvalidOperationException(
                "This category contains products and cannot be deleted.");

        var result = await _context.Categories.DeleteOneAsync(
            x => x.Id == id);

        return result.DeletedCount > 0;
    }

    // Validate that the parent exists
    private async Task ValidateParentCategoryAsync(string? parentId)
    {
        if (string.IsNullOrWhiteSpace(parentId))
            return;

        var parent = await _context.Categories
            .Find(x => x.Id == parentId)
            .FirstOrDefaultAsync();

        if (parent == null)
            throw new InvalidOperationException(
                "The selected parent category does not exist.");
    }

    // Prevent circular category hierarchy
    private async Task ValidateNoCircularHierarchyAsync(
        string categoryId,
        string? parentId)
    {
        var currentParentId = parentId;
        var visited = new HashSet<string>();

        while (!string.IsNullOrWhiteSpace(currentParentId))
        {
            if (currentParentId == categoryId)
                throw new InvalidOperationException(
                    "This parent selection would create a circular hierarchy.");

            if (!visited.Add(currentParentId))
                throw new InvalidOperationException(
                    "An existing circular category hierarchy was detected.");

            var parent = await _context.Categories
                .Find(x => x.Id == currentParentId)
                .FirstOrDefaultAsync();

            if (parent == null)
                break;

            currentParentId = parent.ParentCategoryId;
        }
    }

    // Generate a unique URL slug
    private async Task<string> GenerateUniqueSlugAsync(
        string name,
        string? excludeId = null)
    {
        var slug = Regex.Replace(
            name.ToLowerInvariant().Trim(),
            @"[^a-z0-9]+",
            "-").Trim('-');

        if (string.IsNullOrWhiteSpace(slug))
            slug = "category";

        var candidate = slug;
        var counter = 1;

        while (await _context.Categories.Find(
            x => x.Slug == candidate &&
                 (excludeId == null || x.Id != excludeId)
        ).AnyAsync())
        {
            candidate = $"{slug}-{counter}";
            counter++;
        }

        return candidate;
    }

    private static CategoryResponseDto MapToDto(Category category)
    {
        return new CategoryResponseDto
        {
            Id = category.Id,
            Name = category.Name,
            Slug = category.Slug,
            Description = category.Description,
            ParentCategoryId = category.ParentCategoryId,
            Status = category.Status,
            CreatedAt = category.CreatedAt
        };
    }
}
