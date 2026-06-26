using System;

namespace OrderLedgerEngine.Models;

public class Order
{
    public int OrderId { get; set; }
    public int CustomerId { get; set; }
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public decimal OrderAmount { get; set; }
    public string OrderStatus { get; set; } = "Pending";
    public string? PaymentMethod { get; set; }

    // Navigation property back to Customer
    public Customer? Customer { get; set; }
}