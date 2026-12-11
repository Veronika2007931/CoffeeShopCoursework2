using CoffeeShopApi.Data;
using CoffeeShopApi.Models;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopApi.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly CoffeeShopDbContext _context;
    private readonly ILogger<OrderRepository> _logger;

    public OrderRepository(CoffeeShopDbContext context, ILogger<OrderRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IEnumerable<Order>> GetAllAsync()
    {
        _logger.LogInformation("[OrderRepository] Отримання списку всіх замовлень.");
        return await _context.Orders
            .Include(o => o.MenuItem)
            .ThenInclude(m => m!.Category)
            .AsNoTracking()
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();
    }

    public async Task<Order?> GetByIdAsync(int id)
    {
        _logger.LogInformation("[OrderRepository] Пошук замовлення ID={Id}.", id);
        return await _context.Orders
            .Include(o => o.MenuItem)
            .ThenInclude(m => m!.Category)
            .FirstOrDefaultAsync(o => o.Id == id);
    }

    public async Task<bool> HasOrdersForMenuItemAsync(int menuItemId)
    {
        return await _context.Orders.AnyAsync(o => o.MenuItemId == menuItemId);
    }

    public async Task<Order> AddAsync(Order order)
    {
        _logger.LogInformation("[OrderRepository] Збереження нового замовлення для позиції ID={MenuItemId}.", order.MenuItemId);
        _context.Orders.Add(order);
        await _context.SaveChangesAsync();
        return order;
    }

    public async Task<bool> UpdateAsync(Order order)
    {
        _logger.LogInformation("[OrderRepository] Оновлення замовлення ID={Id}.", order.Id);
        var existing = await _context.Orders.FindAsync(order.Id);
        if (existing is null)
        {
            return false;
        }

        existing.Quantity = order.Quantity;
        existing.Status = order.Status;
        existing.TotalPrice = order.TotalPrice;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        _logger.LogInformation("[OrderRepository] Видалення замовлення ID={Id}.", id);
        var order = await _context.Orders.FindAsync(id);
        if (order is null)
        {
            return false;
        }

        _context.Orders.Remove(order);
        await _context.SaveChangesAsync();
        return true;
    }
}