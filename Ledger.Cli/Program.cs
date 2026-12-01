using System.Runtime;
using Billing;
using static Billing.Money;

var amount = new Money(12.65m, "INR");
Console.WriteLine($"Amount is: {amount}");

var refund = amount with {Amount = 2.65m};

Console.WriteLine($"Refund amount is: {refund}");
Console.WriteLine($"Balance is: {amount with {Amount = amount.Amount - refund.Amount}}");