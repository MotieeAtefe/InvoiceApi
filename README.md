# InvoiceApi

RESTful **Invoice & Product Management API** built with **ASP.NET Core Web API (C#)** and **Entity Framework Core**, featuring JWT authentication, SQL Server persistence, MongoDB audit logging, Redis connection infrastructure, global exception handling, background processing, and automated xUnit tests.

The project provides invoice and product management, secure authentication, automatic invoice total calculation, and asynchronous audit logging to track changes made to invoices and their items.

> **Status:** The project currently targets **.NET 5** (out of support). An upgrade to **.NET 8** is planned as the next maintenance step.

## Features

- **Invoice Management** – Create, list, retrieve, and print invoices (`api/Invoice`).
- **Product Management** – Full CRUD operations for products (`api/Product`).
- **JWT Authentication & Authorization** – JWT Bearer authentication with BCrypt password hashing. Invoice and Product endpoints are protected using `[Authorize]`.
- **Invoice Total Calculation** – Automatically calculates invoice amounts on the server.
- **Invoice Audit Logging** – Tracks changes made to invoices and their items.
- **Asynchronous Audit Processing** – Uses a thread-safe bounded `Channel<T>` queue (`IAuditEventQueue`) to decouple audit logging from HTTP request processing.
- **Background Audit Worker** – Persists audit events asynchronously through `AuditBackgroundService`, with cancellation support, dependency injection scopes, backpressure handling, and per-event exception isolation.
- **MongoDB Audit Storage** – Stores invoice change events in MongoDB.
- **Global Exception Handling** – Custom exception middleware with typed application exceptions (`BadRequest`, `NotFound`, `Conflict`, and `Unauthorized`).
- **Redis Connection Infrastructure** – Thread-safe lazy connection management using `IRedisConnectionProvider`, `SemaphoreSlim`, and StackExchange.Redis.
- **API Documentation** – Interactive Swagger UI with JWT Bearer authorization support.
- **Unit Testing** – Automated xUnit tests covering invoice business logic, audit queue concurrency, background worker resilience, token services, password hashing, current-user handling, and exception middleware.
- **Integration Testing** – Integration tests for verifying API behavior and component interactions.
- **Mocking** – Uses mock dependencies to isolate components and test application behavior.

## Tech Stack

- **C# / ASP.NET Core Web API** (.NET 5 — planned upgrade to .NET 8)
- **Entity Framework Core** + **SQL Server** – Relational data persistence
- **MongoDB** – Invoice audit log storage
- **Redis** – Connection infrastructure using StackExchange.Redis
- **JWT Bearer** – Authentication and authorization
- **BCrypt** – Password hashing
- **Swagger / OpenAPI** – API documentation
- **xUnit** – Unit testing
- **Docker** – Local database environment

## API Overview

| Area     | Examples                                                     |
| -------- | ------------------------------------------------------------ |
| Auth     | User registration and login, JWT generation                  |
| Products | Create, retrieve, update, and delete products                |
| Invoices | Create, list, retrieve, calculate totals, and print invoices |
| Audit    | Store and review invoice change history in MongoDB           |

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
  Security/       # Authentication and password hashing
  Audit/          # MongoDB audit models, channel queue, and background worker
  Settings/       # Strongly typed configuration options
  Migrations/     # EF Core migrations

InvoiceApi.Tests/ # xUnit unit tests
```

## Prerequisites

- **.NET 5 SDK** (current target)
- **SQL Server** (local instance or Docker)
- **MongoDB** (local instance or Docker)
- **Redis** (optional at startup — connected lazily on first `GetConnectionAsync()` call)
- **Git**