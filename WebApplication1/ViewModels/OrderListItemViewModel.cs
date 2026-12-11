using CoffeeShopApi.Models;

namespace CoffeeShopApi.ViewModels;

public class OrderListItemViewModel
{
    public int Id { get; set; }
    public string MenuItemName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public OrderStatus Status { get; set; }
    public string DisplayTotalPrice { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}