# InvoiceApi

RESTful **Invoice & Product Management API** built with **ASP.NET Core Web API (C#)** and **Entity Framework Core**, with JWT authentication, SQL Server persistence, MongoDB audit logging, global exception handling, and xUnit unit tests.

> **Status:** The project currently targets **.NET 5** (out of support). An upgrade to **.NET 8** is planned as the next maintenance step.

## Features

- **Invoice Management** – Create, list, retrieve, and print invoices (`api/Invoice`).
- **Product Management** – Full CRUD operations for products (`api/Product`).
- **JWT Authentication & Authorization** – JWT Bearer tokens with BCrypt password hashing; `Invoice` and `Product` controllers are protected with `[Authorize]`.
- **Invoice Total Calculation** – Automatic calculation of invoice amounts on the server.
- **Invoice Audit Logging** – Records changes made to invoices and their items in MongoDB via a dedicated audit service.
- **Background Processing & Concurrency** – Audit events are pushed onto a thread-safe bounded `Channel<T>` queue (`IAuditEventQueue`) and persisted asynchronously on a background worker (`AuditBackgroundService` deriving from `BackgroundService`), decoupling MongoDB writes from HTTP request latency. Includes bounded backpressure (`FullMode.Wait`), `CancellationToken` support, DI scope-per-event resolution, and per-event exception isolation.
- **Global Exception Handling** – Custom exception middleware with typed application exceptions (`BadRequest`, `NotFound`, `Conflict`, `Unauthorized`).
- **Redis Connection Infrastructure** – Thread-safe lazy `IRedisConnectionProvider` / `RedisConnectionProvider` using `SemaphoreSlim` double-checked locking with StackExchange.Redis.
- **Interactive API Documentation** – Swagger UI (enabled in Development) with JWT Bearer authorization support.
- **Unit Testing** – Automated tests using xUnit for invoice business logic, background queue concurrency and worker resilience, token service, password hashing, current-user handling, and exception middleware.

## Tech Stack

- **C# / ASP.NET Core Web API** (.NET 5 — planned upgrade to .NET 8)
- **Entity Framework Core** + **SQL Server**
- **MongoDB** (invoice audit log storage)
- **Redis** (StackExchange.Redis — connection infrastructure)
- **JWT Bearer** + **BCrypt**
- **Swagger / OpenAPI**
- **xUnit**

## Project Structure

```text
InvoiceApi/
  Controllers/    # API endpoints (Auth, Product, Invoice)
  Services/       # Business logic and infrastructure services
  Data/           # EF Core DbContext and data access
  Dtos/           # Request/response models
  Models/         # Domain entities
  Middleware/     # Global exception handling middleware
  Exceptions/     # Custom application exceptions
  Security/       # BCrypt password hasher
  Audit/          # MongoDB audit models, channel queue, and background worker
  Settings/       # Strongly typed options (JwtSettings, MongoSettings, RedisSettings)
  Migrations/     # EF Core migrations
InvoiceApi.Tests/ # xUnit unit tests
```

## Prerequisites

- **.NET 5 SDK**
- **SQL Server** (local instance or Docker)
- **MongoDB** (local instance or Docker)
- **Redis** (optional at startup — connected lazily on first `GetConnectionAsync()` call)
- **Git**

## Getting Started

### 1. Clone the repository

```bash
git clone https://github.com/MotieeAtefe/InvoiceApi.git
cd InvoiceApi
```

### 2. Configure settings and secrets

Make sure SQL Server and MongoDB are running, then update `InvoiceApi/appsettings.json` or use [.NET User Secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets) for sensitive values (never commit real secrets).

Configuration sections expected by the application:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=InvoiceApiDb;Trusted_Connection=True;MultipleActiveResultSets=true"
  },
  "JwtSettings": {
    "Issuer": "InvoiceApi",
    "Audience": "InvoiceApiUsers",
    "ExpiryMinutes": 120
  },
  "MongoSettings": {
    "ConnectionString": "mongodb://localhost:27017",
    "DatabaseName": "LogInvoices",
    "InvoicesCollectionName": "Invoice"
  },
  "RedisSettings": {
    "ConnectionString": "localhost:6379",
    "CacheExpirationMinutes": 5
  }
}
```

Both `ConnectionStrings:DefaultConnection` and `JwtSettings:SecretKey` are intentionally left out of `appsettings.json` in the repository. Set them in User Secrets from the repository root:

```bash
dotnet user-secrets init --project InvoiceApi/InvoiceApi.csproj
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=InvoiceApiDb;Trusted_Connection=True;MultipleActiveResultSets=true" --project InvoiceApi/InvoiceApi.csproj
dotnet user-secrets set "JwtSettings:SecretKey" "<your-strong-secret-key>" --project InvoiceApi/InvoiceApi.csproj
```

### 3. Apply database migrations (first run)

```bash
dotnet ef database update --project InvoiceApi/InvoiceApi.csproj
```

(Requires the `dotnet-ef` CLI tool: `dotnet tool install --global dotnet-ef`.)

### 4. Run the API

```bash
dotnet restore
dotnet run --project InvoiceApi/InvoiceApi.csproj
```

In Development, open **Swagger UI** at:

`https://localhost:5001/swagger` (or `http://localhost:5000/swagger`)

> Note: `launchSettings.json` currently sets `launchUrl` to `weatherforecast`; navigate manually to `/swagger` to view the API documentation.

### 5. Run unit tests

```bash
dotnet test
```
