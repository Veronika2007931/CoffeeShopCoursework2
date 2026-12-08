using CoffeeShopApi.Configuration;
using CoffeeShopApi.DTOs;
using CoffeeShopApi.Models;
using CoffeeShopApi.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace CoffeeShopApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MenuItemsController : ControllerBase
{
    private readonly IMenuItemRepository _menuItemRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly CoffeeShopSettings _settings;
    private readonly ILogger<MenuItemsController> _logger;

    public MenuItemsController(
        IMenuItemRepository menuItemRepository,
        ICategoryRepository categoryRepository,
        IOptionsSnapshot<CoffeeShopSettings> settings,
        ILogger<MenuItemsController> logger)
    {
        _menuItemRepository = menuItemRepository;
        _categoryRepository = categoryRepository;
        _settings = settings.Value;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<MenuItemDto>>> GetAll()
    {
        _logger.LogInformation(
            "[MenuItemsController] GET /api/MenuItems (Знижка: {Discount}%, Валюта: {Currency}, Поріг великої порції: {Threshold} мл)",
            _settings.PriceDiscountPercent, _settings.Currency, _settings.LargePortionThresholdMl);

        var items = await _menuItemRepository.GetAllAsync();
        var dtos = items.Select(MapToDto);
        return Ok(dtos);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MenuItemDto>> GetById(int id)
    {
        var item = await _menuItemRepository.GetByIdAsync(id);
        if (item is null)
        {
            return NotFound($"Позицію меню з ID {id} не знайдено.");
        }

        return Ok(MapToDto(item));
    }

    [HttpPost]
    public async Task<ActionResult<MenuItemDto>> Create([FromBody] CreateUpdateMenuItemDto dto)
    {
        if (!await _categoryRepository.ExistsAsync(dto.CategoryId))
        {
            return BadRequest($"Категорії з ID {dto.CategoryId} не існує.");
        }

        var menuItem = new MenuItem
        {
            Name = dto.Name,
            Description = dto.Description,
            Price = dto.Price,
            VolumeMl = dto.VolumeMl,
            CategoryId = dto.CategoryId
        };

        var created = await _menuItemRepository.AddAsync(menuItem);
        var resultDto = MapToDto(created);

        return CreatedAtAction(nameof(GetById), new { id = resultDto.Id }, resultDto);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] CreateUpdateMenuItemDto dto)
    {
        if (!await _categoryRepository.ExistsAsync(dto.CategoryId))
        {
            return BadRequest($"Категорії з ID {dto.CategoryId} не існує.");
        }

        var menuItem = new MenuItem
        {
            Id = id,
            Name = dto.Name,
            Description = dto.Description,
            Price = dto.Price,
            VolumeMl = dto.VolumeMl,
            CategoryId = dto.CategoryId
        };

        var updated = await _menuItemRepository.UpdateAsync(menuItem);
        if (!updated)
        {
            return NotFound($"Позицію меню з ID {id} не знайдено.");
        }

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _menuItemRepository.DeleteAsync(id);
        if (!deleted)
        {
            return NotFound($"Позицію меню з ID {id} не знайдено.");
        }

        return NoContent();
    }

    [HttpDelete]
    public async Task<IActionResult> DeleteAll()
    {
        await _menuItemRepository.DeleteAllAsync();
        return NoContent();
    }

    private MenuItemDto MapToDto(MenuItem item)
    {

        decimal discountedUah = item.Price * (1 - _settings.PriceDiscountPercent / 100m);


        decimal rate = _settings.ExchangeRate > 0 ? _settings.ExchangeRate : 1.0m;
        decimal finalPrice = Math.Round(discountedUah / rate, 2);

        return new MenuItemDto
        {
            Id = item.Id,
            Name = item.Name,
            Description = item.Description,
            BasePriceUah = item.Price,
            FinalPrice = finalPrice,
            DisplayPrice = $"{finalPrice:0.##} {_settings.Currency}",
            VolumeMl = item.VolumeMl,
            IsLargePortion = item.VolumeMl >= _settings.LargePortionThresholdMl,
            CategoryId = item.CategoryId,
            CategoryName = item.Category?.Name
        };
    }
}