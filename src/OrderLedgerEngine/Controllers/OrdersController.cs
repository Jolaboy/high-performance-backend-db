using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderLedgerEngine.Data;
using OrderLedgerEngine.Models;

namespace OrderLedgerEngine.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly LedgerDbContext _context;
    private static readonly HashSet<string> AllowedStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Pending",
        "Processing",
        "Shipped",
        "Completed",
        "Cancelled"
    };

    public OrdersController(LedgerDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetOrders([FromQuery] string? status, [FromQuery] int? customerId, [FromQuery] int take = 100)
    {
        var stopwatch = Stopwatch.StartNew();
        var resultLimit = Math.Clamp(take, 1, 500);

        var query = _context.Orders
            .AsNoTracking()
            .Include(order => order.Customer)
            .OrderByDescending(order => order.OrderDate)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(order => order.OrderStatus == status);
        }

        if (customerId.HasValue)
        {
            query = query.Where(order => order.CustomerId == customerId.Value);
        }

        var orders = await query.Take(resultLimit).ToListAsync();
        stopwatch.Stop();

        return Ok(new
        {
            ExecutionTimeMs = stopwatch.Elapsed.TotalMilliseconds,
            Count = orders.Count,
            Data = orders
        });
    }

    // 📈 ENDPOINT 1: High-Performance Indexed Order Lookup
    [HttpGet("{id}")]
    public async Task<IActionResult> GetOrderById(int id)
    {
        var stopwatch = Stopwatch.StartNew();

        // Performance Tuning: .AsNoTracking() bypasses EF tracking overhead for pure reads
        var order = await _context.Orders
            .AsNoTracking()
            .Include(o => o.Customer)
            .FirstOrDefaultAsync(o => o.OrderId == id);

        stopwatch.Stop();

        if (order == null) return NotFound(new { message = "Order not found" });

        return Ok(new
        {
            ExecutionTimeMs = stopwatch.Elapsed.TotalMilliseconds,
            Data = order
        });
    }

    // ⚡ ENDPOINT 2: Mutate Order Status (Fires the DB Trigger Natively)
    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdateOrderStatus(int id, [FromBody] UpdateOrderStatusRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Status) || !AllowedStatuses.Contains(request.Status))
        {
            return BadRequest(new { message = "Status must be one of: Pending, Processing, Shipped, Completed, Cancelled." });
        }

        var order = await _context.Orders.FindAsync(id);
        if (order == null) return NotFound(new { message = "Order record missing" });

        // Mutation occurs here
        order.OrderStatus = AllowedStatuses.First(status => status.Equals(request.Status, StringComparison.OrdinalIgnoreCase));
        await _context.SaveChangesAsync();

        return Ok(new { message = "Status updated securely. Database trigger executed asynchronously." });
    }

    // 🔍 ENDPOINT 3: Verify the Database Trigger Output Natively
    [HttpGet("audit-logs")]
    public async Task<IActionResult> GetDatabaseAuditLogs()
    {
        // Performance Tuning: Executing raw optimized SQL query to read the log table
        using var command = _context.Database.GetDbConnection().CreateCommand();
        command.CommandText = "SELECT log_id, order_id, old_status, new_status, changed_at FROM order_audit_logs ORDER BY changed_at DESC;";
        
        await _context.Database.OpenConnectionAsync();
        using var result = await command.ExecuteReaderAsync();
        
        var logs = new List<object>();
        while (await result.ReadAsync())
        {
            logs.Add(new
            {
                LogId = result.GetInt32(0),
                OrderId = result.GetInt32(1),
                OldStatus = result.IsDBNull(2) ? null : result.GetString(2),
                NewStatus = result.IsDBNull(3) ? null : result.GetString(3),
                ChangedAt = result.GetDateTime(4)
            });
        }

        return Ok(logs);
    }

    public sealed record UpdateOrderStatusRequest(string Status);
}