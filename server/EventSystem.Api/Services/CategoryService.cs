using EventSystem.Api.Data;
using EventSystem.Api.DTOs;
using EventSystem.Api.Exceptions;
using EventSystem.Api.Models;
using EventSystem.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EventSystem.Api.Services;

public class CategoryService : ICategoryService
{
    private readonly AppDbContext _context;
    private readonly IActivityLogService _activityLogService;

    public CategoryService(AppDbContext context, IActivityLogService activityLogService)
    {
        _context = context;
        _activityLogService = activityLogService;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync()
    {
        return await _context.Categories
            .AsNoTracking()
            .OrderBy(c => c.CategoryName)
            .Select(c => new CategoryDto
            {
                CategoryId = c.CategoryId,
                CategoryName = c.CategoryName,
                Description = c.Description,
                EventCount = c.Events.Count
            })
            .ToListAsync();
    }

    public async Task<CategoryDto> CreateAsync(int adminUserId, CategoryCreateUpdateDto dto)
    {
        var name = dto.CategoryName.Trim();
        var exists = await _context.Categories.AnyAsync(c => c.CategoryName.ToLower() == name.ToLower());
        if (exists)
        {
            throw new ConflictException($"Category '{name}' already exists.",
                new Dictionary<string, string[]> { ["categoryName"] = new[] { "A category with this name already exists." } });
        }

        var category = new Category
        {
            CategoryName = name,
            Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim()
        };

        _context.Categories.Add(category);
        await _context.SaveChangesAsync();

        await _activityLogService.LogAsync(adminUserId, "Category created", $"Created category '{category.CategoryName}' (ID {category.CategoryId}).");

        return new CategoryDto
        {
            CategoryId = category.CategoryId,
            CategoryName = category.CategoryName,
            Description = category.Description,
            EventCount = 0
        };
    }

    public async Task<CategoryDto> UpdateAsync(int adminUserId, int categoryId, CategoryCreateUpdateDto dto)
    {
        var category = await _context.Categories
            .Include(c => c.Events)
            .FirstOrDefaultAsync(c => c.CategoryId == categoryId)
            ?? throw new NotFoundException($"Category with ID {categoryId} was not found.");

        var name = dto.CategoryName.Trim();
        var duplicate = await _context.Categories
            .AnyAsync(c => c.CategoryId != categoryId && c.CategoryName.ToLower() == name.ToLower());
        if (duplicate)
        {
            throw new ConflictException($"Category '{name}' already exists.",
                new Dictionary<string, string[]> { ["categoryName"] = new[] { "A category with this name already exists." } });
        }

        var oldName = category.CategoryName;
        category.CategoryName = name;
        category.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
        await _context.SaveChangesAsync();

        await _activityLogService.LogAsync(adminUserId, "Category updated", $"Updated category ID {categoryId} from '{oldName}' to '{category.CategoryName}'.");

        return new CategoryDto
        {
            CategoryId = category.CategoryId,
            CategoryName = category.CategoryName,
            Description = category.Description,
            EventCount = category.Events.Count
        };
    }

    public async Task DeleteAsync(int adminUserId, int categoryId)
    {
        var category = await _context.Categories
            .Include(c => c.Events)
            .FirstOrDefaultAsync(c => c.CategoryId == categoryId)
            ?? throw new NotFoundException($"Category with ID {categoryId} was not found.");

        if (category.Events.Count > 0)
        {
            throw new ConflictException(
                $"Cannot delete category '{category.CategoryName}' because it is used by {category.Events.Count} event(s).");
        }

        var name = category.CategoryName;
        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();

        await _activityLogService.LogAsync(adminUserId, "Category deleted", $"Deleted category '{name}' (ID {categoryId}).");
    }
}
