using EventSystem.Api.DTOs;

namespace EventSystem.Api.Services.Interfaces;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync();
    Task<CategoryDto> CreateAsync(int adminUserId, CategoryCreateUpdateDto dto);
    Task<CategoryDto> UpdateAsync(int adminUserId, int categoryId, CategoryCreateUpdateDto dto);
    Task DeleteAsync(int adminUserId, int categoryId);
}
