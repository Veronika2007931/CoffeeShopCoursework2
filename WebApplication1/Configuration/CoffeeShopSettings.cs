namespace CoffeeShopApi.Configuration;

public class CoffeeShopSettings
{
    public const string SectionName = "CoffeeShopSettings";

    public decimal PriceDiscountPercent { get; set; } = 0;
    public string Currency { get; set; } = "UAH";
    public decimal ExchangeRate { get; set; } = 1.0m;
    public int LargePortionThresholdMl { get; set; } = 350;
}