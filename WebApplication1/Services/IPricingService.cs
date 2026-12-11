using CoffeeShopApi.Configuration;

namespace CoffeeShopApi.Services;

public interface IPricingService
{
    decimal CalculateUnitPrice(decimal basePriceUah, CoffeeShopSettings? settings = null);
    bool IsLargePortion(int volumeMl, CoffeeShopSettings? settings = null);
    decimal CalculateOrderTotal(decimal unitPrice, int quantity);
}