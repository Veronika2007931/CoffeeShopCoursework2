using CoffeeShopApi.Models;

namespace CoffeeShopApi.Services;

public interface IOrderService
{
    Task<Order> CreateOrderAsync(int menuItemId, int quantity);
    Task<bool> ChangeStatusAsync(int orderId, OrderStatus newStatus);
    Task<bool> CanDeleteMenuItemAsync(int menuItemId);
}