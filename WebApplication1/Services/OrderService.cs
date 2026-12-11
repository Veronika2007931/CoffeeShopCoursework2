using CoffeeShopApi.Models;
using CoffeeShopApi.Repositories;

namespace CoffeeShopApi.Services;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IMenuItemRepository _menuItemRepository;
    private readonly IPricingService _pricingService;
    private readonly ILogger<OrderService> _logger;

    public OrderService(
        IOrderRepository orderRepository,
        IMenuItemRepository menuItemRepository,
        IPricingService pricingService,
        ILogger<OrderService> logger)
    {
        _orderRepository = orderRepository;
        _menuItemRepository = menuItemRepository;
        _pricingService = pricingService;
        _logger = logger;
    }

    public async Task<Order> CreateOrderAsync(int menuItemId, int quantity)
    {
        if (quantity < PricingService.MinOrderQuantity || quantity > PricingService.MaxOrderQuantity)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                $"Кількість порцій має бути від {PricingService.MinOrderQuantity} до {PricingService.MaxOrderQuantity}.");
        }

        var menuItem = await _menuItemRepository.GetByIdAsync(menuItemId);
        if (menuItem is null)
        {
            throw new KeyNotFoundException($"Позицію меню з ID {menuItemId} не знайдено.");
        }

        decimal unitPrice = _pricingService.CalculateUnitPrice(menuItem.Price);
        decimal totalPrice = _pricingService.CalculateOrderTotal(unitPrice, quantity);

        var order = new Order
        {
            MenuItemId = menuItemId,
            Quantity = quantity,
            Status = OrderStatus.Pending,
            TotalPrice = totalPrice,
            CreatedAt = DateTime.UtcNow
        };

        _logger.LogInformation(
            "[OrderService] Створення замовлення на позицію ID={MenuItemId}, к-сть={Quantity}, сума={Total}.",
            menuItemId, quantity, totalPrice);

        return await _orderRepository.AddAsync(order);
    }

    public async Task<bool> ChangeStatusAsync(int orderId, OrderStatus newStatus)
    {
        var order = await _orderRepository.GetByIdAsync(orderId);
        if (order is null)
        {
            return false;
        }

        bool isAllowed = (order.Status, newStatus) switch
        {
            (OrderStatus.Pending, OrderStatus.Confirmed) => true,
            (OrderStatus.Pending, OrderStatus.Cancelled) => true,
            (OrderStatus.Confirmed, OrderStatus.Completed) => true,
            (OrderStatus.Confirmed, OrderStatus.Cancelled) => true,
            _ => false
        };

        if (!isAllowed)
        {
            throw new InvalidOperationException(
                $"Перехід зі статусу {order.Status} у статус {newStatus} заборонено.");
        }

        order.Status = newStatus;
        return await _orderRepository.UpdateAsync(order);
    }

    public async Task<bool> CanDeleteMenuItemAsync(int menuItemId)
    {
        return !await _orderRepository.HasOrdersForMenuItemAsync(menuItemId);
    }
}