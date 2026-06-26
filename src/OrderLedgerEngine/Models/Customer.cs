using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace OrderLedgerEngine.Models;

public class Customer
{
    public int CustomerId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation property for EF Core relational mapping
    [JsonIgnore]
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}