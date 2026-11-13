# AkkWebService — C# Backend API

A RESTful API built with ASP.NET Core 9, Entity Framework Core, and SQL Server. Serves as the backend for the "AK's Friendly Forest of Chaos" website.

## Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- SQL Server instance with the `akk_kercheval` database created (see `akk_kercheval CookieCutters schema v2.sql` in this folder)

## Running Locally

```bash
cd AkkWebService
dotnet run
```

The API starts on **http://localhost:5185** by default.

## Configuration

Connection string and auth settings are in `appsettings.json`:

- `ConnectionStrings.DefaultConnection` — SQL Server connection string
- `Jwt.Key` — signing key for JWT tokens
- `Jwt.ExpirationMinutes` — token lifetime (default: 480 minutes / 8 hours)
- `AdminUser.Username` — admin login username
- `AdminUser.PasswordHash` — BCrypt hash of the admin password

## API Endpoints

Reads (GET) are public. Writes (POST/PUT/DELETE) require a Bearer token. The full list with
request bodies is in `akk api end points.txt` in the parent folder.

| Area | Routes |
|------|--------|
| Cookie cutters | `/api/cookiecutters`, `/api/cookiecutters/{id}`, `/api/cookiecutters/search`, `PUT /api/cookiecutters/{id}/tags` |
| Materials | `/api/materials`, `/api/materials/{id}` |
| Totes | `/api/totes`, `/api/totes/{id}` |
| Sets | `/api/sets`, `/api/sets/{id}` (detail includes its cutters in set order) |
| Tags | `/api/tags`, `/api/tags/{id}` (`?category=Occasion\|Subject\|Style`) |
| Duplicates | `/api/duplicates`, `POST /api/duplicates`, `DELETE /api/duplicates/{idA}/{idB}` |

### Searching cookie cutters

`GET /api/cookiecutters/search` takes any combination of these filters (all must match):

| Parameter | Meaning |
|-----------|---------|
| `name` | Partial match on name |
| `q` | Free text across name, brand, color, comments, tag names and tag synonyms |
| `tag` (repeatable) | Tag name or synonym, e.g. `tag=Christmas&tag=tree` |
| `tagId` (repeatable) | Tag id |
| `minSize`, `maxSize` | Longer of length/width, in inches |
| `materialId`, `color`, `hasImprint`, `toteId`, `setId` | Exact match |
| `hasDuplicates` | `true` = only cutters in a duplicate pair, `false` = only those not in one |
| `page`, `pageSize` | Optional paging (max page size 500) |

The total number of matches is returned in the `X-Total-Count` response header.

### Authentication

| Method | Route | Description |
|--------|-------|-------------|
| POST | `/api/auth/login` | Login with username/password, returns JWT |

**Login request:**
```json
{
  "username": "akk",
  "password": "your-password"
}
```

**Login response:**
```json
{
  "token": "eyJhbG...",
  "expiresAt": "2026-07-28T11:04:53Z"
}
```

Use the token in subsequent requests:
```
Authorization: Bearer eyJhbG...
```

## Project Structure

```
AkkWebService/
├── Controllers/          — API endpoints (like Spring @RestController)
│   ├── AuthController.cs
│   └── CookieCuttersController.cs
├── Configuration/        — Settings classes bound from appsettings.json
│   ├── AdminUserSettings.cs
│   └── JwtSettings.cs
├── Data/
│   └── AkkDbContext.cs   — EF Core DbContext (like JPA configuration)
├── DTOs/                 — Request/response objects
│   ├── CookieCutterDto.cs
│   ├── CreateCookieCutterDto.cs
│   ├── UpdateCookieCutterDto.cs
│   ├── LoginRequestDto.cs
│   └── LoginResponseDto.cs
├── Models/
│   └── CookieCutter.cs   — Entity class (like JPA @Entity)
├── Services/             — Business logic (like Spring @Service)
│   ├── ICookieCutterService.cs
│   └── CookieCutterService.cs
├── Program.cs            — App startup and DI configuration
├── appsettings.json      — Configuration (like application.yaml)
└── AkkWebService.csproj  — Project file (like pom.xml)
```

## Technology Stack

- ASP.NET Core 9 Web API (controllers)
- Entity Framework Core 9 (SQL Server provider)
- JWT Bearer authentication
- BCrypt password hashing
- CORS configured for React frontend (localhost:3000, localhost:5173)
