using Microsoft.EntityFrameworkCore;
using OrderLedgerEngine.Data;

var builder = WebApplication.CreateBuilder(args);

// 1. Register the high-performance PostgreSQL Database Context
builder.Services.AddDbContext<LedgerDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("PostgresConnection")));

// 2. Add controllers and API explorer dependencies
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

// 3. Force routing mapping for API controllers
app.UseAuthorization();
app.MapControllers();

app.Run();