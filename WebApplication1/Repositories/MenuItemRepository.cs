using CoffeeShopApi.Data;
using CoffeeShopApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CoffeeShopApi.Repositories;

public class MenuItemRepository : IMenuItemRepository
{
    private readonly CoffeeShopDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly ILogger<MenuItemRepository> _logger;

    private const string AllMenuItemsCacheKey = "menuitems_all";


    //IoC-контейнер
    public MenuItemRepository(
        CoffeeShopDbContext context,
        IMemoryCache cache,
        ILogger<MenuItemRepository> logger)
    {
        _context = context;
        _cache = cache;
        _logger = logger;
    }

    public async Task<IEnumerable<MenuItem>> GetAllAsync()
    {
        _logger.LogInformation("[MenuItemRepository] Виклик GetAllAsync()");

        if (_cache.TryGetValue(AllMenuItemsCacheKey, out IEnumerable<MenuItem>? cachedItems) && cachedItems is not null)
        {
            _logger.LogInformation("[MenuItemRepository] Cache HIT — позиції меню отримано з кешу.");
            return cachedItems;
        }

        _logger.LogInformation("[MenuItemRepository] Cache MISS — завантаження позицій меню із БД SQLite.");
        var items = await _context.MenuItems
            .Include(m => m.Category)
            .AsNoTracking()
            .ToListAsync();

        _cache.Set(AllMenuItemsCacheKey, items, TimeSpan.FromMinutes(5));
        return items;
    }

    public async Task<MenuItem?> GetByIdAsync(int id)
    {
        _logger.LogInformation("[MenuItemRepository] Виклик GetByIdAsync({Id})", id);
        string cacheKey = $"menuitem_{id}";

        if (_cache.TryGetValue(cacheKey, out MenuItem? cachedItem))
        {
            _logger.LogInformation("[MenuItemRepository] Cache HIT — позицію ID={Id} отримано з кешу.", id);
            return cachedItem;
        }

        _logger.LogInformation("[MenuItemRepository] Cache MISS — пошук позиції ID={Id} у БД.", id);
        var item = await _context.MenuItems
            .Include(m => m.Category)
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == id);

        if (item is not null)
        {
            _cache.Set(cacheKey, item, TimeSpan.FromMinutes(5));
        }
        else
        {
            _logger.LogWarning("[MenuItemRepository] Позицію меню з ID={Id} не знайдено в БД.", id);
        }

        return item;
    }

    public async Task<IEnumerable<MenuItem>> GetByCategoryIdAsync(int categoryId)
    {
        _logger.LogInformation("[MenuItemRepository] Виклик GetByCategoryIdAsync({CategoryId})", categoryId);
        return await _context.MenuItems
            .Include(m => m.Category)
            .Where(m => m.CategoryId == categoryId)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<MenuItem> AddAsync(MenuItem menuItem)
    {
        _logger.LogInformation("[MenuItemRepository] Додавання нової позиції '{Name}' (Ціна: {Price} грн).", menuItem.Name, menuItem.Price);
        _context.MenuItems.Add(menuItem);
        await _context.SaveChangesAsync();

        await _context.Entry(menuItem).Reference(m => m.Category).LoadAsync();
        InvalidateCache();
        return menuItem;
    }

    public async Task<bool> UpdateAsync(MenuItem menuItem)
    {
        _logger.LogInformation("[MenuItemRepository] Оновлення позиції меню ID={Id}.", menuItem.Id);
        var existing = await _context.MenuItems.FindAsync(menuItem.Id);
        if (existing is null)
        {
            _logger.LogWarning("[MenuItemRepository] Не вдалося оновити: позицію ID={Id} не знайдено.", menuItem.Id);
            return false;
        }

        existing.Name = menuItem.Name;
        existing.Description = menuItem.Description;
        existing.Price = menuItem.Price;
        existing.VolumeMl = menuItem.VolumeMl;
        existing.CategoryId = menuItem.CategoryId;

        await _context.SaveChangesAsync();
        InvalidateCache(menuItem.Id);
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        _logger.LogInformation("[MenuItemRepository] Видалення позиції меню ID={Id}.", id);
        var item = await _context.MenuItems.FindAsync(id);
        if (item is null)
        {
            _logger.LogWarning("[MenuItemRepository] Не вдалося видалити: позицію ID={Id} не знайдено.", id);
            return false;
        }

        _context.MenuItems.Remove(item);
        await _context.SaveChangesAsync();
        InvalidateCache(id);
        return true;
    }

    public async Task DeleteAllAsync()
    {
        _logger.LogWarning("[MenuItemRepository] Виконання масового видалення всіх позицій меню.");
        await _context.MenuItems.ExecuteDeleteAsync();
        InvalidateCache();
    }

    private void InvalidateCache(int? itemId = null)
    {
        _cache.Remove(AllMenuItemsCacheKey);
        if (itemId.HasValue)
        {
            _cache.Remove($"menuitem_{itemId.Value}");
        }
        _logger.LogInformation("[MenuItemRepository] Кеш позицій меню інвалідовано.");
    }
}