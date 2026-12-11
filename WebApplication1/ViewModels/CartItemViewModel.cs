using Microsoft.AspNetCore.Mvc.Rendering;

namespace CoffeeShopApi.ViewModels;

public class CartItemViewModel
{
    public int MenuItemId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string UnitPriceDisplay { get; set; } = string.Empty;
    public string SubtotalDisplay { get; set; } = string.Empty;
}

