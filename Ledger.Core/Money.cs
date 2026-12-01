namespace Billing;

public readonly record struct Money(decimal Amount, string Currency);

public record Address(string City, string Country);
public record Customer(string Name, Address Address);

public static class Rules
{
	public const string Prefix = "inv";
	public const string Tag = $"{Prefix}-2026";

	public static bool IsIndian(Customer c) => c is { Address.Country: "IN"};
}

