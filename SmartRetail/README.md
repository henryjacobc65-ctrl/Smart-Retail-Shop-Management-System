# Smart Retail Shop Management System

A full-stack retail management application (POS, inventory, purchases, customers, reports)
built for an **M.Sc. IT** college project.

**Stack:** ASP.NET Core MVC (.NET 10) · C# · Entity Framework Core 10 · SQL Server · Razor ·
Bootstrap 5 · JavaScript · Chart.js · Font Awesome

---

## 1. What was changed (frontend -> full-stack)

The existing UI (layout, sidebar, topbar, colours, cards, tables, POS screen, login page)
was **preserved exactly**. Only the data source changed: every hard-coded/dummy value was
replaced by a real EF Core query against SQL Server.

| Area | Before | Now |
|---|---|---|
| Data source | `Data/DummyData.cs` static lists | SQL Server via `AppDbContext` |
| Login | any email/password accepted | real users, PBKDF2-hashed passwords, cookie auth, Admin/Staff roles |
| Dashboard | hard-coded 1,248 / Rs48,250 / 856 / 18 and fake trends | live `COUNT`/`SUM` queries + real trends |
| Dashboard charts | dummy arrays inside `dashboard.js` | `GET /api/weekly-sales` and `/api/category-sales` |
| Products | static list, dead pagination `href="#"` | DB search + category filter + real server-side pagination |
| Categories | static cards | DB CRUD (add/edit/delete with "in use" protection) |
| Customers | static rows | DB CRUD + purchase stats computed from `Sales` |
| Suppliers | *page did not exist* | full CRUD page (sidebar now links to it) |
| Purchases | *page did not exist* | full workflow: supplier -> products -> qty -> save -> stock increases |
| POS / Billing | frontend totals only | server recalculates every amount from DB prices, saves sale + items, decreases stock |
| Sales | static rows | DB list, filters (invoice/payment/status), real totals |
| Inventory | static table | live stock levels, status badges, restock that writes to DB |
| Reports | hard-coded Rs8,450 / Rs2,85,000 / "Saturday", no filter, no export | real date-filtered reports, stock report, purchase report, working CSV export |
| Settings | form fields had no `name` attributes | real `ShopSettings` row + profile + change password + Admin user management |
| Errors | - | friendly messages (no SQL / stack traces), validation on frontend **and** backend |

---

## 2. Project structure

```
SmartRetail/
├── Program.cs                     # DI, EF Core, cookie auth, auto-migrate + seed
├── appsettings.json               # connection string (see section 5)
├── README.md
├── Controllers/
│   ├── HomeController.cs          # dashboard + login/logout + error page
│   ├── ProductsController.cs      # CRUD + search + filter + pagination
│   ├── CategoriesController.cs    # CRUD (blocks delete when products exist)
│   ├── SuppliersController.cs     # CRUD
│   ├── CustomersController.cs     # CRUD + purchase stats
│   ├── SalesController.cs         # list + filters + invoice details
│   ├── BillingController.cs       # POS screen + CompleteSale (server-side totals)
│   ├── PurchasesController.cs     # purchase entry (stock IN) + history
│   ├── InventoryController.cs     # stock levels, low/out of stock, restock
│   ├── ReportsController.cs       # daily/monthly/product/stock/purchase reports + CSV
│   ├── SettingsController.cs      # shop info, profile, password, user management
│   └── ApiController.cs           # JSON endpoints for charts  (/api/...)
├── Models/                        # User, Category, Product, Supplier, Customer,
│                                  # Sale, SaleItem, Purchase, PurchaseItem,
│                                  # StockTransaction, ShopSetting, view models
├── Data/
│   ├── AppDbContext.cs            # DbSets + relationships + decimal precision
│   └── DbSeeder.cs                # dev sample data (runs once)
├── Services/PasswordHasher.cs     # PBKDF2 hash/verify (no plain-text passwords)
├── Migrations/                    # EF Core migrations
├── Views/                         # existing Razor UI (unchanged design)
└── wwwroot/                       # existing css + js (site.js, dashboard.js,
                                   # billing.js, reports.js)
```

---

## 3. Database tables created

Created by EF Core migrations in the **SmartRetailDb** SQL Server database:

| # | Table | Primary key | Key columns | Relationships |
|---|---|---|---|---|
| 1 | `Users` | `UserId` | Name, Email (unique), PasswordHash, Role, CreatedAt | 1 to many `Sales`, `Purchases` |
| 2 | `Categories` | `Id` | Name (unique), Description, Icon, Color | 1 to many `Products` |
| 3 | `Products` | `Id` | Name, SKU (unique), CategoryId, Description, PurchasePrice, SellingPrice, Stock, MinStock, SupplierId, CreatedAt, LastUpdated | FK to `Categories`, `Suppliers` |
| 4 | `Suppliers` | `Id` | Name, Phone, Email, Address | 1 to many `Products`, `Purchases` |
| 5 | `Customers` | `Id` | Name, Phone, Email, Address, CreatedAt | 1 to many `Sales` |
| 6 | `Sales` | `Id` | InvoiceNo (unique), CustomerId, UserId, Date, SubTotal, Discount, Tax, GrandTotal, PaymentMethod, Status | FK to `Customers`, `Users` |
| 7 | `SaleItems` | `Id` | SaleId, ProductId, ProductName, Qty, Price | FK to `Sales` (cascade), `Products` |
| 8 | `Purchases` | `Id` | SupplierId, SupplierName, UserId, Date, TotalAmount | FK to `Suppliers`, `Users` |
| 9 | `PurchaseItems` | `Id` | PurchaseId, ProductId, ProductName, Quantity, UnitCost | FK to `Purchases` (cascade), `Products` |
| 10 | `StockTransactions` | `Id` | ProductId, TransactionType (IN/OUT), Quantity, Reference, Date | FK to `Products` |
| 11 | `ShopSettings` | `Id` (single row) | ShopName, Phone, Email, Address, GstNumber | - |

Design points required by the brief:

- **Money** uses `decimal(18,2)` (set once in `AppDbContext` `ConfigureConventions`).
- **Dates** use `datetime2`.
- **NOT NULL** on required fields; `[Required]` / `[StringLength]` annotations drive the columns.
- **Unique indexes:** `Users.Email`, `Products.Sku`, `Sales.InvoiceNo`, `Categories.Name`.
- **Delete safety:** products / categories / customers with history cannot be deleted - the controller checks first and returns a friendly message.

---

## 4. API endpoints

### JSON API (`/api/...`) - used by the charts and POS

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/api/weekly-sales` | last 7 days revenue + the same days last week (dashboard bar chart) |
| GET | `/api/category-sales` | revenue grouped by category (dashboard donut) |
| GET | `/api/products?q=` | live product search (POS) |
| GET | `/api/recent-sales?take=` | latest invoices |
| GET | `/api/low-stock` | products at or below minimum stock |
| GET | `/api/customers` | customer list for the POS dropdown |

### MVC routes (server-rendered pages + form posts)

| Area | Routes |
|---|---|
| Auth | `GET /Home/Login`, `POST /Home/Login`, `GET /Home/Logout` |
| Dashboard | `GET /Home/Index` |
| Products | `GET /Products?search=&category=&page=`, `GET/POST /Products/Create`, `GET/POST /Products/Edit`, `GET /Products/Details/{id}`, `POST /Products/Delete/{id}` |
| Categories | `GET /Categories?search=`, `POST /Categories/Create`, `POST /Categories/Edit`, `POST /Categories/Delete` |
| Suppliers | `GET /Suppliers?search=`, `GET/POST /Suppliers/Create`, `GET/POST /Suppliers/Edit`, `POST /Suppliers/Delete/{id}` |
| Customers | `GET /Customers?search=`, `GET/POST /Customers/Create`, `GET/POST /Customers/Edit`, `POST /Customers/Delete/{id}` |
| Sales | `GET /Sales?search=&payment=&status=`, `GET /Sales/Details/{id}` |
| POS | `GET /Billing`, `POST /Billing/CompleteSale` (JSON) |
| Purchases | `GET /Purchases`, `GET/POST /Purchases/Create`, `GET /Purchases/Details/{id}` |
| Inventory | `GET /Inventory?status=`, `POST /Inventory/Restock` |
| Reports | `GET /Reports?from=&to=`, `GET /Reports/ExportCsv?from=&to=` |
| Settings | `GET /Settings`, `POST /Settings/Save`, `POST /Settings/ChangePassword`, `POST /Settings/AddUser`, `POST /Settings/SetRole`, `POST /Settings/DeleteUser` |

Every `POST` carries `@Html.AntiForgeryToken()` and is re-validated on the server - the browser is never trusted for prices or totals.


## 5. Configure SQL Server

The connection string lives **only** in `appsettings.json` (it is never hard-coded in C#):

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=SmartRetailDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
}
```

Pick the option that matches your machine.

**A. LocalDB (no setup needed - this is what the project currently uses)**
Leave the string as it is.

**B. Full SQL Server / SQL Express**
```json
"DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=SmartRetailDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
```

**C. SQL Server with username + password**
```json
"DefaultConnection": "Server=localhost;Database=SmartRetailDb;User Id=sa;Password=YOUR_PASSWORD;TrustServerCertificate=True"
```

> Viva line: *"The connection string is read from `appsettings.json` through `IConfiguration`, so the same build can point at LocalDB, SQL Express or a full server without recompiling."*

---

## 6. How to run the project

### Step 1 - Required software
- .NET 10 SDK (`dotnet --version` should print 10.x)
- SQL Server (LocalDB, SQL Express or full) - LocalDB is installed with Visual Studio
- Optional: the EF Core CLI tool (`dotnet tool install --global dotnet-ef`)

### Step 2 - Restore packages
```powershell
cd E:\hendry_project\SmartRetail
dotnet restore
```
Already referenced: `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Design`, `Microsoft.EntityFrameworkCore.Tools`.

### Step 3 - Create / update the database
The app **creates the database automatically** on start-up (`db.Database.Migrate()` in `Program.cs`).
To do it manually instead:
```powershell
dotnet ef database update
```

### Step 4 - Start the app
```powershell
dotnet run
```
Open the URL printed in the console (for example `http://localhost:5090`). You are redirected to `/Home/Login`, because the whole app requires login.

### Step 5 - Log in (development seed credentials)

| Role | Email | Password |
|---|---|---|
| Admin | `admin@smartretail.in` | `admin123` |
| Staff | `staff@smartretail.in` | `staff123` |

These come from `Data/DbSeeder.cs` and are created automatically the first time the app runs against an empty database. **Change them before any real deployment.**

### Step 6 - Test the application end to end

| Test | Steps | Expected result |
|---|---|---|
| Login | log in as `admin@smartretail.in / admin123` | dashboard loads |
| Wrong password | log in with a bad password | red error message, no login |
| Dashboard | open `/` | real product / customer / low-stock counts and two charts drawn from SQL data |
| Product CRUD | add a product, search it, edit its price, delete it | table updates each time, toast messages shown |
| Duplicate SKU | add a product using an existing SKU | validation message, nothing saved |
| Category CRUD | add "Bakery", then delete it | card appears; delete is refused while products use it |
| Supplier CRUD | add a supplier | appears on `/Suppliers` |
| Customer CRUD | add a customer, check the Purchases column | starts at 0 and increases after a sale |
| POS | `/Billing` - click 2 products, change qty, Complete Sale | success modal with a new invoice number |
| POS stock guard | try to add more than the stock shown | warning toast, blocked |
| Stock decrease | open `/Inventory` after that sale | that product's stock is lower |
| Purchases | `/Purchases/Create` - supplier + products + qty + Save | purchase saved and stock **increased** |
| Low stock | open `/Inventory` | low / out-of-stock products show amber / red badges |
| Reports | `/Reports` - set a date range, Apply, Export CSV | KPIs and charts recalculate; CSV downloads |
| Settings | change the shop name, Save Changes, reload | the new value persists |
| Change password | try a wrong current password, then the correct one | error message first, success second |
| Authorization | log in as **Staff**, open `/Products` | Add / Edit / Delete buttons are hidden and a direct POST is rejected (403) |


---

## 7. Security notes (what to say in the viva)

- Passwords are hashed with **PBKDF2** (`Services/PasswordHasher.cs`) in the form `salt.iterations.hash`. Nothing is stored as plain text and no password is ever displayed in the UI.
- **Cookie authentication** with `Admin` / `Staff` roles: `[Authorize]` on every controller and `[Authorize(Roles="Admin")]` on each destructive action.
- **Anti-forgery tokens** (`@Html.AntiForgeryToken()`) on every form post.
- **EF Core parameterised queries** everywhere, so no SQL string concatenation and therefore no SQL injection.
- The POS recalculates subtotal, discount, tax and grand total **on the server** from database prices and re-checks stock in the same save. A tampered browser request cannot create a cheaper bill or oversell stock.
- Errors are handled by the friendly `Views/Shared/Error.cshtml` page; SQL text, stack traces and the connection string are never sent to the browser.
- `appsettings.Development.json` only holds logging settings, so credentials can stay in your local `appsettings.json`.

---

## 8. Honest limitations / remaining notes

1. **Seeded sales are historical demo rows.** Sales you make in the POS screen *do* decrease stock (verified), but the seeded invoices were inserted after the products were created, so the seeded stock levels are the ones declared in the seeder rather than back-calculated from those historical bills.
2. **Product images are icon-based.** The "Product Image" input is kept for layout compatibility; no file-upload service is implemented, so the product icon is derived from the category.
3. **Pagination exists on Products only** (8 per page). Sales / Customers / Categories load their full list, which is fine at college-demo scale.
4. **GST is fixed at 5%** in the POS (`billing.js` and `BillingController`). Making it configurable would require one extra column in `ShopSettings`.
5. **"Forgot password"** is a UI link only - there is no email service in a college project. Password resets are done by an Admin from **Settings, User Management**.
6. The project targets **.NET 10** with **EF Core 10**. If your college machine has .NET 8, change `<TargetFramework>` in `SmartRetail.csproj` and downgrade the three EF Core packages to 8.x - no C# changes are needed.

---

## 9. Files created and modified in this phase

**Created**

```
Models/User.cs              Models/Supplier.cs        Models/Purchase.cs
Models/ShopSetting.cs       Models/ReportsViewModel.cs
Data/AppDbContext.cs        Data/DbSeeder.cs          Services/PasswordHasher.cs
Controllers/SuppliersController.cs   Controllers/PurchasesController.cs
Controllers/ApiController.cs
Views/Suppliers/Index.cshtml    Views/Suppliers/Create.cshtml   Views/Suppliers/Edit.cshtml
Views/Purchases/Index.cshtml    Views/Purchases/Create.cshtml   Views/Purchases/Details.cshtml
Migrations/*_InitialCreate.*    Migrations/*_AddShopSettings.*
README.md
```

**Modified**

```
Models/{Product,Category,Customer,Sale,DashboardViewModel}.cs  -> EF Core ready
Program.cs                     -> DI, EF Core, cookie auth, auto-migrate + seed
appsettings.json               -> connection string placeholder
Controllers/                    -> every controller now reads/writes SQL Server
Views/Shared/_Sidebar.cshtml    -> Suppliers + Purchases links, real active state
Views/Shared/_Topbar.cshtml     -> real logged-in user name + role
Views/Home/Index.cshtml         -> real KPIs, recent sales, low stock list
Views/Products/Index.cshtml     -> real server-side pagination
Views/Reports/Index.cshtml      -> date filter, stock report, purchase report, CSV export
Views/Settings/Index.cshtml     -> real field names, user management
wwwroot/js/dashboard.js         -> charts from /api
wwwroot/js/reports.js           -> charts from real report data
```

**Deleted**

```
Data/DummyData.cs               -> replaced by DbSeeder.cs + SQL Server
```

---

## 10. Quick reference

```powershell
# run
cd E:\hendry_project\SmartRetail
dotnet run

# rebuild database from scratch (deletes all data)
dotnet ef database update 0
dotnet ef database update

# add a migration after changing a model
dotnet ef migrations add MyChange
dotnet ef database update
```

Login: **admin@smartretail.in / admin123** (Admin) - **staff@smartretail.in / staff123** (Staff)

