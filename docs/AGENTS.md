# AGENTS.md

> This file is for AI coding agents and new developers working in this repository. Read it first, then read the [ERD](erd.png) and the relevant module document.
> This file describes **conventions**, not the current state. If code and docs disagree, confirm the intent, then fix whichever one is wrong.

**Project:** Honkai Star food — a food-ordering website for Kuala Lumpur, Malaysia.
**Shape:** A monolithic ASP.NET Core MVC app with server-rendered Razor views, EF Core, and SQL Server.

---

## 0. Before you start

1. Read this file, the [ERD](erd.png), and the relevant `Module-*.md`.
2. Run `git status` and `git branch --show-current`. Confirm the current branch and uncommitted changes; **never revert or overwrite someone else's uncommitted work**.
3. Touch only files relevant to the task and keep diffs minimal. Do not reformat entire files or perform mass renames as a side effect.
4. For database schema, shared styles, or routing changes, explain the plan before making changes.
5. Before finishing, run `dotnet build mini-project.slnx` at least once and state whether you verified the pages.

---

## 1. Project overview

| Item | Details |
| --- | --- |
| Business | Food ordering: menu, cart, checkout, payment/billing, delivery addresses, Google Maps delivery tracking, order reviews |
| Brand | Honkai Star food — kitchen on Jalan Ampang, delivering across Kuala Lumpur |
| Audience | Local customers in Kuala Lumpur; later delivery drivers and admins |
| Current stage | Layout and design system are in place; the public home page is implemented; business modules are implemented and in UI polish |
| Authentication | Not implemented yet (`USER`, `OTP_VERIFICATION` are planned in the ERD) |
| Payments | Implemented: cash on delivery (admin updates order status) and card via Stripe Checkout; see [Module-payment.md](Module-payment.md) |

Existing module docs:

- [Module-delivery.md](Module-delivery.md): delivery address management and real-time delivery tracking.
- [Module-payment.md](Module-payment.md): cart checkout, amount calculation, and the payment flow.
- [ui/](ui/): visual references for navigation and footer; [preview-layout.png](preview-layout.png) shows the full-page preview.

---

## 2. Tech stack

| Layer | Technology |
| --- | --- |
| Runtime | .NET 10 (`net10.0`), ASP.NET Core MVC |
| Views | Razor (`.cshtml`), `_Layout` + partials + sections |
| Data | EF Core 10, SQL Server / LocalDB, Code First + Migrations |
| Styles | Plain CSS, `@layer` cascade layers + CSS variables + BEM, no preprocessor, no build step |
| Scripts | Vanilla JavaScript + local jQuery; Google Maps JavaScript API |
| Fonts/assets | Local Inter (`woff2`), images under `wwwroot/images` |
| Tooling | `dotnet-ef`, Visual Studio / VS Code |

Do not introduce Bootstrap, Tailwind, React, Vue, TypeScript, Sass, or similar systems unless the user explicitly asks. Confirm necessity before adding NuGet or npm packages.

---

## 3. Quick start

Prerequisites: .NET 10 SDK (or newer), SQL Server LocalDB, and the EF Core CLI.

```powershell
# Install the EF tool (match the EF Core package version)
dotnet tool install --global dotnet-ef --version 10.0.14

# Restore / build
dotnet restore mini-project.slnx
dotnet build mini-project.slnx

# Run (HTTP, http://localhost:5200)
dotnet run --project mini-project --launch-profile http
```

The HTTPS profile uses `https://localhost:7045` and `http://localhost:5200`.

### Fake data for local development

```powershell
# Fill every business table with fake data
dotnet run --project mini-project -- --seed --reset
```

`--seed` runs `DataSeeder` (Bogus) against the local SQLite database and prints a per-table row count plus a demo customer e-mail. `--reset` clears the seeded business tables first; omit it on an empty database. Add `--random-seed 12345` to repeat the generated names and order mix (timestamps are relative to the run). Seeded customers use the password `Seed@12345`; the single administrator is `admin@honkai.food.local` / `admin@1234` and is also created automatically on normal startup by `AdminAccountInitializer`. Stop any running instance of the app before seeding, because SQLite needs exclusive access to switch journal modes. Apart from the built-in administrator, normal application startup never inserts business data.

Database connection (`appsettings.json`):

```text
Server=(localdb)\mssqllocaldb;Database=Db;Trusted_Connection=True;MultipleActiveResultSets=true;
```

Front-end assets are served directly from `wwwroot`; there is no `npm install` or `npm run build`.

---

## 4. Architecture and responsibilities

```text
Browser
   │  HTTP
   ▼
Controller ──► Service (optional, once logic grows) ──► EF Core DbContext (DB) ──► SQL Server
   │                              │
   └────────── ViewModel ◄────────┘
                  │
                  ▼
             Razor View
```

Core boundaries:

1. **Controller** receives requests, validates `ModelState`, calls the data layer/service, and selects a view. No SQL, no HTML string building.
2. **View** receives a **ViewModel** only and must never bind directly to an EF entity.
3. **Entity** describes database tables and relationships only. It must not carry page logic and must never appear in a View or ViewModel.
4. **ViewModel** is the data contract for a page. It is not persisted and is not part of EF mapping. It must not contain a `DbContext`, services, or navigation properties.
5. The controller must actually pass data to the view: `return View(vm);`. Do not build a VM and then call `return View();`.
6. For list queries, project into VMs (`Select(...)`) or map manually instead of leaking a whole entity graph out of the data layer.
7. Use `AsNoTracking()` for read queries and an explicit `SaveChangesAsync()` for writes.
8. When business logic grows, add a `Services/` layer (interface + implementation) and register it in `Program.cs` for DI. Do not let controllers accumulate long workflows.

---

## 5. File structure

```text
mini-project.slnx
README.md
docs/                          # ERD, module docs, UI references, AGENTS.md
mini-project/                  # the only web project
├─ Controllers/                # MVC controllers
├─ Models/                     # database entities + DbContext (see 5.1)
├─ ViewModels/                 # view models (see 5.2)
├─ Data/                       # development-only fake-data seeding (Bogus)
├─ Views/
│  ├─ Home/                    # views for HomeController
│  ├─ Testing/                 # test pages (maps)
│  └─ Shared/                  # _Layout, _Navigation, _Footer
├─ Migrations/                 # EF Core migrations (generated; do not edit the snapshot by hand)
├─ Properties/                 # launchSettings.json
├─ wwwroot/
│  ├─ css/
│  │  ├─ settings/             # design tokens (colors, spacing, radius, fonts, containers)
│  │  ├─ base/                 # reset, fonts, base typography
│  │  ├─ layout/               # page shell, navigation, footer
│  │  ├─ components/           # reusable components (buttons, avatars, etc.)
│  │  └─ pages/                # page-specific styles
│  ├─ js/                      # site scripts (app.js)
│  ├─ jsLib/                   # third-party libraries (jquery.min.js)
│  ├─ images/                  # logo, user avatar, etc.
│  └─ fonts/                   # local fonts
├─ Program.cs                  # DI, DbContext, middleware, routing
├─ appsettings.json            # connection string, Google Maps key placeholder
└─ mini-project.csproj         # net10.0, Nullable + ImplicitUsings
```

### 5.1 `Models/` — database entities

**Only** EF Core entities and the `DbContext` belong here. One entity per table, with the file name matching the class name.

```text
Models/
├─ DB.cs                       # DbContext: DbSet list only (mapping lives on the entities)
├─ SampleEntity.cs             # early sample; delete once real entities exist
├─ AppUser.cs                  # implemented: AppUsers (ERD USER; class is AppUser, not User)
├─ Address.cs                  # implemented: ADDRESS
├─ OtpVerification.cs          # implemented: OTP_VERIFICATION
├─ Category.cs                 # implemented: CATEGORY
├─ Product.cs                  # implemented: PRODUCT
├─ Cart.cs                     # implemented: CART
├─ CartItem.cs                 # implemented: CART_ITEM
├─ Order.cs                    # implemented: ORDERS
├─ OrderItem.cs                # implemented: ORDER_ITEM
├─ Payment.cs                  # implemented: PAYMENT
├─ Driver.cs                   # implemented: DRIVER
├─ Delivery.cs                 # implemented: DELIVERY
├─ TrackingLocation.cs         # implemented: TRACKING_LOCATION
└─ Review.cs                   # implemented: REVIEW
```

ERD mapping:

| Entity | ERD table | Key fields |
| --- | --- | --- |
| `AppUser` | `USER` (table `AppUsers`) | name, email, password hash, role, created_at |
| `Address` | `ADDRESS` | user_id, recipient_name, phone, address_line, city, postcode, state, latitude, longitude, is_default |
| `OtpVerification` | `OTP_VERIFICATION` | user_id, otp_code, expiry_time, is_verified |
| `Category` | `CATEGORY` | category_name, description |
| `Product` | `PRODUCT` | category_id, product_name, description, price, stock_quantity, low_stock_threshold, product_image, availability |
| `Cart` | `CART` | user_id, created_at, updated_at |
| `CartItem` | `CART_ITEM` | cart_id, product_id, quantity, subtotal |
| `Order` | `ORDERS` | user_id, address_id, order_date, total_amount, order_status |
| `OrderItem` | `ORDER_ITEM` | order_id, product_id, quantity, unit_price, subtotal |
| `Payment` | `PAYMENT` | order_id, payment_method, amount, payment_status, payment_date, transaction_id |
| `Driver` | `DRIVER` | driver_name, phone, vehicle_number |
| `Delivery` | `DELIVERY` | order_id, driver_id, delivery_status, pickup_time, delivered_time |
| `TrackingLocation` | `TRACKING_LOCATION` | delivery_id, latitude, longitude, recorded_at |
| `Review` | `REVIEW` | user_id, product_id, order_id, rating, comment, review_date |

Entity rules:

1. Namespace is always `mini_project.Models`. Use singular PascalCase class names; table and column names follow the ERD.
2. One entity per file, exactly one `public class`. Never put multiple entities in `DB.cs`.
3. Every entity needs a matching `DbSet` in `DB.cs` and a new migration.
4. Keep the entity self-describing. Table/column names, keys, lengths, precision, indexes, and delete behavior are data annotations on the entity (`[Table]`, `[Column]`, `[MaxLength]`, `[Precision]`, `[Index]`, `[DeleteBehavior]`), and relationships are expressed with navigation properties. `DB.cs` holds the `DbSet`s only; do not pile relationship configuration into `OnModelCreating`.
   - `[Precision]` and `[DeleteBehavior]` are in `Microsoft.EntityFrameworkCore`; `[Index]` needs an alias (`using IndexAttribute = System.ComponentModel.DataAnnotations.Schema.IndexAttribute;`) because it collides with `System.Index`.
   - `[DeleteBehavior]` goes on the *dependent* navigation only. Required FKs cascade by default, so restate `DeleteBehavior.Restrict` wherever deleting the principal must not take history rows (orders, deliveries).
5. Use `decimal` for money. Store timestamps in UTC and convert to `Asia/Kuala_Lumpur` for display.
6. Entities contain data and navigation properties only. Do not inject services, query the database, or implement business workflows in an entity.
7. Renaming an entity property can rename a column. Update the mapping and migration together, and do not create unrelated schema churn just to normalize names.
8. Never return entities from controllers or use an entity as a view's `@model`.

### 5.2 `ViewModels/` — view models

**Only** page and form view models belong here. **Exactly one `public` VM class per file**, and the file name must match the class name. This is a hard rule so both humans and agents can find things quickly.

```text
ViewModels/
├─ SampleVM.cs                 # early sample; can be deleted
├─ HomeIndexVM.cs              # home page data
├─ MenuVM.cs                   # menu list / category filter
├─ ProductDetailVM.cs          # product detail
├─ CartVM.cs                   # shopping cart
├─ CheckoutVM.cs               # checkout page (address, payment method, totals)
├─ AddressListVM.cs            # address list
├─ AddressFormVM.cs            # create/edit address form
├─ OrderHistoryVM.cs           # my orders
├─ OrderDetailVM.cs            # order detail
├─ DeliveryTrackingVM.cs       # delivery tracking map + status
├─ ReviewFormVM.cs             # review submission
└─ LoginVM.cs / RegisterVM.cs  # login/register (planned)
```

VM rules:

1. Namespace is always `mini_project.ViewModels`. All class names end with `VM`.
2. Include only the fields the page actually needs. Do not copy an entire entity.
3. Do not reference entity types, EF navigation properties, `DbContext`, or services.
4. Form VMs use DataAnnotations for user-input validation: `[Required]`, `[StringLength]`, `[Range]`, `[EmailAddress]`, `[Compare]`, etc. The controller must check `ModelState.IsValid`.
5. Prefer `IReadOnlyList<...>` or dedicated option VMs for dropdown options and category lists. **Do not pass business data through `ViewBag`.** `ViewBag` is only for lightweight flags such as the page title.
6. If display and submit shapes differ significantly, split into `XxxVM` (display) and `XxxFormVM` (form). Still one class per file.
7. Complex areas may use subdirectories under `ViewModels/`, but flat is the default. Subdirectories do not change the namespace.
8. Use PascalCase properties (`Name`, `TotalAmount`). The lowercase properties on `SampleVM`/`SampleEntity` are legacy sample code; do not copy that style in new code.

### 5.3 Responsibilities of other directories

| Path | Belongs here | Does not belong here |
| --- | --- | --- |
| `Controllers/` | Route entry points, parameter validation, data-layer calls, returning views | SQL, complex business logic, HTML |
| `Data/` | Development seeders and one-off data tooling | Runtime request handling or business logic |
| `Views/{Controller}/` | Razor views matching the controller | Database queries, `new DbContext` |
| `Views/Shared/` | Layout, navigation, footer, shared partials | Page-specific business content |
| `Migrations/` | EF-generated migrations and snapshot | Hand-edited migration logic |
| `wwwroot/css/settings/` | Design tokens | Component-specific styles |
| `wwwroot/css/pages/` | Single-page styles | Cross-page components (use `components/`) |
| `wwwroot/js/app.js` | Site-wide scripts | Large inline page scripts |
| `docs/` | ERD, module docs, design references | Build output, secrets |

---

## 6. C# / backend conventions

- Use file-scoped namespaces (`namespace mini_project.Models;`).
- `Nullable` and `ImplicitUsings` are enabled. `Program.cs` globally imports `mini_project.Models` and `mini_project.ViewModels`, so controllers do not need those usings again.
- One type per file. PascalCase for classes, methods, and properties; camelCase for locals; `_camelCase` for private fields; `Async` suffix for async methods; `I` prefix for interfaces.
- Use primary constructors when they fit (existing `DB` and `TestingController` already do), but never sacrifice readability for cleverness.
- All I/O is async: `ToListAsync()`, `FirstOrDefaultAsync()`, `SaveChangesAsync()`, and pass a `CancellationToken`.
- No `.Result`, `.Wait()`, or `async void` (event handlers excepted).
- POST actions use `[HttpPost]` and `[ValidateAntiForgeryToken]`. On success, `RedirectToAction` (PRG pattern); on failure, return the original view with the input preserved.
- List pages must paginate; do not load an entire table at once.
- Use `decimal` for money, tax, and discounts; avoid `double`/`float`.
- No magic strings or magic numbers. Centralize statuses, roles, categories, etc. as constants or enums.
- Prefer explicit business results over exceptions for normal control flow, and never swallow exceptions.

---

## 7. Front-end conventions

### CSS

- The layer order is fixed (`settings/_variables.css`):

  ```css
  @layer vendor, settings, base, layout, components, pages, utilities;
  ```

- Every new stylesheet must declare its layer, e.g. `@layer components { ... }`. Do not write unlayered global selectors.
- File placement: tokens → `settings/`; reset/fonts/base tags → `base/`; page shell/navigation/footer → `layout/`; reusable UI → `components/`; single-page styles → `pages/`.
- Use BEM: `.block`, `.block__element`, `.block__element--modifier`. Existing `.app-nav__link--active`, `.btn--primary`, and `.avatar--lg` are examples.
- Colors, spacing, radii, fonts, and container widths must come from `var(--token)`. Raw values are allowed only in `settings/_variables.css`.
- Load page styles through that view's `@section head { <link ... /> }` (or register them in `_Layout` deliberately). Do not add every page stylesheet to the layout unconditionally.
- Do not add utility frameworks, reorder unrelated CSS, or delete classes other people are using.
- Check at least 360px, 768px, and 1280px widths; prefer the existing breakpoints and `container` / `container-wide`.

### JavaScript / Razor

- Site-wide scripts go in `wwwroot/js/app.js`; page-specific scripts go in `@section foot { ... }` or a separate file.
- Give project-owned static assets `asp-append-version="true"`.
- Reuse files already in `wwwroot/jsLib` before adding a new CDN dependency.
- Layout conventions:
  - `_ViewStart.cshtml` sets `Layout = "_Layout"`.
  - Set the title with `ViewData["Title"]` or `ViewBag.Title`; the layout appends `· Honkai Star food`. Do not repeat the site name.
  - `_Layout` provides the `head` and `foot` sections.
  - Reuse navigation and footer via `<partial name="_Navigation" />` and `<partial name="_Footer" />`.
- Accessibility: keep the skip link, `aria-label`, `alt`, a semantic heading hierarchy, and visible keyboard focus. Use `<button>`/`<a>` for interactive elements, not clickable `div`s.
- UI copy is English. Code comments may be English or Chinese, but keep one language within a file.

---

## 8. Database and migrations

- `DB` is the only `DbContext`, registered with `AddDbContext<DB>`. The connection string is named `DefaultConnection`.
- After adding or changing an entity:

  ```powershell
  dotnet ef migrations add <MigrationName> --project mini-project --startup-project mini-project
  dotnet ef database update --project mini-project --startup-project mini-project
  ```

- Name migrations with a PascalCase verb phrase, e.g. `AddOrderTables` or `AddAddressCoordinates`.
- Commit `Migrations/*.cs` together with `DBModelSnapshot.cs`.
- Do not hand-edit `*.Designer.cs` or `DBModelSnapshot.cs`. Change the entity/configuration and regenerate.
- Do not delete and recreate `Migrations/` just to "fix" a local database; existing migrations are shared history.
- Without user confirmation, do not run `database update`, `drop database`, or any data wipe against a non-local database.
- Use `HasData` for seed data and include it in a migration. Do not silently insert business data on startup in `Program.cs`.
- Exception: `AdminAccountInitializer.EnsureAdminAsync` idempotently creates the single built-in administrator (`admin@honkai.food.local`) after migrations, so a fresh checkout can sign in to `/Admin`. It must never create duplicates or overwrite an existing password.
- Exception for local development: `dotnet run --project mini-project -- --seed` calls `Data/DataSeeder.cs` to generate disposable fake data on demand. It is opt-in and does not replace `HasData` for reference data shipped with a migration.

---

## 9. Configuration and secrets

- Connection string: `ConnectionStrings:DefaultConnection`.
- Google Maps: `Google:ApiKey`. `appsettings.json` currently contains the placeholder `YOUR_API_KEY_HERE`.
- Use user-secrets or environment variables for local development. **Never commit a real key**:

  ```powershell
  dotnet user-secrets init --project mini-project
  dotnet user-secrets set "Google:ApiKey" "<your-key>" --project mini-project
  # or
  $env:Google__ApiKey = "<your-key>"
  ```

- `appsettings.Development.json` is ignored by `.gitignore`. Do not treat it as the only source of shared team configuration.
- Before committing, inspect the diff for connection-string passwords, API keys, personal paths, and artifacts under `.vs/`, `bin/`, or `obj/`.
- `bin/`, `obj/`, and `.vs/` are already ignored. Do not force-add them.

---

## 10. Google Maps test page

- Route: `/Testing/MapTest` (`TestingController.MapTest`).
- The key is read from configuration and passed to the view through `ViewBag`. Never hardcode it in the view.
- The map container needs an explicit height (currently `500px`). Otherwise its height is 0 and the map renders blank.
- Default center: downtown Kuala Lumpur, `lat 3.1390, lng 101.6869`, zoom 14.
- For delivery tracking, fetch coordinates from a backend endpoint and let the front end render markers and routes. Do not put business state into the map script.

---

## 11. Feature workflow

Follow this order so you do not build only UI or only database tables:

1. **Confirm scope.** Read the ERD and the relevant module doc. Identify entities, statuses, pages, and routes.
2. **Data layer.** Add the entity with its annotations and navigation properties → add the `DbSet` in `DB.cs` → create and apply a migration.
3. **ViewModels.** Create a separate VM file for each page/form and add DataAnnotations.
4. **Controller.** Add actions, query/save data, validate `ModelState`, and follow PRG.
5. **View.** Set the title, bind `@model`, and render only VM fields. Provide readable empty, error, and loading states.
6. **Styles.** Put reusable UI in `components/` and page styles in `pages/`. Load them via `@section head`; use tokens only.
7. **Scripts.** Add JS only when interaction requires it. Keep progressive enhancement in mind.
8. **Verify.** `dotnet build` passes; load the page locally; check 360/768/1280 widths; confirm the migration is applied.
9. **Wrap up.** Update affected docs; confirm there are no secrets, build artifacts, or unrelated formatting changes.

Definition of Done:

- [ ] Build completes with 0 errors.
- [ ] The page loads at `http://localhost:5200` with no console errors.
- [ ] The view depends only on a ViewModel; it does not use an entity directly.
- [ ] A new entity has a `DbSet` and a migration.
- [ ] Forms have server-side validation and an antiforgery token.
- [ ] No real secrets or `bin/obj` artifacts are committed.
- [ ] Desktop and mobile layouts work, and the page is keyboard-operable.

---

## 12. Current state and known issues

These are facts about the current codebase, not completed capabilities:

- `Views/Home/Index.cshtml` is the public storefront (hero, category grid, featured dishes, how-it-works and closing call to action). It is bound to `HomeIndexVM` and loads `wwwroot/css/pages/home.css` through its `head` section.
- `HomeController.Index()` queries the available menu: up to four featured dishes (most reviewed first, with per-dish review counts and averages), category counts, the available dish total and the storefront-wide review average. Empty database states fall back to an "empty kitchen" panel.
- Navigation no longer exposes links with no page behind them (`Deals` and `About` were removed). Remaining placeholder links live only in the footer.
- The navigation avatar opens a native `<dialog>` account modal (`wwwroot/js/app.js`) with the signed-in name, e-mail, role, account shortcuts and logout, or login/register prompts for guests. It replaces the old `<details>` dropdown, closes on Escape, backdrop click and the close button, and locks page scroll while open.
- The footer is a compact variant of `docs/ui/footer.png`; the flex page shell plus `min-height: 100dvh` keeps it pinned to the bottom of short pages.
- The navigation is 76px tall (`--nav-height`) with a 44px logo tile, 16px links and a 40px avatar. Shared navigation styles live in `wwwroot/css/layout/_nav.css`; the avatar size is set by `.avatar--nav` in `wwwroot/css/components/_avatar.css`.
- The navigation location pill has explicit empty states: guests see `Set location` and signed-in customers without a saved address see `Add address`, both with the outlined `location-pill--empty` style. Only real selections render `postcode · city`; the component never invents a default address.
- All account views (`Views/Account/`) share `wwwroot/css/pages/account.css`: a split brand panel plus form card, vertically centred in the page shell. Login, register, forgot-password, reset-password and access-denied use the same field, alert and validation classes, with error colours from the `--danger-*` tokens.
- `TestingController` sets `ViewBag.apikey` while the view reads `ViewBag.ApiKey`. Dynamic `ViewBag` lookup is case-insensitive, so it works, but new code should standardize on `ViewBag.ApiKey`.
- `wwwroot/js/app.js` holds the site-wide account-modal script; page-specific behaviour lives in its own file.
- There is no order state machine or test project.
- All ERD entities exist in code (`AppUser`, `Address`, `OtpVerification`, `Category`, `Product`, `Cart`, `CartItem`, `Order`, `OrderItem`, `Payment`, `Driver`, `Delivery`, `TrackingLocation`, `Review`), but no migration covers the business tables yet; the auth tables are the only migrated business tables.
- `AppUser` is mapped by convention to the `AppUsers` table (the ERD calls it `USER`). `Address.UserId`, `Cart.UserId`, `Order.UserId`, and `Review.UserId` are real FKs to `AppUsers`.
- Delete behavior: `ADDRESS`→`AppUsers`, `CART`→`AppUsers`, `PRODUCT`→`CATEGORY`, `CART_ITEM`→`CART`/`PRODUCT`, `ORDER_ITEM`→`ORDERS`, `REVIEW`→`ORDERS`/`PRODUCT`/`AppUsers`, and `ORDERS`→`DELIVERY`→`TRACKING_LOCATION` cascade. `ORDERS`→`AppUsers`/`ADDRESS`, `DELIVERY`→`DRIVER`, `ORDER_ITEM`→`PRODUCT`, and `PAYMENT`→`ORDERS` are `Restrict`, so order, sales, and payment history survive.
- `ORDERS`↔`DELIVERY` is one-to-one; `ORDERS`→`PAYMENT`, `ORDER_ITEM`, and `REVIEW` are one-to-many.
- `OrderController` implements cart checkout: `/Order/Checkout` (GET/POST), `/Order` (delivery dashboard with status timeline and rider details), `/Order/History`, `/Order/Details/{id}`, `/Order/Track/{id}` (animated Google Maps rider route), and `POST /Order/Cancel/{id}`. Checkout needs a saved address and a non-empty cart; in one transaction it creates an order with `OrderItem` snapshots, a `Pending` payment, decrements stock, and deletes the cart. Cash orders start `Confirmed`; card orders start `Pending` until Stripe confirms payment. Totals are always recalculated server-side.
- The rider tracking page uses `Google:ApiKey`, `RestaurantLocation` (`3.215437178919853, 101.72818902077735`), the delivery address coordinates, and `DeliveryStatuses`. Its JavaScript animates the rider as a visual demo only; it does not change order state. The tracking page polls `/Order/TrackingState/{id}` and reloads when the admin changes the assignment or delivery status.
- `DeliveryService` places a delivery when an admin assigns a driver (`POST /Admin/AssignDriver`). Dispatch is manual: the order must be `ReadyForPickup` with no delivery, and the driver must have no active delivery (`Pending`/`Assigned`/`PickedUp`/`InTransit`). The customer dashboard never assigns a rider.
- `CartController` implements `/Cart` and `POST /Cart/Add|UpdateQuantity|Remove|Clear`. A user has at most one cart; quantities are capped by stock, `CART_ITEM.subtotal` is recalculated from the current product price on every change, and the cart row is deleted when its last line goes. The navigation count comes from the `CartBadge` view component.
- `MenuController` serves the public menu at `/Menu` (category chips, escaped search, 12 dishes per page) and `/Menu/Details/{id}`. Dishes with `Availability = false` are delisted from the list, search, category chips/counts and the detail page; sold-out dishes with availability on are still shown but cannot be ordered, low stock is flagged, and only signed-in customers see the add-to-cart form, which posts to `CartController.Add` with a local `returnUrl` back to the current menu page.
- `PaymentController` implements card payments with Stripe Checkout: `POST /Payment/Checkout` (the card button on checkout), `GET /Payment/Success`, `GET /Payment/Cancel`, `POST /Payment/Pay/{id}` (retry), and `POST /Payment/Webhook` (only when `Stripe:WebhookSecret` is configured). Successful card payment marks the `Payment` `Successful` and moves a still-`Pending` order to `Confirmed`. Cash on delivery does not use Stripe; its order starts `Confirmed` and an admin updates the order status after collecting the money. `CheckoutService` is shared by both paths so order creation and totals live in one place. Customers can cancel only `Pending`/`Confirmed` orders, and a card order that has already been paid cannot be cancelled online.
- `AdminController` implements admin order management: `GET /Admin/Orders` (paginated work queue of orders that still need attention; cancelled orders and delivered orders with a successful payment are hidden, while delivered cash orders with pending payment stay visible), `GET /Admin/OrderHistory` (paginated read-only archive of delivered and cancelled orders, filterable by all/delivered/cancelled with per-filter counts) and `POST /Admin/UpdateStatus` (updates order status and, for cash-on-delivery payments, payment status; setting `OutForDelivery` immediately completes the simulated delivery via `CompleteDeliveryAsync`). `POST /Admin/AssignDriver` assigns a manually chosen driver to a `ReadyForPickup` order with no delivery. Both admin order actions answer AJAX requests with JSON and the page refreshes only the work-queue region (`wwwroot/js/admin-orders.js`); without JavaScript they still redirect back to the order card. Manual confirmation is cash-only; card orders are confirmed by Stripe, and card payment status stays read-only for admins. Driver management lives at `GET /Admin/Drivers` (paginated, searchable fleet with active/completed delivery counts), `GET/POST /Admin/DriverEdit/{id?}` (add or edit a driver with server-side validation and a unique phone number, compared by digits only), and `POST /Admin/DeleteDriver` (refused while any delivery references the driver). Menu management lives at `GET /Admin/Menu` (paginated, searchable, category-filtered dish list with menu-wide available/low-stock/sold-out counts), `GET/POST /Admin/MenuItemEdit/{id?}` (add or edit a dish with server-side validation, category choice, price, stock and availability; dish images are uploaded as JPG/PNG/WebP/GIF up to 5 MB, stored under `wwwroot/images/menu`, and replaced/deleted files are cleaned up) and `POST /Admin/DeleteMenuItem` (refused once the dish appears on an order, so sales history is kept; availability is the way to hide it). Category management lives at `GET /Admin/Categories` (paginated, searchable list with dish counts and an empty-category count), `GET/POST /Admin/CategoryEdit/{id?}` (add or rename a category with a unique, case-insensitive name) and `POST /Admin/DeleteCategory` (refused while any dish uses the category). The admin dashboard card links to `/Admin/Menu`, which links to the category pages.
- `AddressController` implements the address book: `/Address` (paginated list, set default, deliver here, delete), `/Address/Edit/{id?}` (create/edit with Google Maps picker, Places search, reverse geocoding and "use my current location"), and `POST /Address/Select` (remembers the navigation picker choice in the `HonkaiDeliveryAddressId` cookie). The navigation pill is rendered by `LocationPillViewComponent` and opens a SweetAlert2 picker from `wwwroot/js/address-book.js`; checkout uses the selected cookie before the marked default. Addresses used by past orders cannot be deleted because `ORDERS -> ADDRESS` is `Restrict`.
- `ReviewController` implements `POST /Review/Create` (only the signed-in customer who received the order can review a dish from it, once per order/product pair) and the menu detail page renders the reviews. Admin review moderation lives at `GET /Admin/Reviews` (paginated, filterable by star rating and searchable across customer, product and comment text, with rating counts and the average rating) and `POST /Admin/DeleteReview` (removes a review from the menu page).

---

## 13. Documentation index

| Document | Purpose |
| --- | --- |
| [erd.png](erd.png) | Single source of truth for tables, fields, and relationships |
| [Module-delivery.md](Module-delivery.md) | Delivery address management and real-time tracking requirements |
| [Module-payment.md](Module-payment.md) | Payment and billing requirements |
| [preview-layout.png](preview-layout.png) | Full-page visual reference for navigation + footer |
| [ui/nav.png](ui/nav.png) | Navigation bar reference |
| [ui/footer.png](ui/footer.png) | Footer reference |

When you change the schema, module scope, or shared style conventions, update this file and the relevant module docs too.
