# Multi-Tenant Order Router

A multi-tenant, event-driven Order Router REST API built with **ASP.NET Core (.NET 11.0)**, **Entity Framework Core (SQLite)**, and **Docker**. Requests are isolated per tenant via `X-Tenant-Id` middleware, processed through an asynchronous in-memory event bus and background worker, and persisted to a Docker-backed SQLite volume.

## Key Features

- **Strict Tenant Isolation:** Custom `TenantMiddleware` extracts and validates the `X-Tenant-Id` header on protected routes, scoping all order queries, state transitions, and audit logs to the active tenant.
- **Event-Driven Order Pipeline:** Order creation and status updates publish domain events to a thread-safe `InMemoryEventBus`, consumed asynchronously by `OrderEventWorker` (`BackgroundService`) to record immutable audit trails.
- **Lifecycle State Enforcement:** Validates order status transitions and prevents cross-tenant reads or mutations.
- **Containerized with Persistent Storage:** Multi-stage `Dockerfile` executes xUnit tests during image build and mounts `/app/data/orders.db` to a named Docker volume (`order-router-data`).

## Tech Stack

- **Runtime & Framework:** C#, .NET 11.0, ASP.NET Core Minimal APIs
- **Data & Persistence:** Entity Framework Core, SQLite
- **Async Messaging:** `System.Threading.Channels` / In-Memory Event Bus + `BackgroundService`
- **Testing:** xUnit (`tests/OrderRouter.Tests`)
- **Containerization:** Docker, Docker Compose

## Quick Start (Docker)

Run the API and persistent SQLite volume with one command:

```bash
docker compose up --build
```

The API listens on `http://localhost:5268`. Verify container health:

```bash
curl http://localhost:5268/health
```

### Sample Multi-Tenant Workflow

1. Create an order for Tenant A (`marios-pizza`):

```bash
curl -X POST http://localhost:5268/orders \
  -H "Content-Type: application/json" \
  -H "X-Tenant-Id: marios-pizza" \
  -d '{"customerName":"Mike","totalAmount":32.50}'
```

2. Retrieve orders scoped to Tenant A:

```bash
curl http://localhost:5268/orders \
  -H "X-Tenant-Id: marios-pizza"
```

3. Verify tenant isolation from Tenant B (`luigis-pasta`):

```bash
curl http://localhost:5268/orders \
  -H "X-Tenant-Id: luigis-pasta"
```

*(Returns an empty list `[]`—Tenant A's orders are inaccessible.)*

4. Inspect audit logs recorded by the background worker:

```bash
curl http://localhost:5268/audit-logs \
  -H "X-Tenant-Id: marios-pizza"
```

To stop the container while keeping the `order-router-data` SQLite volume intact:

```bash
docker compose down
```

## Local Development (.NET SDK)

Run the xUnit test suite and start the API locally without Docker:

```bash
dotnet test MultiTenantOrderRouter.slnx
dotnet run --project src/OrderRouter.Api/OrderRouter.Api.csproj
```

## API Endpoints

| Method | Endpoint | Header Required | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/health` | None | Service health check |
| `POST` | `/orders` | `X-Tenant-Id` | Create a new order for the active tenant |
| `GET` | `/orders` | `X-Tenant-Id` | List all orders belonging to the active tenant |
| `GET` | `/orders/{id}/document` | `X-Tenant-Id` | Retrieve formatted order document by ID |
| `PATCH` | `/orders/{id}/status` | `X-Tenant-Id` | Transition order status with state validation |
| `GET` | `/audit-logs` | `X-Tenant-Id` | List asynchronous event audit logs for the tenant |

## Project Structure

```text
├── src/
│   └── OrderRouter.Api/
│       ├── Data/          # EF Core AppDbContext
│       ├── Domain/        # Order entities, enums, and DTOs
│       ├── Messaging/     # InMemoryEventBus and OrderEventWorker
│       ├── Middleware/    # TenantMiddleware and TenantContext
│       ├── Services/      # OrderService business & state logic
│       └── Program.cs     # Minimal API endpoints and DI setup
├── tests/
│   └── OrderRouter.Tests/ # xUnit unit and tenant-isolation tests
├── Dockerfile             # Multi-stage build, test, and runtime image
├── docker-compose.yml     # Port mapping (5268:8080) and SQLite volume
└── MultiTenantOrderRouter.slnx
```

## License

This project is licensed under the [MIT License](LICENSE).
