using CoffeeShopApi.Configuration;
using CoffeeShopApi.DTOs;
using CoffeeShopApi.Models;
using CoffeeShopApi.Repositories;
using CoffeeShopApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Options;

namespace CoffeeShopApi.Controllers;

public class MenuItemsController : Controller
{
    private readonly IMenuItemRepository _menuItemRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IPricingService _pricingService;
    private readonly IOrderService _orderService;
    private readonly CoffeeShopSettings _settings;
    private readonly ILogger<MenuItemsController> _logger;

    public MenuItemsController(
        IMenuItemRepository menuItemRepository,
        ICategoryRepository categoryRepository,
        IPricingService pricingService,
        IOrderService orderService,
        IOptionsSnapshot<CoffeeShopSettings> settings,
        ILogger<MenuItemsController> logger)
    {
        _menuItemRepository = menuItemRepository;
        _categoryRepository = categoryRepository;
        _pricingService = pricingService;
        _orderService = orderService;
        _settings = settings.Value;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? categoryId)
    {
        _logger.LogInformation(
            "[MenuItemsController] GET /MenuItems (Знижка: {Discount}%, Валюта: {Currency}, Поріг: {Threshold} мл)",
            _settings.PriceDiscountPercent, _settings.Currency, _settings.LargePortionThresholdMl);

        var items = categoryId.HasValue
            ? await _menuItemRepository.GetByCategoryIdAsync(categoryId.Value)
            : await _menuItemRepository.GetAllAsync();

        var dtos = items.Select(MapToDto).ToList();
        ViewBag.Categories = await _categoryRepository.GetAllAsync();
        ViewBag.SelectedCategoryId = categoryId;

        return View(dtos);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.Categories = await GetCategoriesSelectListAsync();
        return View(new CreateUpdateMenuItemDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUpdateMenuItemDto dto)
    {
        if (!await _categoryRepository.ExistsAsync(dto.CategoryId))
        {
            ModelState.AddModelError(nameof(dto.CategoryId), $"Категорії з ID {dto.CategoryId} не існує.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Categories = await GetCategoriesSelectListAsync();
            return View(dto);
        }

        var menuItem = new MenuItem
        {
            Name = dto.Name,
            Description = dto.Description,
            Price = dto.Price,
            VolumeMl = dto.VolumeMl,
            CategoryId = dto.CategoryId
        };

        await _menuItemRepository.AddAsync(menuItem);
        TempData["SuccessMessage"] = $"Позицію «{menuItem.Name}» додано до меню.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await _menuItemRepository.GetByIdAsync(id);
        if (item is null)
        {
            TempData["ErrorMessage"] = $"Позицію меню з ID {id} не знайдено.";
            return RedirectToAction(nameof(Index));
        }

        var dto = new CreateUpdateMenuItemDto
        {
            Name = item.Name,
            Description = item.Description,
            Price = item.Price,
            VolumeMl = item.VolumeMl,
            CategoryId = item.CategoryId
        };

        ViewBag.ItemId = id;
        ViewBag.Categories = await GetCategoriesSelectListAsync();
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CreateUpdateMenuItemDto dto)
    {
        if (!await _categoryRepository.ExistsAsync(dto.CategoryId))
        {
            ModelState.AddModelError(nameof(dto.CategoryId), $"Категорії з ID {dto.CategoryId} не існує.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.ItemId = id;
            ViewBag.Categories = await GetCategoriesSelectListAsync();
            return View(dto);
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
            TempData["ErrorMessage"] = $"Позицію меню з ID {id} не знайдено.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = $"Позицію «{menuItem.Name}» оновлено.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _orderService.CanDeleteMenuItemAsync(id))
        {
            TempData["ErrorMessage"] = "Неможливо видалити позицію, оскільки за нею вже оформлено замовлення.";
            return RedirectToAction(nameof(Index));
        }

        var deleted = await _menuItemRepository.DeleteAsync(id);
        if (!deleted)
        {
            TempData["ErrorMessage"] = $"Позицію меню з ID {id} не знайдено.";
        }
        else
        {
            TempData["SuccessMessage"] = "Позицію меню видалено.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<List<SelectListItem>> GetCategoriesSelectListAsync()
    {
        var categories = await _categoryRepository.GetAllAsync();
        return categories.Select(c => new SelectListItem
        {
            Value = c.Id.ToString(),
            Text = c.Name
        }).ToList();
    }

    private MenuItemDto MapToDto(MenuItem item)
    {
        decimal finalPrice = _pricingService.CalculateUnitPrice(item.Price, _settings);
        bool isLarge = _pricingService.IsLargePortion(item.VolumeMl, _settings);

        return new MenuItemDto
        {
            Id = item.Id,
            Name = item.Name,
            Description = item.Description,
            BasePriceUah = item.Price,
            FinalPrice = finalPrice,
            DisplayPrice = $"{finalPrice:0.##} {_settings.Currency}",
            VolumeMl = item.VolumeMl,
            IsLargePortion = isLarge,
            CategoryId = item.CategoryId,
            CategoryName = item.Category?.Name
        };
    }
}