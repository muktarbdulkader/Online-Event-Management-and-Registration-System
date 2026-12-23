using EventSystem.Api.DTOs;
using EventSystem.Api.Helpers;
using EventSystem.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventSystem.Api.Controllers;

[ApiController]
[Route("api/categories")]
[Produces("application/json")]
[Authorize]
public class CategoriesController : ControllerBase
{
    private readonly ICategoryService _categoryService;

    public CategoriesController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    /// <summary>List all event categories.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<CategoryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CategoryDto>>>> GetAll()
    {
        var categories = await _categoryService.GetAllAsync();
        return Ok(ApiResponse<IReadOnlyList<CategoryDto>>.Ok(categories, "Categories retrieved successfully."));
    }

    /// <summary>Create a new event category (Administrator only).</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Administrator)]
    [ProducesResponseType(typeof(ApiResponse<CategoryDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> Create([FromBody] CategoryCreateUpdateDto dto)
    {
        var category = await _categoryService.CreateAsync(User.GetUserId(), dto);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<CategoryDto>.Ok(category, "Category created successfully."));
    }

    /// <summary>Update an existing event category (Administrator only).</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Administrator)]
    [ProducesResponseType(typeof(ApiResponse<CategoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> Update(int id, [FromBody] CategoryCreateUpdateDto dto)
    {
        var category = await _categoryService.UpdateAsync(User.GetUserId(), id, dto);
        return Ok(ApiResponse<CategoryDto>.Ok(category, "Category updated successfully."));
    }

    /// <summary>Delete an unused event category (Administrator only).</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Administrator)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse>> Delete(int id)
    {
        await _categoryService.DeleteAsync(User.GetUserId(), id);
        return Ok(ApiResponse.OkMessage("Category deleted successfully."));
    }
}
