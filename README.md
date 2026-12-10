# DeliveryApp API

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql&logoColor=white)
![Redis](https://img.shields.io/badge/Redis-7-DC382D?logo=redis&logoColor=white)
![SignalR](https://img.shields.io/badge/SignalR-Real--Time-0078D4)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)
![Tests](https://img.shields.io/badge/xUnit-207%20passed-2EA043)

A backend REST & real-time WebSocket API for a food delivery platform (similar to Glovo / Uber Eats), built with **ASP.NET Core (.NET 10)** following **Clean Architecture** principles.

> **Note:** This is a non-commercial pet project created to practice and demonstrate production-oriented backend engineering patterns: rich domain modeling, role-based access control (RBAC) with IDOR protection, Redis caching strategies, SignalR real-time tracking, automated testing, and containerized deployment.

---

## Tech Stack

| Category | Technologies |
| --- | --- |
| **Core** | C#, .NET 10, ASP.NET Core Web API |
| **Database & ORM** | PostgreSQL 16, Entity Framework Core 10 (Npgsql, Fluent API, Code-First Migrations) |
| **Caching** | Redis 7 (`Microsoft.Extensions.Caching.StackExchangeRedis`, `IDistributedCache`) |
| **Real-Time** | ASP.NET Core SignalR (JWT-authenticated WebSocket hub) |
| **Security** | JWT Bearer Authentication, BCrypt password hashing (`BCrypt.Net-Next`), RBAC & IDOR checks |
| **Validation & Errors** | FluentValidation + `SharpGrip.FluentValidation.AutoValidation.Mvc`, Global `IExceptionHandler` (RFC 7807 `ProblemDetails`) |
| **API Docs** | Built-in OpenAPI + Scalar Interactive API Reference (`/scalar/v1`) |
| **Testing** | xUnit, Moq, FluentValidation.TestHelper (**207 unit tests**) |
| **DevOps** | Multi-stage Dockerfile (runs tests on build), Docker Compose with service healthchecks |

---

## Architecture

The solution is structured using **Clean Architecture** with clear separation of concerns and dependency inversion:

```mermaid
flowchart LR
    API["DeliveryApp.API\n(Controllers, SignalR Hub, DI, Scalar)"] --> App["DeliveryApp.Application\n(Services, DTOs, Interfaces, Validators)"]
    API --> Infra["DeliveryApp.Infrastructure\n(EF Core, PostgreSQL, Redis, JWT, BCrypt)"]
    Infra --> App
    App --> Domain["DeliveryApp.Domain\n(Rich Entities, Enums, Domain Rules)"]
    Infra --> Domain
    Tests["DeliveryApp.Tests\n(207 Unit Tests)"] --> App
    Tests --> Domain
```

### Project Structure

```text
DeliveryApp/
├── DeliveryApp.Domain/          # Domain entities (Order, Courier, Restaurant, MenuItem, OrderItem, User) & enums
├── DeliveryApp.Application/     # Business services, DTOs, Repository/UoW/Cache/Notification interfaces, FluentValidation
├── DeliveryApp.Infrastructure/  # EF Core DbContext, Fluent API configurations, Migrations, Repositories, UoW, Redis, JWT, BCrypt
├── DeliveryApp.API/             # REST controllers, SignalR DeliveryHub, OrderNotificationService, OpenAPI/Scalar, signalr-test.html
├── DeliveryApp.Tests/           # Unit tests for Domain logic, Application services, and DTO validators
├── Dockerfile                   # Multi-stage build with mandatory test execution stage
└── docker-compose.yml           # Orchestrates PostgreSQL 16, Redis 7, and API container
```

---

## Key Features & Business Logic

### 1. Role-Based Order State Machine
Order lifecycle transitions are encapsulated directly inside the `Order` domain entity (`Order.ChangeStatus`) and strictly enforced per user role:

```mermaid
stateDiagram-v2
    [*] --> Created
    Created --> Confirmed: Restaurant
    Created --> Cancelled: Client / Restaurant
    Confirmed --> Cooking: Restaurant
    Confirmed --> Cancelled: Restaurant
    Cooking --> ReadyForPickup: Restaurant
    ReadyForPickup --> inDelivery: Courier
    inDelivery --> Delivered: Courier (sets DeliveredAt)
    Delivered --> [*]
    Cancelled --> [*]
```

- **Client** can only cancel their own order while it is still in `Created` status.
- **Restaurant** manages `Created -> Confirmed -> Cooking -> ReadyForPickup` and can cancel orders before cooking starts.
- **Courier** moves assigned orders `ReadyForPickup -> inDelivery -> Delivered`.
- **Admin** can override any status transition.

### 2. Geo-Based Delivery Fee Calculation
When an order is placed, `Order.CalculateDeliveryFee` computes the delivery fee dynamically using the **Haversine formula** between the restaurant's coordinates and the client's delivery address:
- Great-circle distance using Earth radius `6371 km`
- Road detour multiplier: `1.3x`
- Pricing formula: `5.00` base fee + `2.50` per estimated road km (rounded to 2 decimal places)
- Automatically added to the order's `TotalAmount`

### 3. Courier Shifts, Self-Assignment & Earnings
- **Shift management:** Couriers start offline (`IsActive = false`) and toggle availability. Going offline is blocked if the courier has active orders.
- **Self-assignment feed:** Active couriers browse unassigned orders (`GET /api/orders/available`) and claim orders (`POST /api/orders/{orderId}/take`).
- **Concurrency limit & optimistic locking:** A courier can hold at most **2 active orders** simultaneously; orders can only be claimed in `Confirmed`, `Cooking`, or `ReadyForPickup` status. PostgreSQL `xmin` optimistic concurrency (`IsRowVersion()`) protects against race conditions on concurrent order updates/claims, returning `409 Conflict`.
- **Delivery completion & rewards:** Completing a delivery (`PATCH /api/orders/{orderId}/complete`) atomically marks the order `Delivered` (recording `DeliveredAt`) and credits the courier's `CompletedOrders` and `TotalEarnings` via `Courier.AddDeliveryReward`.

### 4. Redis Distributed Caching Strategy
Caching is abstracted behind `ICacheService` and implemented with Redis (`DeliveryApp_` key prefix):
- **Restaurant catalog & menus (Cache-Aside, 10 min TTL):** `restaurants:all` and `restaurant:{id}` are served from Redis and explicitly invalidated on restaurant creation, menu item creation, updates, or availability toggles.
- **Courier ownership cache (10 min TTL):** `courier:owner:{id}` avoids repeated database authorization lookups on frequent GPS updates.
- **Live GPS write-throttling (3 min TTL):** `courier:location:{id}` updates Redis on every location ping while persisting coordinates to PostgreSQL only when the cached entry expires—reducing database write load during active deliveries, with automatic DB fallback on cache misses.

### 5. Real-Time Notifications & Live Tracking (SignalR)
Authenticated clients connect to `/hubs/delivery` using a JWT token (`?access_token=...`). Upon connection, `DeliveryHub` automatically subscribes the socket to isolated groups (`user_{userId}` and, for restaurant staff, `restaurant_{restaurantId}`).

| SignalR Event | Recipients | Trigger |
| --- | --- | --- |
| `OrderCreated` | `restaurant_{restaurantId}` | Client creates a new order |
| `OrderStatusChanged` | Client, Restaurant, Assigned Courier | Status update, cancellation, or courier assignment |
| `CourierLocationUpdated` | Clients with active `inDelivery` orders | Courier sends updated GPS coordinates |

A lightweight browser testing utility is included at [DeliveryApp.API/signalr-test.html](DeliveryApp.API/signalr-test.html).

### 6. Security, RBAC & IDOR Protection
- **Authentication:** Stateless JWT Bearer tokens containing `sub`/`NameIdentifier`, `email`, `Role`, and optional `RestaurantId` claims; passwords salted and hashed with **BCrypt**.
- **Role-Based Access Control (RBAC):** Distinct permissions for `Client`, `Restaurant`, `Courier`, and `Admin` roles. Role reassignment is restricted to `Admin` (`PATCH /api/users/{id}/role`).
- **IDOR Protection:** Services verify resource ownership against JWT claims so clients can only access/cancel their own orders, restaurants can only modify their own menu items and orders, couriers can only update/complete their own deliveries, and clients can only track a courier currently delivering their active `inDelivery` order.

---

## API Overview

Interactive API documentation (with Bearer JWT authentication support) is powered by **Scalar** and available at `/scalar/v1` in Development mode.

### Users (`/api/users`)
| Method | Endpoint | Access | Description |
| --- | --- | --- | --- |
| `POST` | `/api/users/register` | Public | Register a new client account |
| `POST` | `/api/users/register-courier` | Public | Self-register a new courier account + profile |
| `POST` | `/api/users/login` | Public | Authenticate and receive a JWT token |
| `GET` | `/api/users/me` | Authenticated | Get current user profile from JWT claims |
| `GET` | `/api/users/{id}` | `Admin` | Get user details by ID |
| `PATCH` | `/api/users/{id}/role` | `Admin` | Update user role and restaurant binding |

### Restaurants & Menu (`/api/restaurants`)
| Method | Endpoint | Access | Description |
| --- | --- | --- | --- |
| `GET` | `/api/restaurants` | Public | List active restaurants (Redis cached) |
| `GET` | `/api/restaurants/{id}` | Public | Get restaurant details with menu (Redis cached) |
| `POST` | `/api/restaurants` | `Admin` | Create a new restaurant |
| `POST` | `/api/restaurants/menu-items` | `Restaurant` | Add a menu item to own restaurant |
| `PUT` | `/api/restaurants/menu-items/{menuItemId}` | `Restaurant` | Update a menu item of own restaurant |
| `PATCH` | `/api/restaurants/menu-items/{menuItemId}/toggle` | `Restaurant` | Toggle menu item availability |

### Couriers (`/api/couriers`)
| Method | Endpoint | Access | Description |
| --- | --- | --- | --- |
| `POST` | `/api/couriers` | `Admin` | Create a courier profile for a user |
| `GET` | `/api/couriers/{id}` | `Admin` | Get courier details, completed orders & earnings |
| `GET` | `/api/couriers/available` | `Admin` | List currently active couriers |
| `PATCH` | `/api/couriers/me/toggle-status` | `Courier` | Toggle active shift status |
| `PATCH` | `/api/couriers/{courierId}/location` | `Courier` | Update live GPS coordinates (Redis + SignalR) |
| `GET` | `/api/couriers/{courierId}/location` | `Client` | Track courier delivering client's active order |

### Orders (`/api/orders`)
| Method | Endpoint | Access | Description |
| --- | --- | --- | --- |
| `POST` | `/api/orders` | `Client` | Create a new order (validates menu & calculates fee) |
| `GET` | `/api/orders/{id}` | `Client`, `Restaurant`, `Admin` | Get order details (with ownership check) |
| `GET` | `/api/orders/my` | `Client` | Get current client's order history |
| `GET` | `/api/orders/restaurant/my` | `Restaurant` | Get orders for the authenticated restaurant |
| `POST` | `/api/orders/{id}/cancel` | `Client`, `Restaurant`, `Admin` | Cancel an order (subject to state machine rules) |
| `PATCH` | `/api/orders/{id}/status` | `Client`, `Restaurant`, `Courier`, `Admin` | Transition order status |
| `GET` | `/api/orders/available` | `Courier` | Browse available orders ready to be claimed |
| `POST` | `/api/orders/{orderId}/take` | `Courier` | Self-assign an available order (max 2 active) |
| `GET` | `/api/orders/my-deliveries` | `Courier` | List courier's active deliveries |
| `PATCH` | `/api/orders/{orderId}/complete` | `Courier` | Complete delivery and award courier earnings |

---

## Getting Started

### Option 1: Docker Compose (Recommended)

Prerequisites: [Docker Desktop](https://www.docker.com/products/docker-desktop/)

```bash
git clone https://github.com/arsenii-kov/DeliveryAppAPI.git
cd DeliveryAppAPI
docker compose up --build
```

What happens automatically:
1. The multi-stage `Dockerfile` restores packages, runs all **207 unit tests** (failing the build if any test fails), and publishes the API in Release mode.
2. PostgreSQL 16 and Redis 7 start with healthchecks.
3. On startup, the API automatically applies EF Core migrations (`Database.MigrateAsync()`) and seeds demo data (`DbSeeder`)—an admin, a demo client, 2 restaurants with menus and managers, and 2 couriers.
4. Open Scalar API UI at **http://localhost:8080/scalar/v1**.

#### Seeded Demo Accounts (Development / Docker)
| Role | Email | Password |
| --- | --- | --- |
| `Admin` | `admin@delivery.com` | `Admin123!` |
| `Client` | `client@delivery.com` | `Client123!` |
| `Restaurant` (Pizza Napoli) | `pizza@delivery.com` | `Rest123!` |
| `Restaurant` (Sushi Master) | `sushi@delivery.com` | `Rest123!` |
| `Courier` (Active, Car) | `courier1@delivery.com` | `Courier123!` |
| `Courier` (Offline, Scooter) | `courier2@delivery.com` | `Courier123!` |

To stop and remove containers (add `-v` to also wipe the Postgres volume):
```bash
docker compose down
```

### Option 2: Run Locally with .NET SDK

Prerequisites:
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- PostgreSQL 16 (running on `localhost:5432`)
- Redis 7 (running on `localhost:6379`)

1. Update connection strings and JWT settings in `DeliveryApp.API/appsettings.json` (or via User Secrets / environment variables).
2. Run the API (EF Core migrations run automatically on startup):
   ```bash
   dotnet run --project DeliveryApp.API
   ```
3. Open **https://localhost:7169/scalar/v1** (or `http://localhost:5147/scalar/v1`).

### Testing SignalR Real-Time Events

1. Authenticate via `POST /api/users/login` in Scalar and copy the JWT token.
2. Open `DeliveryApp.API/signalr-test.html` in a browser.
3. Enter the hub URL (`http://localhost:8080/hubs/delivery` for Docker or `https://localhost:7169/hubs/delivery` locally) and paste the JWT token.
4. Click **Connect** and trigger order creation, status updates, or courier GPS pings to watch live events stream in.

---

## Testing

The test suite (`DeliveryApp.Tests`) contains **207 unit tests** built with **xUnit**, **Moq**, and **FluentValidation.TestHelper**:

- **Domain (`OrderTests`, `CourierTests`):** Order status transitions across all roles, courier assignment invariants, delivery completion rules, Haversine fee calculation, and courier reward accumulation.
- **Application Services (`OrderServiceTests`, `RestaurantServiceTests`, `CourierServiceTests`, `UserServiceTests`):** Full business workflow coverage including Redis cache hit/miss/invalidation paths, DB fallback, SignalR notifications, RBAC/IDOR guards, shift limits, and error handling.
- **Validators (`OrderValidatorsTests`, `RestaurantValidatorsTests`, `CourierValidatorsTests`, `UserValidatorsTests`):** Input validation rules, string boundaries, coordinate ranges, enum checks, and nested item validation.

Run all tests locally:
```bash
dotnet test
```
