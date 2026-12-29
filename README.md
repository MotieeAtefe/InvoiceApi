# InvoiceApi

RESTful Invoice Management API with ASP.NET Core, JWT auth, EF Core/SQL Server, MongoDB audit logs, and xUnit tests.

The project provides invoice and product management, JWT-based authentication, and MongoDB-based audit logging to track changes made to invoices.

> **Status:** Current target is **.NET 5** (out of support). **Planned upgrade to .NET 8** is tracked as the next maintenance step.

## Features

- **Invoice Management** – Create, retrieve, and print invoices.
- **Product Management** – Full CRUD operations for products.
- **JWT Authentication & Authorization** – Secure API endpoints using JSON Web Tokens.
- **Invoice Total Calculation** – Automatically calculates invoice amounts.
- **Invoice Audit Logging** – Tracks changes made to invoices and their items.
- **Audit History Storage** – Stores invoice change events in MongoDB.
- **API Documentation** – Interactive API documentation with Swagger.
- **Unit Testing** – Automated unit tests using xUnit.

## Tech Stack

- **C# / ASP.NET Core Web API** (.NET 5, planned upgrade to .NET 8)
- **Entity Framework Core** + **SQL Server** (relational data)
- **MongoDB** (invoice audit log storage)
- **JWT (JSON Web Tokens)** + **BCrypt** (authentication/password hashing)
- **Swagger / OpenAPI** (API documentation)
- **xUnit** (unit tests)
- **Docker** (local database environment)

## API Overview

| Area | Examples |
|---|---|
| Auth | Register / login, JWT-protected endpoints |
| Products | Create, read, update, delete products |
| Invoices | Create invoice, calculate totals, print/retrieve invoice |
| Audit | Store and review invoice change history in MongoDB |

## Project Structure

```text
InvoiceApi/
  Controllers/    # API endpoints
  Services/       # Business logic
  Data/           # EF Core DbContext / data access
  Dtos/           # Request/response models
  Models/         # Domain entities
  Middleware/     # Cross-cutting concerns (e.g. exception handling)
  Security/       # Auth/JWT helpers
  Audit/          # MongoDB audit logging
InvoiceApi.Tests/ # xUnit tests
```

## Swagger Preview

> Add a real screenshot to make the project feel tangible for reviewers.

- Suggested path: `docs/images/swagger.png`
- Suggested capture: Swagger UI showing Auth / Product / Invoice endpoints.

```md
![Swagger UI](docs/images/swagger.png)
```

## Prerequisites

Before running the project, make sure you have:

- **.NET 5 SDK** (current target)
- **SQL Server**
- **MongoDB**
- **Git**

## Getting Started

### 1. Clone the Repository

```bash
git clone https://github.com/MotieeAtefe/InvoiceApi.git
cd InvoiceApi
```

### 2. Configure the Databases

Make sure SQL Server and MongoDB are running.

Configure the SQL Server connection string and MongoDB settings using application configuration or User Secrets (do not commit secrets).

Example shape (adjust to your local settings):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=InvoiceApiDb;Trusted_Connection=True;"
  },
  "MongoSettings": {
    "ConnectionString": "mongodb://localhost:27017",
    "DatabaseName": "InvoiceAuditDb"
  },
  "Jwt": {
    "Key": "<your-secret-key>",
    "Issuer": "InvoiceApi",
    "Audience": "InvoiceApiUsers"
  }
}
```

### 3. Run the Application

```bash
dotnet restore
dotnet run --project InvoiceApi/InvoiceApi.csproj
```

### 4. Run Tests

```bash
dotnet test
```

### 5. Explore the API

Once the application is running, open Swagger UI to explore and test the available endpoints.

Check the application output for the actual Swagger URL and port (for local development it is commonly `https://localhost:5001/swagger`).
