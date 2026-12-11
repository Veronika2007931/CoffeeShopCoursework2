using CoffeeShopApi.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CoffeeShopApi.ViewModels;

public class OrderCreateViewModel
{
    public int? MenuItemId { get; set; }
    public int Quantity { get; set; } = 1;
    public List<SelectListItem> AvailableMenuItems { get; set; } = new();
    public List<CartItemViewModel> CartItems { get; set; } = new();
}
