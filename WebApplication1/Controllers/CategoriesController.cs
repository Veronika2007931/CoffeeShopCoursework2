using CoffeeShopApi.Configuration;
using CoffeeShopApi.DTOs;
using CoffeeShopApi.Models;
using CoffeeShopApi.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace CoffeeShopApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController : ControllerBase
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly IMenuItemRepository _menuItemRepository;
    private readonly CoffeeShopSettings _settings;

    public CategoriesController(
        ICategoryRepository categoryRepository,
        IMenuItemRepository menuItemRepository,
        IOptionsSnapshot<CoffeeShopSettings> settings)
    {
        _categoryRepository = categoryRepository;
        _menuItemRepository = menuItemRepository;
        _settings = settings.Value;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CategoryDto>>> GetAll()
    {
        var categories = await _categoryRepository.GetAllAsync();
        var dtos = categories.Select(c => new CategoryDto
        {
            Id = c.Id,
            Name = c.Name,
            Description = c.Description
        });

        return Ok(dtos);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CategoryDto>> GetById(int id)
    {
        var category = await _categoryRepository.GetByIdAsync(id);
        if (category is null)
        {
            return NotFound($"Категорію з ID {id} не знайдено.");
        }

        return Ok(new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description
        });
    }

    [HttpGet("{id:int}/items")]
    public async Task<ActionResult<IEnumerable<MenuItemDto>>> GetItemsByCategory(int id)
    {
        if (!await _categoryRepository.ExistsAsync(id))
        {
            return NotFound($"Категорію з ID {id} не знайдено.");
        }

        var items = await _menuItemRepository.GetByCategoryIdAsync(id);
        decimal rate = _settings.ExchangeRate > 0 ? _settings.ExchangeRate : 1.0m;

        var dtos = items.Select(m =>
        {
            decimal discountedUah = m.Price * (1 - _settings.PriceDiscountPercent / 100m);
            decimal finalPrice = Math.Round(discountedUah / rate, 2);

            return new MenuItemDto
            {
                Id = m.Id,
                Name = m.Name,
                Description = m.Description,
                BasePriceUah = m.Price,
                FinalPrice = finalPrice,
                DisplayPrice = $"{finalPrice:0.##} {_settings.Currency}",
                VolumeMl = m.VolumeMl,
                IsLargePortion = m.VolumeMl >= _settings.LargePortionThresholdMl,
                CategoryId = m.CategoryId,
                CategoryName = m.Category?.Name
            };
        });

        return Ok(dtos);
    }

    [HttpPost]
    public async Task<ActionResult<CategoryDto>> Create([FromBody] CreateUpdateCategoryDto dto)
    {
        var category = new Category
        {
            Name = dto.Name,
            Description = dto.Description
        };

        var created = await _categoryRepository.AddAsync(category);

        var resultDto = new CategoryDto
        {
            Id = created.Id,
            Name = created.Name,
            Description = created.Description
        };

        return CreatedAtAction(nameof(GetById), new { id = resultDto.Id }, resultDto);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] CreateUpdateCategoryDto dto)
    {
        var category = new Category
        {
            Id = id,
            Name = dto.Name,
            Description = dto.Description
        };

        var updated = await _categoryRepository.UpdateAsync(category);
        if (!updated)
        {
            return NotFound($"Категорію з ID {id} не знайдено.");
        }

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _categoryRepository.DeleteAsync(id);
        if (!deleted)
        {
            return NotFound($"Категорію з ID {id} не знайдено.");
        }

        return NoContent();
    }

    [HttpDelete]
    public async Task<IActionResult> DeleteAll()
    {
        await _categoryRepository.DeleteAllAsync();
        return NoContent();
    }
}