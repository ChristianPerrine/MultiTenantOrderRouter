# System Architecture

`MultiTenantOrderRouter` is an ASP.NET Core minimal Web API that isolates tenant data using an `X-Tenant-Id` header, persists state with Entity Framework Core and SQLite, and records domain events asynchronously via a background worker.

```mermaid
flowchart LR
    Client["Client Request (X-Tenant-Id)"] --> Middleware["TenantMiddleware"]
    Middleware --> Endpoints["Minimal API Endpoints"]
    Endpoints --> Service["OrderService"]
    Service --> Db["AppDbContext (SQLite)"]
    Service --> Bus["InMemoryEventBus (Channel)"]
    Bus --> Worker["OrderEventWorker (BackgroundService)"]
    Worker --> Db