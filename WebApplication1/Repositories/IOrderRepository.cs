using CoffeeShopApi.Models;

namespace CoffeeShopApi.Repositories;

public interface IOrderRepository
{
    Task<IEnumerable<Order>> GetAllAsync();
    Task<Order?> GetByIdAsync(int id);
    Task<bool> HasOrdersForMenuItemAsync(int menuItemId);
    Task<Order> AddAsync(Order order);
    Task<bool> UpdateAsync(Order order);
    Task<bool> DeleteAsync(int id);
}