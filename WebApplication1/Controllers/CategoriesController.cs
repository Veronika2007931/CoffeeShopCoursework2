using CoffeeShopApi.DTOs;
using CoffeeShopApi.Models;
using CoffeeShopApi.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeShopApi.Controllers;

public class CategoriesController : Controller
{
    private readonly ICategoryRepository _categoryRepository;

    public CategoriesController(ICategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var categories = await _categoryRepository.GetAllAsync();
        var dtos = categories.Select(c => new CategoryDto
        {
            Id = c.Id,
            Name = c.Name,
            Description = c.Description
        }).ToList();

        return View(dtos);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreateUpdateCategoryDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUpdateCategoryDto dto)
    {
        if (!ModelState.IsValid)
        {
            return View(dto);
        }

        var category = new Category
        {
            Name = dto.Name,
            Description = dto.Description
        };

        await _categoryRepository.AddAsync(category);
        TempData["SuccessMessage"] = $"Категорію «{category.Name}» створено.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _categoryRepository.GetByIdAsync(id);
        if (category is null)
        {
            TempData["ErrorMessage"] = $"Категорію з ID {id} не знайдено.";
            return RedirectToAction(nameof(Index));
        }

        var dto = new CreateUpdateCategoryDto
        {
            Name = category.Name,
            Description = category.Description
        };

        ViewBag.CategoryId = id;
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CreateUpdateCategoryDto dto)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.CategoryId = id;
            return View(dto);
        }

        var category = new Category
        {
            Id = id,
            Name = dto.Name,
            Description = dto.Description
        };

        var updated = await _categoryRepository.UpdateAsync(category);
        if (!updated)
        {
            TempData["ErrorMessage"] = $"Категорію з ID {id} не знайдено.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = $"Категорію «{category.Name}» оновлено.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _categoryRepository.DeleteAsync(id);
        if (!deleted)
        {
            TempData["ErrorMessage"] = $"Категорію з ID {id} не знайдено.";
        }
        else
        {
            TempData["SuccessMessage"] = "Категорію видалено.";
        }

        return RedirectToAction(nameof(Index));
    }
}