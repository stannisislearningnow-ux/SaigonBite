namespace SaigonBite.Web.Services;

public sealed record MockPaymentResult(bool Succeeded, string Status, string Reference, string? Message = null);

public interface IPaymentStrategy
{
    string Method { get; }
    IReadOnlyCollection<string> SupportedRoles { get; }
    Task<MockPaymentResult> ProcessAsync(
        decimal amount, string orderNumber, CancellationToken cancellationToken,
        bool simulateFailure = false);
}

/// <summary>These are local simulations only. No MoMo/VNPay/Apple/PayPal API is called (Tier 2).</summary>
public abstract class MockPaymentStrategy : IPaymentStrategy
{
    public abstract string Method { get; }
    public abstract IReadOnlyCollection<string> SupportedRoles { get; }

    public virtual Task<MockPaymentResult> ProcessAsync(
        decimal amount, string orderNumber, CancellationToken cancellationToken,
        bool simulateFailure = false)
    {
        if (amount < 0) throw new DomainException("Payment amount cannot be negative.");
        var isCash = Method == "Cash on Delivery";
        var reference = $"MOCK-{Method.Replace(" ", "").ToUpperInvariant()}-{Guid.NewGuid():N}"[..32];

        // COD is not an online authorization and therefore cannot be force-declined here.
        if (simulateFailure && !isCash)
        {
            return Task.FromResult(new MockPaymentResult(
                false,
                "DECLINED",
                reference,
                $"Demo decline: {Method} authorization was rejected. No order was created. Untick the failure simulation or choose another online method and retry."));
        }

        return Task.FromResult(new MockPaymentResult(
            true,
            isCash ? "PENDING_CASH" : "AUTHORIZED",
            reference,
            isCash ? "Payment will be collected by the shipper." : "Simulated authorization succeeded."));
    }
}

public sealed class MoMoStrategy : MockPaymentStrategy
{
    public override string Method => "MoMo";
    public override IReadOnlyCollection<string> SupportedRoles => ["LocalCustomer"];
}
public sealed class VnPayStrategy : MockPaymentStrategy
{
    public override string Method => "VNPay";
    public override IReadOnlyCollection<string> SupportedRoles => ["LocalCustomer"];
}
public sealed class CashOnDeliveryStrategy : MockPaymentStrategy
{
    public override string Method => "Cash on Delivery";
    public override IReadOnlyCollection<string> SupportedRoles => ["LocalCustomer", "ForeignTourist"];
}
public sealed class ApplePayStrategy : MockPaymentStrategy
{
    public override string Method => "Apple Pay";
    public override IReadOnlyCollection<string> SupportedRoles => ["ForeignTourist"];
}
public sealed class PayPalStrategy : MockPaymentStrategy
{
    public override string Method => "PayPal";
    public override IReadOnlyCollection<string> SupportedRoles => ["ForeignTourist"];
}

public sealed class PaymentStrategyFactory
{
    private readonly IReadOnlyList<IPaymentStrategy> _strategies =
    [
        new MoMoStrategy(),
        new VnPayStrategy(),
        new CashOnDeliveryStrategy(),
        new ApplePayStrategy(),
        new PayPalStrategy()
    ];

    public IReadOnlyList<string> GetAvailableMethods(string role, decimal roundedTotal)
    {
        var methods = _strategies
            .Where(s => s.SupportedRoles.Contains(role, StringComparer.OrdinalIgnoreCase))
            .Where(s => !string.Equals(s.Method, "Cash on Delivery", StringComparison.OrdinalIgnoreCase) || roundedTotal <= 1_000_000m)
            .Select(s => s.Method)
            .ToList();
        return methods;
    }

    public IPaymentStrategy GetStrategy(string role, string method, decimal roundedTotal)
    {
        var strategy = _strategies.FirstOrDefault(s =>
            string.Equals(s.Method, method, StringComparison.OrdinalIgnoreCase));

        if (strategy is null || !strategy.SupportedRoles.Contains(role, StringComparer.OrdinalIgnoreCase))
            throw new DomainException("This payment method is not available for your customer type (BR13).");

        if (string.Equals(strategy.Method, "Cash on Delivery", StringComparison.OrdinalIgnoreCase) && roundedTotal > 1_000_000m)
            throw new DomainException("Cash on Delivery is available only when the rounded total is at most VND 1,000,000 (BR14).");

        return strategy;
    }
}
