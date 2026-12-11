using CoffeeShopApi.Services;
using CoffeeShopApi.ViewModels;
using FluentValidation;

namespace CoffeeShopApi.Validators;

public class OrderValidator : AbstractValidator<OrderCreateViewModel>
{
    public OrderValidator()
    {
        RuleFor(x => x.MenuItemId)
            .GreaterThan(0)
            .WithMessage("Оберіть позицію меню зі списку.");

        RuleFor(x => x.Quantity)
            .InclusiveBetween(PricingService.MinOrderQuantity, PricingService.MaxOrderQuantity)
            .WithMessage($"Кількість порцій має бути від {PricingService.MinOrderQuantity} до {PricingService.MaxOrderQuantity}.");
    }
}