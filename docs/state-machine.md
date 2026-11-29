# Order State Machine

Order creation and status updates are enforced in `OrderService` (`src/OrderRouter.Api/Services/OrderService.cs`).

```mermaid
stateDiagram-v2
    [*] --> Approved : TotalAmount <= AutoApproveLimit
    [*] --> Pending : TotalAmount > AutoApproveLimit

    Pending --> Approved
    Pending --> Rejected

    Approved --> Processing
    Approved --> Rejected

    Processing --> Completed

    Completed --> [*]
    Rejected --> [*]