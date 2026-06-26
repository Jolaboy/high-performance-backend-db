# Enterprise Order Ledger API

Mission-critical backend simulation for heavy transactional order traffic. The application uses ASP.NET Core 8, Entity Framework Core, and PostgreSQL to model a secure order ledger with optimized reads, transactional status updates, and database-native auditing.

## Architecture

```text
[Client API Request] -> [.NET 8 Web API] -> [EF Core] -> [PostgreSQL]
																										|-> B-tree indexes
																										|-> trigger-backed audit logs
```

The local Docker topology mirrors the shape of a cloud deployment where PostgreSQL can be replaced by Amazon RDS PostgreSQL, the API image can be pushed to Amazon ECR, and metrics/audit telemetry can be forwarded to CloudWatch and CloudTrail in production.

## What This Demonstrates

- PostgreSQL relational schema with `customers`, `orders`, and `order_audit_logs` tables.
- B-tree indexes for primary order reads, status/date filtering, customer order history, and audit lookup paths.
- Trigger and stored procedure based status-change auditing inside PostgreSQL.
- EF Core read optimization with `AsNoTracking()` for query-heavy endpoints.
- Docker Compose orchestration for the API and database with PostgreSQL health checks.
- Environment-based connection string override for containerized and local execution.

## Run Locally With Docker

```powershell
docker compose up --build
```

The API is exposed at `http://localhost:8080`.

PostgreSQL is exposed on host port `5433` and container port `5432`:

```text
Host=localhost;Port=5433;Database=order_ledger;Username=ledger_admin;Password=SecurePassword123!
```

If you change `database/init.sql` after the database volume has already been created, recreate the local database volume so PostgreSQL runs the initialization script again:

```powershell
docker compose down -v
docker compose up --build
```

## Run The API Directly

Start PostgreSQL first, then run the Web API from the project folder:

```powershell
cd src/OrderLedgerEngine
dotnet run
```

The development profile listens on `http://localhost:5243`.

## API Endpoints

```http
GET /api/orders/{id}
```

Fetches a single order by primary key with customer details and returns query execution time.

```http
GET /api/orders?status=Pending&customerId=1&take=50
```

Fetches a bounded order list for high-read scenarios. Filters are optional. `take` is clamped between 1 and 500.

```http
PUT /api/orders/{id}/status
Content-Type: application/json

{
	"status": "Shipped"
}
```

Updates an order status through EF Core. PostgreSQL records the old and new status through the `trg_on_order_status_change` trigger.

```http
GET /api/orders/audit-logs
```

Reads status-change audit entries directly from PostgreSQL.

## Database Engineering Notes

The schema is intentionally database-forward rather than application-only:

- `idx_orders_customer_id` supports customer join paths.
- `idx_orders_status_date` supports status dashboards ordered by newest order first.
- `idx_orders_customer_date` supports customer order history reads.
- `idx_order_audit_logs_order_changed_at` supports per-order audit inspection.
- `log_order_status_change()` centralizes audit capture so application code does not need a second write call.

## Validation

```powershell
dotnet restore .\src\OrderLedgerEngine\OrderLedgerEngine.csproj
dotnet build .\src\OrderLedgerEngine\OrderLedgerEngine.csproj
docker compose config
```
