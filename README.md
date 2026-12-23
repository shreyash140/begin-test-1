# Vehicle Service Center Management System (`AutoCare Pro`)

A complete desktop application built with **C# Windows Forms (.NET 8)**, **ADO.NET (`Microsoft.Data.SqlClient`)**, and **SQL Server** (LocalDB / SQL Express) to manage garage and vehicle service center operations.

## Features
- **Admin Authentication:** SHA-256 hashed credentials verified via parameterized SQL (`admin` / `admin123` default seed).
- **Dashboard Hub:** Dark sidebar navigation, live KPI cards, custom GDI+ Monthly Revenue bar chart, Booking Status donut chart, and recent bookings grid.
- **Customer & Vehicle Registries:** Full CRUD, search/filter, owner-linked ComboBoxes, duplicate plate validation, and foreign-key-safe deletion.
- **Service Catalog & Mechanics:** Service pricing management, mechanic specializations, availability statuses, and live active job counts.
- **Service Bookings (Job Cards):** Cascading Customer → Vehicle selection, mechanic assignment, status workflow (`Pending`, `In Progress`, `Completed`), and one-click jump to billing.
- **Spare Parts Inventory:** CRUD, quick restock panel, alert banner, low-stock filter, and automatic **red** (out of stock) / **orange** (low stock) row highlighting.
- **Billing & Printable Invoices:** Dynamic labor + spare parts + configurable GST calculation, **atomic SQL transaction** deducting `SPARE_PARTS` stock on save, saved invoice history, and `PrintDocument` / `PrintPreviewDialog` invoice printing.
- **Reports & Analytics:** Service history with date/customer/vehicle/status filters, daily & monthly revenue summaries, and CSV export.

## Project Structure
```text
├── database_setup.sql
├── .github/workflows/build.yml
└── VehicleServiceCenter/
    ├── VehicleServiceCenter.csproj
    ├── Program.cs
    ├── Database/
    │   └── DatabaseConnection.cs
    ├── Models/
    │   ├── Customer.cs
    │   ├── Vehicle.cs
    │   └── Booking.cs
    └── Forms/
        ├── LoginForm.cs
        ├── DashboardForm.cs
        ├── CustomerForm.cs
        ├── VehicleForm.cs
        ├── ServiceForm.cs
        ├── MechanicForm.cs
        ├── BookingForm.cs
        ├── SparePartsForm.cs
        ├── BillingForm.cs
        └── ReportsForm.cs
```

## Database Schema (`VehicleServiceDB`)
8 relational tables with PK/FK constraints and idempotent seed data:
1. `ADMIN`
2. `CUSTOMER`
3. `VEHICLE`
4. `MECHANIC`
5. `SERVICE`
6. `BOOKING`
7. `SPARE_PARTS`
8. `BILL`

## How to Run (Windows)
### Prerequisites
- Windows 10/11
- [Visual Studio 2022+](https://visualstudio.microsoft.com/) with **.NET desktop development** workload (or the **.NET 8 SDK**)
- **SQL Server LocalDB** or **SQL Server Express**

### Steps
1. Clone this repository:
   ```bash
   git clone https://github.com/shreyash140/begin-test-1.git
   cd begin-test-1
   ```
2. Open `VehicleServiceCenter/VehicleServiceCenter.csproj` in Visual Studio and press **F5**, or run from terminal:
   ```bash
   dotnet run --project VehicleServiceCenter/VehicleServiceCenter.csproj
   ```
3. Sign in with:
   - **Username:** `admin`
   - **Password:** `admin123`

> **Automatic Setup:** `DatabaseConnection.cs` automatically probes `(localdb)\MSSQLLocalDB`, `.\SQLEXPRESS`, `localhost\SQLEXPRESS`, and `localhost`, and creates + seeds `VehicleServiceDB` on first login.  
> To use a custom SQL Server connection string, set the `VSC_CONNECTION_STRING` environment variable.  
> You can also run `database_setup.sql` manually in SQL Server Management Studio (SSMS).

## Build from CLI
```bash
dotnet build VehicleServiceCenter/VehicleServiceCenter.csproj -c Release
```
