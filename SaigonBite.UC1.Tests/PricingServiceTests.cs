using SaigonBite.Web.Models;
using SaigonBite.Web.Services;
using Xunit;

namespace SaigonBite.UC1.Tests;

public sealed class PricingServiceTests
{
    private readonly PricingService _service = new();

    private static PricingInput Basic(
        decimal subtotal = 100_000m,
        decimal distance = 2m,
        decimal load = .5m,
        bool rain = false,
        TimeSpan? time = null,
        VoucherTerms? voucher = null)
    {
        // The one-line input's quantity is one; all test subtotals are set as the unit price.
        var placed = new DateTimeOffset(2026, 11, 28, 0, 0, 0, TimeSpan.FromHours(7))
            .Add(time ?? TimeSpan.Zero);
        return new PricingInput(
            [new PricingLine("Test item", subtotal, 1)],
            distance, load, rain, placed, voucher);
    }

    [Theory]
    [InlineData(49_999)]
    [InlineData(40_000)]
    public void Subtotal_below_50000_is_rejected(int subtotal)
    {
        Assert.Throws<DomainException>(() => _service.Calculate(Basic(subtotal: subtotal)));
    }

    [Theory]
    [InlineData(50_000)]
    [InlineData(50_001)]
    public void Subtotal_at_or_above_50000_is_accepted(int subtotal)
    {
        var quote = _service.Calculate(Basic(subtotal: subtotal));
        Assert.Equal((decimal)subtotal, quote.Subtotal);
    }

    [Theory]
    [InlineData(0.00, 15_000)]
    [InlineData(2.00, 15_000)]
    [InlineData(2.01, 20_000)]
    [InlineData(5.00, 30_000)]
    [InlineData(5.01, 37_000)]
    [InlineData(8.00, 51_000)]
    public void Delivery_fee_uses_ceiling_bands(double distance, int expected)
        => Assert.Equal((decimal)expected, PricingService.CalculateDeliveryFee((decimal)distance));

    [Fact]
    public void Distance_over_eight_km_is_rejected()
        => Assert.Throws<DomainException>(() => _service.Calculate(Basic(distance: 8.01m)));

    [Fact]
    public void Load_below_30_percent_gets_ten_percent_quiet_kitchen_discount()
        => Assert.Equal(10_000m, _service.Calculate(Basic(load: .2999m)).QuietKitchenDiscount);

    [Fact]
    public void Load_exactly_30_percent_gets_no_quiet_kitchen_discount()
        => Assert.Equal(0m, _service.Calculate(Basic(load: .30m)).QuietKitchenDiscount);

    [Fact]
    public void Rain_snapshot_adds_ten_thousand_even_when_delivery_is_free()
    {
        var quote = _service.Calculate(Basic(subtotal: 300_000m, rain: true));
        Assert.Equal(0m, quote.DeliveryFee);
        Assert.Equal(0m, quote.RushSurcharge);
        Assert.Equal(10_000m, quote.RainSurcharge);
    }

    [Fact]
    public void Free_delivery_threshold_is_applied_at_three_hundred_thousand()
    {
        var quote = _service.Calculate(Basic(subtotal: 300_000m));
        Assert.True(quote.FreeDelivery);
        Assert.Equal(0m, quote.DeliveryFee);
    }

    [Fact]
    public void One_dong_below_free_delivery_threshold_is_not_free()
    {
        var quote = _service.Calculate(Basic(subtotal: 299_999m));
        Assert.False(quote.FreeDelivery);
        Assert.Equal(15_000m, quote.DeliveryFee);
    }

    [Theory]
    [InlineData(11, 0, 3_000)]
    [InlineData(12, 59, 3_000)]
    [InlineData(13, 0, 0)]
    [InlineData(17, 30, 3_000)]
    [InlineData(19, 30, 0)]
    public void Rush_hour_start_is_inclusive_and_end_is_exclusive(int hour, int minute, int rush)
    {
        var quote = _service.Calculate(Basic(subtotal: 100_000m, distance: 2m,
            time: new TimeSpan(hour, minute, 0)));
        Assert.Equal((decimal)rush, quote.RushSurcharge);
    }

    [Fact]
    public void Percent_voucher_is_limited_by_its_cap()
    {
        var placed = new DateTimeOffset(2026, 11, 28, 0, 0, 0, TimeSpan.FromHours(7));
        var voucher = new VoucherTerms(1, "SAVE10", "PERCENT", 10m, 3_000m,
            100_000m, placed.AddDays(-1), placed.AddDays(1), true);
        var quote = _service.Calculate(Basic(subtotal: 100_000m, voucher: voucher));
        Assert.Equal(3_000m, quote.VoucherDiscount);
    }

    [Fact]
    public void Voucher_minimum_is_checked_against_original_subtotal()
    {
        var placed = new DateTimeOffset(2026, 11, 28, 0, 0, 0, TimeSpan.FromHours(7));
        var voucher = new VoucherTerms(1, "MIN", "FIXED", 5_000m, 5_000m,
            100_001m, placed.AddDays(-1), placed.AddDays(1), true);
        Assert.Throws<DomainException>(() =>
            _service.Calculate(Basic(subtotal: 100_000m, voucher: voucher)));
    }

    [Fact]
    public void Fixed_voucher_cannot_exceed_food_amount_after_quiet_discount()
    {
        var placed = new DateTimeOffset(2026, 11, 28, 0, 0, 0, TimeSpan.FromHours(7));
        var voucher = new VoucherTerms(2, "FIX", "FIXED", 200_000m, 200_000m,
            50_000m, placed.AddDays(-1), placed.AddDays(1), true);
        var quote = _service.Calculate(Basic(subtotal: 100_000m, load: .2m, voucher: voucher));
        Assert.Equal(90_000m, quote.VoucherDiscount);
        Assert.Equal(0m, quote.FoodTotal);
    }

    [Fact]
    public void Inactive_voucher_is_rejected()
    {
        var placed = new DateTimeOffset(2026, 11, 28, 0, 0, 0, TimeSpan.FromHours(7));
        var voucher = new VoucherTerms(3, "OFF", "FIXED", 1_000m, 1_000m,
            50_000m, placed.AddDays(-1), placed.AddDays(1), false);
        Assert.Throws<DomainException>(() => _service.Calculate(Basic(voucher: voucher)));
    }

    [Fact]
    public void Rounding_occurs_once_and_half_rounds_up()
    {
        var below = _service.Calculate(Basic(subtotal: 54_999m, load: .2m)); // raw = 64,499.10
        var half = _service.Calculate(Basic(subtotal: 55_000m, load: .2m));  // raw = 64,500
        Assert.Equal(64_000m, below.RoundedTotal);
        Assert.Equal(65_000m, half.RoundedTotal);
    }
}
