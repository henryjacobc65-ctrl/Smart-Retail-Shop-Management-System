# 🛒 Smart Retail Shop Management System

A web-based retail management application built using **ASP.NET Core MVC, C#, Entity Framework Core, and SQL Server** to simplify and automate daily retail shop operations.

## 📌 Project Overview

The Smart Retail Shop Management System is designed to help retail businesses manage their daily activities through a centralized platform. It provides tools for inventory management, product management, billing, sales tracking, customer management, supplier management, and reporting.

The application offers separate Admin and Staff access with authentication and role-based functionality.

## ✨ Key Features

- **Dashboard:** View business performance and sales summaries.
- **Product Management:** Add, update, view, and manage products.
- **Category Management:** Organize products into categories.
- **Inventory Management:** Monitor available stock.
- **Billing System:** Generate customer bills and process sales.
- **Customer Management:** Maintain customer information.
- **Supplier Management:** Manage supplier details.
- **Purchase Management:** Track product purchases.
- **Sales Management:** View and manage sales transactions.
- **Reports:** Generate sales and business reports.
- **Settings:** Configure shop information.
- **Authentication:** Secure Admin and Staff login.

## 🛠️ Technologies Used

| Technology | Purpose |
|---|---|
| C# | Backend programming |
| ASP.NET Core MVC | Web application framework |
| .NET 10 | Development platform |
| Entity Framework Core 10 | ORM |
| SQL Server LocalDB | Database |
| HTML5 | Frontend structure |
| CSS3 | Styling |
| JavaScript | Client-side functionality |
| Bootstrap 5 | Responsive UI |
| jQuery | Client-side scripting |
| Chart.js | Data visualization |

## 🏗️ Architecture

The application follows the Model-View-Controller (MVC) architecture.

- **Models:** Represent application data and entities.
- **Views:** Provide the user interface using Razor Pages.
- **Controllers:** Handle user requests and application logic.
- **Data:** Contains database context and data seeding.
- **Services:** Handles reusable business services.

## 🔐 Security Features

- Admin and Staff authentication.
- Cookie-based authentication.
- Password hashing using PBKDF2.
- Role-based access control.

## 📊 Business Modules

1. Dashboard
2. Products
3. Categories
4. Inventory
5. Billing
6. Customers
7. Suppliers
8. Purchases
9. Sales
10. Reports
11. Settings

## ⚙️ Installation and Setup

### Prerequisites

- Visual Studio 2022 or compatible .NET development environment.
- .NET 10 SDK.
- SQL Server LocalDB.

### Steps

1. Clone the repository:

   ```bash
   git clone https://github.com/henryjacobc65-ctrl/Smart-Retail-Shop-Management-System.git
   ```

2. Open the `SmartRetail` folder.

3. Open `SmartRetail.csproj` using Visual Studio or your preferred .NET IDE.

4. Restore NuGet packages:

   ```bash
   dotnet restore
   ```

5. Apply database migrations if required:

   ```bash
   dotnet ef database update
   ```

6. Run the application:

   ```bash
   dotnet run
   ```

7. Open the local URL displayed in the terminal.

## 🎯 Project Objective

The main objective of this project is to develop a centralized retail management solution that reduces manual work, improves inventory tracking, simplifies billing operations, and provides useful business insights.

## Screenshots

### Dashboard
![Dashboard](screenshots/Screenshot%202026-12-24%20233249.png)

### Product Management
![Products](screenshots/Screenshot%202026-12-24%20233327.png)

### Billing
![Billing](screenshots/Screenshot%202026-12-24%20233422.png)

### Customer Management
![Customers](screenshots/Screenshot%202026-12-24%20233433.png)

### Reports
![Reports](screenshots/Screenshot%202026-12-24%20233511.png)

## 👨‍💻 Developer

**Henry Jacob C**

M.Sc. Information Technology Student

GitHub: [@henryjacobc65-ctrl](https://github.com/henryjacobc65-ctrl)

---

⭐ If you find this project useful, consider giving the repository a star!
