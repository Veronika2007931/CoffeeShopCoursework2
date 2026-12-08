using CoffeeShopApi.Data;
using CoffeeShopApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SQLitePCL;

namespace CoffeeShopApi.Repositories;

public class CategoryRepository : ICategoryRepository
{
    private readonly CoffeeShopDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly ILogger<CategoryRepository> _logger;
    private const string AllCategoriesCacheKey = "categories_all";

    public CategoryRepository(
        CoffeeShopDbContext context,
        IMemoryCache cache,
        ILogger<CategoryRepository> logger)
    {
        _context = context;
        _cache = cache;
        _logger = logger;
    }

    public async Task<IEnumerable<Category>> GetAllAsync()
    {
        _logger.LogInformation("[CategoryRepository] Виклик GetAllAsync()");
        if (_cache.TryGetValue(AllCategoriesCacheKey, out IEnumerable<Category>? cachedCategories) && cachedCategories is not null)
        {
            _logger.LogInformation("[CategoryRepository] Cache HIT — категорії отримано з кешу.");
            return cachedCategories;
        }

        _logger.LogInformation("[CategoryRepository] Cache MISS — завантаження категорій із БД SQLite.");
        var categories = await _context.Categories.AsNoTracking().ToListAsync();

        _cache.Set(AllCategoriesCacheKey, categories, TimeSpan.FromMinutes(5));
        return categories;


    }


    public async Task<Category?> GetByIdAsync(int id)
    {
        _logger.LogInformation("[CategoryRepository] Виклик GetByIdAsync({Id})", id);
        string cacheKey = $"category_{id}";

        if (_cache.TryGetValue(cacheKey, out Category? cahchedCategory))
        {
            _logger.LogInformation("[CategoryRepository] Cache HIT — категорію ID={Id} отримано з кешу.", id);
            return cahchedCategory;
        }

        _logger.LogInformation("[CategoryRepository] Cache MISS — пошук категорії ID={Id} у БД.", id);
        var category = await _context.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);

        if (category is not null)
        {
            _cache.Set(cacheKey, category, TimeSpan.FromMinutes(5));
        }
        else
        {
            _logger.LogWarning("[CategoryRepository] Категорію з ID={Id} не знайдено в БД.", id);
        }
        return category;
    }

    public async Task<Category> AddAsync(Category category)
    {
        _logger.LogInformation("[CategoryRepository] Додавання нової категорії '{Name}' у БД.", category.Name);
        _context.Categories.Add(category);
        await _context.SaveChangesAsync();

        InvalidateCache();
        return category;
    }

    public async Task<bool> UpdateAsync(Category category)
    {
        _logger.LogInformation("[CategoryRepository] Оновлення категорії ID={Id}.", category.Id);
        var existing = await _context.Categories.FindAsync(category.Id);
        if (existing is null)
        {
            _logger.LogWarning("[CategoryRepository] Не вдалося оновити: категорію ID={Id} не знайдено.", category.Id);
            return false;
        }

        existing.Name = category.Name;
        existing.Description = category.Description;


        await _context.SaveChangesAsync();
        InvalidateCache(category.Id);
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        _logger.LogInformation("[CategoryRepository] Видалення категорії ID={Id}.", id);
        var category = await _context.Categories.FindAsync(id);
        if (category is null)
        {
            _logger.LogWarning("[CategoryRepository] Не вдалося видалити: категорію ID={Id} не знайдено.", id);
            return false;
        }

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();
        InvalidateCache(id);
        return true;
    }

    public async Task DeleteAllAsync()
    {
        _logger.LogWarning("[CategoryRepository] Виконання масового видалення всіх категорій.");
        await _context.Categories.ExecuteDeleteAsync();
        InvalidateCache();
    }

    public async Task<bool> ExistsAsync(int id)
    {
        return await _context.Categories.AnyAsync(c => c.Id == id);
    }

    private void InvalidateCache(int? categoryId = null)
    {
        _cache.Remove(AllCategoriesCacheKey);
        if (categoryId.HasValue)
        {
            _cache.Remove($"category_{categoryId.Value}");

        }
        _logger.LogInformation("[CategoryRepository] Кеш категорій інвалідовано.");
    }
}