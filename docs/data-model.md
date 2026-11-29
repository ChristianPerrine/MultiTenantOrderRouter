# Data Model

Relational tables and indexes are defined in `AppDbContext` (`src/OrderRouter.Api/Data/AppDbContext.cs`), and domain entities live in `src/OrderRouter.Api/Domain/Models.cs`.

```mermaid
erDiagram
    TENANT_CONFIG {
        string TenantId PK
        string Name
        decimal AutoApproveLimit
    }
    ORDERS {
        guid Id PK
        string TenantId FK
        string CustomerName
        decimal TotalAmount
        string Status
        datetime CreatedAtUtc
    }
    AUDIT_LOGS {
        int Id PK
        string TenantId FK
        guid OrderId FK
        string EventType
        string Details
        datetime TimestampUtc
    }

    TENANT_CONFIG ||--o{ ORDERS : owns
    TENANT_CONFIG ||--o{ AUDIT_LOGS : scopes