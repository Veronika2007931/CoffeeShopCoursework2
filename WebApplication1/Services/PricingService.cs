using CoffeeShopApi.Configuration;
using Microsoft.Extensions.Options;

namespace CoffeeShopApi.Services;

public class PricingService : IPricingService
{
    public const int MinOrderQuantity = 1;
    public const int MaxOrderQuantity = 20;
    public const int BulkDiscountThreshold = 5;
    public const decimal BulkDiscountRate = 0.10m;

    private readonly CoffeeShopSettings _defaultSettings;

    public PricingService(IOptions<CoffeeShopSettings> settings)
    {
        _defaultSettings = settings.Value;
    }

    public decimal CalculateUnitPrice(decimal basePriceUah, CoffeeShopSettings? settings = null)
    {
        var cfg = settings ?? _defaultSettings;

        if (basePriceUah <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(basePriceUah), "Базова ціна повинна бути більшою за 0.");
        }

        if (cfg.PriceDiscountPercent < 0 || cfg.PriceDiscountPercent > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(cfg.PriceDiscountPercent), "Знижка має бути в межах від 0 до 100%.");
        }

        if (cfg.ExchangeRate <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(cfg.ExchangeRate), "Курс валюти має бути більшим за 0.");
        }

        decimal discountedUah = basePriceUah * (1 - cfg.PriceDiscountPercent / 100m);
        return Math.Round(discountedUah / cfg.ExchangeRate, 2);
    }

    public bool IsLargePortion(int volumeMl, CoffeeShopSettings? settings = null)
    {
        var cfg = settings ?? _defaultSettings;

        if (volumeMl < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(volumeMl), "Об'єм не може бути від'ємним.");
        }

        return volumeMl >= cfg.LargePortionThresholdMl;
    }

    public decimal CalculateOrderTotal(decimal unitPrice, int quantity)
    {
        if (unitPrice <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(unitPrice), "Ціна позиції повинна бути більшою за 0.");
        }

        if (quantity < MinOrderQuantity || quantity > MaxOrderQuantity)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                $"Кількість порцій має бути в межах від {MinOrderQuantity} до {MaxOrderQuantity}.");
        }

        decimal subtotal = unitPrice * quantity;
        if (quantity >= BulkDiscountThreshold)
        {
            subtotal *= (1 - BulkDiscountRate);
        }

        return Math.Round(subtotal, 2);
    }
}