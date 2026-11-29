# MultiTenantOrderRouter

Multi-tenant order routing API built with ASP.NET Core, Entity Framework Core (SQLite), and xUnit.

## Project Layout

* `src/OrderRouter.Api` — Minimal API endpoints, middleware, domain models, EF Core `AppDbContext`, `OrderService`, and `InMemoryEventBus` + `OrderEventWorker`.
* `tests/OrderRouter.Tests` — xUnit tests covering tenant auto-approval rules, cross-tenant isolation, and state machine transitions.
* `docs/` — Architecture, data model, and order lifecycle diagrams.

## Run Tests and API

```bash
dotnet test
dotnet run --project src/OrderRouter.Api

## Example Request:
curl -X POST http://localhost:5000/orders \
  -H "Content-Type: application/json" \
  -H "X-Tenant-Id: marios-pizza" \
  -d '{"customerName":"Mike","totalAmount":32.50}'