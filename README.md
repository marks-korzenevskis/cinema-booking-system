# Cinema Experience – Cinema Booking System

A web application for browsing movies, choosing seats on an interactive seat map and buying cinema tickets online, with an admin panel for managing the cinema.

> **Status: v1.0.0 – first version (course MVP).** All core features work; see [Known limitations and roadmap](#known-limitations-and-roadmap).

Built as the final project of the course _Web programmēšana_ (ASP.NET Core MVC + Entity Framework Core, Code First) and continued as a personal portfolio project.

![Home page](docs/screenshots/home.png)

## Features

**For customers**

- Movie catalog with search, genre / age rating / release year / availability filters, sorting and paging.
- Showtimes page (screenings by day) and movie details with upcoming screenings.
- Interactive seat map loaded from the database (Standard / VIP seats, unavailable seats, your own held seats).
- Cart = your active seat holds: seats are held for **10 minutes** (max 10 seats per screening), can be removed one by one or all at once.
- Checkout with **simulated payment** (success / failure; no real card data is ever handled).
- Order history in the profile, order details, **cancellation** up to 2 hours before the screening.
- **PDF tickets with QR codes** (one A5 page per ticket), downloadable only by the order owner.
- Registration and login (ASP.NET Core Identity), public About / Contact / Privacy pages.

**For administrators**

- Dashboard with revenue chart, top movies, upcoming screenings and key numbers (paid orders only).
- CRUD for Movies (with genres and poster), Genres, Cinema Halls, Seats (single seat or generated layout) and Screenings (with scheduling conflict check).
- Orders (search, status/date filters, sorting, cancel), Payments, Seat holds (release, clean expired) and Users (change role, deactivate / activate).

**Safety against double booking**: checked on the server and enforced by the database (see [Key design decisions](#key-design-decisions)).

## Screenshots

| Movie catalog                            | Seat selection                                         |
| ---------------------------------------- | ------------------------------------------------------ |
| ![Catalog](docs/screenshots/catalog.png) | ![Seat selection](docs/screenshots/seat-selection.png) |

| Cart                               | Order confirmation                                             |
| ---------------------------------- | -------------------------------------------------------------- |
| ![Cart](docs/screenshots/cart.png) | ![Order confirmation](docs/screenshots/order-confirmation.png) |

| Admin dashboard                                    | Admin orders with filters                          |
| -------------------------------------------------- | -------------------------------------------------- |
| ![Dashboard](docs/screenshots/admin-dashboard.png) | ![Admin orders](docs/screenshots/admin-orders.png) |

## Tech stack

| Area        | Technology                                                           |
| ----------- | -------------------------------------------------------------------- |
| Framework   | ASP.NET Core MVC, .NET 10                                            |
| Data access | Entity Framework Core 10 (Code First, migrations), Npgsql provider   |
| Database    | PostgreSQL                                                           |
| Auth        | ASP.NET Core Identity (roles: `Admin`, `Customer`)                   |
| UI          | Bootstrap 5 (dark violet theme), Bootstrap Icons, vanilla JavaScript |
| PDF / QR    | QuestPDF (Community license), QRCoder                                |
| Charts      | Chart.js (CDN, dashboard only)                                       |

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [PostgreSQL](https://www.postgresql.org/download/) (running locally)
- EF Core CLI tools: `dotnet tool install --global dotnet-ef`

### 1. Clone

```bash
git clone https://github.com/marks-korzenevskis/cinema-booking-system.git
cd cinema-booking-system/CinemaBookingSystem
```

### 2. Configure secrets

Secrets are **not** stored in the repository. Use [user-secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets) (replace the placeholders with your own values):

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=CinemaBookingSystem;Username=postgres;Password=<your_postgres_password>"
dotnet user-secrets set "AdminAccount:Email" "<admin e-mail>"
dotnet user-secrets set "AdminAccount:Password" "<strong admin password>"
dotnet user-secrets set "AdminAccount:FirstName" "System"
dotnet user-secrets set "AdminAccount:LastName" "Administrator"
```

The admin account is created automatically on startup from the `AdminAccount` values (together with the `Admin` and `Customer` roles).

### 3. Create the database

```bash
dotnet ef database update
```

Alternative: in `Program.cs` uncomment the optional `MigrateAsync()` block so migrations are applied automatically on startup in Development.

### 4. Run

```bash
dotnet run
```

Open <http://localhost:5056> (or <https://localhost:7296>).

## Demo data and accounts

An empty database has no movies. To fill it with demo content, uncomment the optional `DemoDataSeeder.SeedAsync(...)` block in `Program.cs` (Development only) and run the app once. The seeder does nothing if the catalog tables are not empty. It creates:

- 12 genres, 20 fictional movies with AI-generated posters (`wwwroot/images/posters`), 3 halls with different layouts (up to 12 × 10 seats, VIP rows),
- about 100 screenings (past and upcoming),
- 5 demo customers and about 100 orders with mixed statuses (Paid / Cancelled / Failed).

| Role     | E-mail                                                                                                                                     | Password                                     |
| -------- | ------------------------------------------------------------------------------------------------------------------------------------------ | -------------------------------------------- |
| Admin    | the value you set in `AdminAccount:Email`                                                                                                  | the value you set in `AdminAccount:Password` |
| Customer | `anna.berzina@example.com`, `janis.ozols@example.com`, `marta.kalnina@example.com`, `peter.smith@example.com`, `laura.jansone@example.com` | `Customer123!`                               |

The demo customers are fictional and exist only for demonstration. Demo data is meant for local development only.

## Resetting the database

Stop the running app first (a running app locks files and the database), then:

```bash
dotnet ef database drop -f
dotnet ef database update
dotnet run
```

## Project structure

```
CinemaBookingSystem/
├── Areas/Admin/          # Admin panel: Controllers, Views
├── Controllers/          # Customer-facing controllers
├── Data/                 # DbContext, Migrations, DbInitializer, DemoDataSeeder
├── Models/Entities/      # EF Core entities and enums
├── Services/             # Business logic (holds, checkout, orders, PDF tickets, background services)
├── ViewModels/           # View models per feature
├── Views/                # Razor views for customers
└── wwwroot/              # CSS, JS, images (posters)
```

Business rules that span several tables (seat holds, checkout, cancellation, tickets) live in plain service classes; simple CRUD stays in controllers.

## Database

```mermaid
erDiagram
    ApplicationUser ||--o{ Order : places
    ApplicationUser ||--o{ SeatHold : holds
    Movie }o--o{ Genre : "has (GenreMovie)"
    Movie ||--o{ Screening : "is shown in"
    CinemaHall ||--o{ Screening : hosts
    CinemaHall ||--o{ Seat : contains
    Screening ||--o{ SeatHold : ""
    Screening ||--o{ OrderItem : ""
    Seat ||--o{ SeatHold : ""
    Seat ||--o{ OrderItem : ""
    Order ||--o{ OrderItem : contains
    Order ||--o{ Payment : "paid by"
```

Project tables: Movies, Genres (+ join table), CinemaHalls, Seats, Screenings, Orders, OrderItems, SeatHolds, Payments – plus the ASP.NET Core Identity tables.

## Key design decisions

- **Double-booking protection (server + database).** Checkout re-validates holds, availability and prices inside a transaction. Sold seats are `OrderItem` rows with `IsActive = true`, and a partial unique index on `(ScreeningId, SeatId) WHERE IsActive` makes it impossible for the database to store two active tickets for the same seat. Cancelled and failed orders keep their history but are inactive, so seats become available again.
- **No Cart table.** The cart is simply the user's active `SeatHolds` (10-minute expiry). Expired holds are deleted before new ones are created and by a background cleanup service.
- **Times** are stored in UTC and displayed in the Europe/Riga time zone. Culture is pinned to `en-IE`, so dates, numbers and currency look the same on every machine.
- **Cancellation:** only `Paid` → `Cancelled`. Customers can cancel up to 2 hours before the earliest screening in the order, admins at any time. History is kept; no real refund is performed (payment is simulated).
- **Users are deactivated, not deleted** (Identity lockout + security stamp), so order history is preserved. Admins cannot change or deactivate their own account.

## Known limitations and roadmap

Deliberate gaps in v1.0.0:

- No delete for orders, order items, payments and users (history is kept on purpose).
- Search / filter / sorting exists for Admin Orders, Movies and Screenings, but not yet for the other admin tables; admin lists have no paging.
- Seat availability refreshes on page load, not live.

Ideas for later: live seat updates (AJAX / SignalR), cart countdown timer, user statistics on the dashboard, unit and integration tests, deployment.

## Libraries and licenses

This project's own code is released under the MIT license. Third-party libraries keep their own licenses; they are referenced as NuGet packages / CDN and are not part of this license.

| Library                              | Use               | License                                                                                                                                                                                  |
| ------------------------------------ | ----------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| ASP.NET Core, EF Core, Identity      | framework         | MIT                                                                                                                                                                                      |
| Npgsql EF Core provider              | PostgreSQL access | PostgreSQL License                                                                                                                                                                       |
| QuestPDF                             | PDF tickets       | QuestPDF Community License (free for individuals, students, non-profits, open source and small businesses; check the [license](https://www.questpdf.com/license/) before commercial use) |
| QRCoder                              | QR codes          | MIT                                                                                                                                                                                      |
| Bootstrap, jQuery, jQuery Validation | UI                | MIT                                                                                                                                                                                      |
| Chart.js                             | dashboard charts  | MIT                                                                                                                                                                                      |

Demo movies, descriptions, contact details and customers are fictional. Movie posters are AI-generated for demonstration purposes.

## License

MIT © 2026 Marks Koržeņevskis – see [LICENSE](LICENSE).
