using SaigonBite.Web.Services;
using Xunit;

namespace SaigonBite.UC1.Tests;

public sealed class PaymentStrategyTests
{
    private readonly PaymentStrategyFactory _factory = new();

    [Fact]
    public void Local_customer_gets_momo_vnpay_and_cod_only()
    {
        Assert.Equal(
            new[] { "MoMo", "VNPay", "Cash on Delivery" },
            _factory.GetAvailableMethods("LocalCustomer", 100_000m));
    }

    [Fact]
    public void Tourist_gets_apple_pay_paypal_and_cod_only()
    {
        Assert.Equal(
            new[] { "Cash on Delivery", "Apple Pay", "PayPal" },
            _factory.GetAvailableMethods("ForeignTourist", 100_000m));
    }

    [Fact]
    public void Local_customer_cannot_use_apple_pay()
        => Assert.Throws<DomainException>(() => _factory.GetStrategy("LocalCustomer", "Apple Pay", 100_000m));

    [Fact]
    public void Tourist_cannot_use_momo()
        => Assert.Throws<DomainException>(() => _factory.GetStrategy("ForeignTourist", "MoMo", 100_000m));

    [Fact]
    public void Cod_is_available_at_exactly_one_million_dong()
        => Assert.Equal("Cash on Delivery", _factory.GetStrategy("LocalCustomer", "Cash on Delivery", 1_000_000m).Method);

    [Fact]
    public void Cod_is_rejected_above_one_million_dong_even_when_method_case_differs()
        => Assert.Throws<DomainException>(() => _factory.GetStrategy("LocalCustomer", "cash on delivery", 1_000_001m));

    [Fact]
    public async Task Online_payment_can_be_demonstrated_as_declined()
    {
        var result = await new MoMoStrategy().ProcessAsync(
            100_000m, "TEST-ORDER", CancellationToken.None, simulateFailure: true);

        Assert.False(result.Succeeded);
        Assert.Equal("DECLINED", result.Status);
        Assert.True((result.Message ?? "").Contains("No order was created", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Failure_simulation_does_not_decline_cash_on_delivery()
    {
        var result = await new CashOnDeliveryStrategy().ProcessAsync(
            100_000m, "TEST-ORDER", CancellationToken.None, simulateFailure: true);

        Assert.True(result.Succeeded);
        Assert.Equal("PENDING_CASH", result.Status);
    }

}
