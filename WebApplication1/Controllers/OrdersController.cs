using System.Text.Json;
using CoffeeShopApi.Configuration;
using CoffeeShopApi.Models;
using CoffeeShopApi.Repositories;
using CoffeeShopApi.Services;
using CoffeeShopApi.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Options;

namespace CoffeeShopApi.Controllers;

public class OrdersController : Controller
{
    private const string CartSessionKey = "VeronaCart";

    private readonly IOrderRepository _orderRepository;
    private readonly IMenuItemRepository _menuItemRepository;
    private readonly IOrderService _orderService;
    private readonly IPricingService _pricingService;
    private readonly CoffeeShopSettings _settings;

    public OrdersController(
        IOrderRepository orderRepository,
        IMenuItemRepository menuItemRepository,
        IOrderService orderService,
        IPricingService pricingService,
        IOptions<CoffeeShopSettings> settings)
    {
        _orderRepository = orderRepository;
        _menuItemRepository = menuItemRepository;
        _orderService = orderService;
        _pricingService = pricingService;
        _settings = settings.Value;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var orders = await _orderRepository.GetAllAsync();

        var items = orders.Select(order => new OrderListItemViewModel
        {
            Id = order.Id,
            MenuItemName = order.MenuItem?.Name ?? $"Позиція #{order.MenuItemId}",
            CategoryName = order.MenuItem?.Category?.Name ?? "—",
            Quantity = order.Quantity,
            DisplayTotalPrice = FormatAmount(order.TotalPrice),
            Status = order.Status
        }).ToList();

        return View(items);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddToCart(int menuItemId, string? returnUrl = null)
    {
        var item = await _menuItemRepository.GetByIdAsync(menuItemId);
        if (item is null)
        {
            TempData["ErrorMessage"] = $"Позицію меню з ID {menuItemId} не знайдено.";
            return RedirectToAction("Index", "MenuItems");
        }

        var cart = GetCart();
        cart[menuItemId] = cart.GetValueOrDefault(menuItemId) + 1;
        SaveCart(cart);

        TempData["SuccessMessage"] = $"Додано: {item.Name} (у кошику: {cart[menuItemId]} шт.)";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "MenuItems");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ClearCart()
    {
        HttpContext.Session.Remove(CartSessionKey);
        TempData["SuccessMessage"] = "Кошик очищено.";
        return RedirectToAction(nameof(Create));
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = await BuildOrderCreateViewModelAsync();
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(OrderCreateViewModel model)
    {
        var cart = GetCart();
        if (!cart.Any())
        {
            TempData["ErrorMessage"] = "ВИ ще не обрали позиції";
            return RedirectToAction(nameof(Create));
        }

        try
        {
            foreach (var (menuItemId, quantity) in cart)
            {
                await _orderService.CreateOrderAsync(menuItemId, quantity);
            }

            cart.Clear();
            SaveCart(cart);

            TempData["SuccessMessage"] = "Замовлення успішно оформлено!";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is ArgumentOutOfRangeException || ex is KeyNotFoundException)
        {
            TempData["ErrorMessage"] = ex.Message;
            var vm = await BuildOrderCreateViewModelAsync();
            return View(vm);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, OrderStatus newStatus)
    {
        try
        {
            var updated = await _orderService.ChangeStatusAsync(id, newStatus);
            if (!updated)
            {
                TempData["ErrorMessage"] = $"Замовлення #{id} не знайдено.";
            }
            else
            {
                TempData["SuccessMessage"] = $"Статус замовлення #{id} оновлено на {newStatus}.";
            }
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var order = await _orderRepository.GetByIdAsync(id);
        if (order is null)
        {
            TempData["ErrorMessage"] = $"Замовлення #{id} не знайдено.";
            return RedirectToAction(nameof(Index));
        }

        await _orderRepository.DeleteAsync(id);
        TempData["SuccessMessage"] = $"Замовлення #{id} видалено.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<OrderCreateViewModel> BuildOrderCreateViewModelAsync()
    {
        var allMenuItems = await _menuItemRepository.GetAllAsync();
        var cart = GetCart();
        var cartItems = new List<CartItemViewModel>();

        foreach (var (menuItemId, quantity) in cart)
        {
            var menuItem = allMenuItems.FirstOrDefault(m => m.Id == menuItemId);
            if (menuItem is null) continue;

            var unitPrice = _pricingService.CalculateUnitPrice(menuItem.Price, _settings);
            var subtotal = _pricingService.CalculateOrderTotal(unitPrice, quantity);

            cartItems.Add(new CartItemViewModel
            {
                MenuItemId = menuItem.Id,
                Name = menuItem.Name,
                Quantity = quantity,
                UnitPriceDisplay = FormatAmount(unitPrice),
                SubtotalDisplay = FormatAmount(subtotal)
            });
        }

        return new OrderCreateViewModel
        {
            AvailableMenuItems = allMenuItems
                .Select(m => new SelectListItem
                {
                    Value = m.Id.ToString(),
                    Text = $"{m.Name} ({m.VolumeMl} мл)"
                })
                .ToList(),
            CartItems = cartItems
        };
    }

    private string FormatAmount(decimal amount)
    {
        var currency = string.IsNullOrWhiteSpace(_settings.Currency) ? "USD" : _settings.Currency;
        return $"{amount:0.##} {currency}";
    }

    private Dictionary<int, int> GetCart()
    {
        var json = HttpContext.Session.GetString(CartSessionKey);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new Dictionary<int, int>();
        }

        return JsonSerializer.Deserialize<Dictionary<int, int>>(json) ?? new Dictionary<int, int>();
    }

    private void SaveCart(Dictionary<int, int> cart)
    {
        var json = JsonSerializer.Serialize(cart);
        HttpContext.Session.SetString(CartSessionKey, json);
    }
}