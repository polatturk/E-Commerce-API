# E-Commerce API

A layered, production-style RESTful e-commerce backend built with **ASP.NET Core 8** and **Entity Framework Core**. The project implements JWT-based authentication, Google OAuth sign-in, role-based authorization, and ownership-based access control across all user-facing resources (cart, orders, addresses, payments).

**Live API (Swagger UI):** [https://ecommerceapi.polatturkdev.com/swagger](https://ecommerceapi.polatturkdev.com/swagger)

---

## Table of Contents

- [Overview](#overview)
- [Tech Stack](#tech-stack)
- [Architecture](#architecture)
- [Features](#features)
- [Security](#security)
- [Database Schema](#database-schema)
- [Getting Started](#getting-started)
- [Configuration](#configuration)
- [API Endpoints](#api-endpoints)
- [Deployment](#deployment)
- [Roadmap](#roadmap)

---

## Overview

This project is a backend API for a basic e-commerce platform: product catalog, shopping cart, checkout, orders, payments, and user account management. It was built to practice and demonstrate real-world backend patterns — layered architecture, repository/unit-of-work, DTO-based data contracts, JWT authentication, OAuth integration, and defense against common API vulnerabilities (IDOR, mass assignment, broken authorization).

## Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core 8 (Web API) |
| ORM | Entity Framework Core 8 |
| Database | Microsoft SQL Server |
| Authentication | JWT Bearer tokens, Google OAuth 2.0 (ID token validation) |
| Password hashing | BCrypt.Net |
| Object mapping | Mapperly (compile-time mapper) |
| API documentation | Swagger / OpenAPI (Swashbuckle) |
| Hosting | Windows hosting (Plesk, IIS) via ASP.NET Core Module |
| DNS / SSL | Cloudflare DNS, Let's Encrypt |

## Architecture

The solution follows a layered architecture with clear separation of concerns:

```
E-Commerce-API/
├── Core/              # Entities, DTOs, enums, interfaces, Mapperly mappers
├── DataAccess/         # EF Core DbContext, migrations, generic repository, unit of work
├── Business/            # Service layer — business logic, validation, orchestration
└── E-Commerce-API/   # API layer — controllers, Program.cs, configuration
```

- **Core** has no dependencies on other layers — it defines contracts (`IUserService`, `IRepository<T>`, etc.) and data shapes (DTOs, entities).
- **DataAccess** implements persistence: `ApiContext` (EF Core `DbContext`), a generic `Repository<T>`, and a `UnitOfWork` that coordinates repositories and `SaveChanges`.
- **Business** implements the services that controllers call — registration, login, Google sign-in, cart/order logic, authorization-sensitive queries.
- **E-Commerce-API** exposes everything over HTTP: controllers, JWT configuration, Swagger, CORS, dependency injection wiring.

This separation means the business logic and data access are fully testable independent of the web framework, and the database provider could be swapped without touching the service layer.

## Features

### Authentication & Accounts
- Register / login with email + password (BCrypt-hashed passwords)
- **Sign in with Google** — server-side ID token validation (`Google.Apis.Auth`), automatic account creation or linking by verified email
- JWT access tokens with configurable issuer, audience, and expiration
- Self-service profile view/update and account deletion (token-derived identity — no ID spoofing possible)

### Catalog & Shopping
- Product and category browsing (public)
- Admin-only product/category management
- Per-user shopping cart with items
- Order placement with shipping/billing addresses and payment records

### Authorization Model
| Role | Capabilities |
|---|---|
| **Anonymous** | Browse products and categories, register, log in |
| **Customer** | Manage own profile, cart, addresses, and orders |
| **Admin** | Full catalog management, view all users/orders |

## Security

Security was treated as a first-class concern throughout development, not an afterthought:

- **No IDOR (Insecure Direct Object Reference):** every "my resource" endpoint (profile, cart, orders, addresses) resolves the owner's ID from the **JWT claims**, never from the request body or URL. A user cannot access or modify another user's data by guessing or obtaining their ID.
- **Mass assignment prevention:** update DTOs expose only the fields a user is allowed to change (e.g. `UserUpdateDto` has no `Id`, `Email`, or `Role` field) — a client cannot promote themselves to Admin or hijack another account via a crafted request body.
- **Role-based restrictions:** destructive and administrative actions (`GetAll`, delete-by-id, catalog writes) require `[Authorize(Roles = "Admin")]`.
- **Password security:** passwords are hashed with BCrypt; Google-only accounts store no password hash at all.
- **Google token validation:** ID tokens are validated server-side against Google's public keys and a pinned `Audience` (Client ID) — the API never trusts a client-asserted identity.
- **Duplicate-safe uniqueness:** email and Google ID uniqueness are enforced both in application logic (pre-check) and at the database level (unique indexes), closing the race-condition window between concurrent requests.
- **Input validation:** DTOs use data annotations (`[Required]`, `[MaxLength]`, `[EmailAddress]`, `[EnumDataType]`) so malformed input is rejected with `400` before it reaches business logic.
- **Least-information error responses:** failed logins return a generic message regardless of whether the email exists or the password is wrong, avoiding user enumeration.

## Database Schema

Core entities and relationships:

- **User** → has many **Address**, **Order**; has one **Cart**
- **Cart** → has many **CartItem** → references **Product**
- **Order** → has many **OrderItem**; has one **Payment**; references shipping/billing **Address**
- **Product** → belongs to **Category**

Schema is managed entirely through EF Core Migrations (see `DataAccess/Migrations`).

## Getting Started

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- SQL Server (local, LocalDB, or remote)
- A Google OAuth Client ID (only required for Google sign-in)

### Setup

```bash
git clone https://github.com/<your-username>/E-Commerce-API.git
cd E-Commerce-API
```

Configure your connection string and JWT settings (see [Configuration](#configuration)), then apply migrations:

```bash
dotnet restore
dotnet ef database update --project DataAccess --startup-project E-Commerce-API
```

Run the API:

```bash
dotnet run --project E-Commerce-API
```

Swagger UI will be available at `https://localhost:<port>/swagger`.

## Configuration

Sensitive settings are **not** committed to the repository. Configure them via `appsettings.Development.json` (local) or environment variables / `appsettings.Production.json` (server):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=...;Database=...;User Id=...;Password=...;TrustServerCertificate=True;"
  },
  "JwtSettings": {
    "Key": "<a long, random secret, 32+ characters>",
    "Issuer": "your-issuer",
    "Audience": "your-audience"
  },
  "Google": {
    "ClientId": "xxxx.apps.googleusercontent.com"
  }
}
```

## API Endpoints

A non-exhaustive overview — see the live Swagger UI for the full, interactive list.

| Method | Endpoint | Auth | Description |
|---|---|---|---|
| POST | `/api/User/Register` | Public | Register a new customer account |
| POST | `/api/User/Login` | Public | Log in with email/password, returns JWT |
| POST | `/api/User/google-login` | Public | Sign in / register with a Google ID token |
| GET | `/api/User/profile` | Authenticated | Get the current user's profile |
| PUT | `/api/User/Update` | Authenticated | Update the current user's profile |
| DELETE | `/api/User/Delete` | Authenticated | Delete the current user's account |
| GET | `/api/User/GetAll` | Admin | List all users |
| DELETE | `/api/User/Delete/{id}` | Admin | Delete any user by ID |
| GET | `/api/Product` | Public | Browse products |
| POST | `/api/Product` | Admin | Create a product |
| GET | `/api/Cart/GetById/{id}` | Authenticated (owner) | View own cart |
| DELETE | `/api/Cart/Delete/{id}` | Authenticated (owner) | Clear own cart |

Try it live: **[https://ecommerceapi.polatturkdev.com/swagger](https://ecommerceapi.polatturkdev.com/swagger)**

> A quick way to explore: `Register` → `Login` → copy the returned token into the **Authorize** button → call any protected endpoint.

## Deployment

- **Hosting:** Windows hosting (Plesk) running the ASP.NET Core Module in-process on IIS
- **Database:** SQL Server 2022, hosted alongside the application
- **DNS:** Managed via Cloudflare (`ecommerceapi.polatturkdev.com`)
- **SSL/TLS:** Let's Encrypt, auto-renewing certificate
- **Secrets:** Kept out of source control — populated directly on the server via `appsettings.Production.json`

## Roadmap

- [ ] Refresh tokens (currently access-token-only, ~1 hour expiry)
- [ ] CI/CD pipeline (GitHub Actions → automated build & deploy)
- [ ] Soft delete for users/orders (preserve order history on account deletion)
- [ ] Rate limiting on public endpoints
- [ ] Structured logging (Serilog) and centralized exception handling
- [ ] Seller role for multi-vendor support
- [ ] Automated integration tests

---

**Author:** Polat Türk
