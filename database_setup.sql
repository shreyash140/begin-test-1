-- ============================================================================
-- Vehicle Service Center Management System - Database Setup Script
-- Target Engine : SQL Server (LocalDB / SQL Express / Full SQL Server)
-- Database Name : VehicleServiceDB
-- Default Admin : admin / admin123 (SHA-256 hashed)
-- ============================================================================

IF DB_ID(N'VehicleServiceDB') IS NULL
BEGIN
    CREATE DATABASE [VehicleServiceDB];
END
GO

USE [VehicleServiceDB];
GO

-- 1. ADMIN
IF OBJECT_ID(N'dbo.ADMIN', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ADMIN (
        AdminID      INT IDENTITY(1,1) PRIMARY KEY,
        Username     NVARCHAR(50)  NOT NULL UNIQUE,
        PasswordHash NVARCHAR(256) NOT NULL,
        FullName     NVARCHAR(100) NOT NULL
    );
END
GO

-- 2. CUSTOMER
IF OBJECT_ID(N'dbo.CUSTOMER', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CUSTOMER (
        CustomerID  INT IDENTITY(1,1) PRIMARY KEY,
        FullName    NVARCHAR(100) NOT NULL,
        Phone       NVARCHAR(20)  NOT NULL,
        Email       NVARCHAR(100) NULL,
        Address     NVARCHAR(250) NULL,
        CreatedDate DATETIME      NOT NULL CONSTRAINT DF_CUSTOMER_CreatedDate DEFAULT (GETDATE())
    );
END
GO

-- 3. VEHICLE
IF OBJECT_ID(N'dbo.VEHICLE', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.VEHICLE (
        VehicleID    INT IDENTITY(1,1) PRIMARY KEY,
        CustomerID   INT          NOT NULL,
        LicensePlate NVARCHAR(25) NOT NULL UNIQUE,
        Make         NVARCHAR(50) NOT NULL,
        Model        NVARCHAR(50) NOT NULL,
        Year         INT          NOT NULL,
        VIN          NVARCHAR(50) NULL,
        CONSTRAINT FK_VEHICLE_CUSTOMER FOREIGN KEY (CustomerID) REFERENCES dbo.CUSTOMER(CustomerID)
    );
END
GO

-- 4. MECHANIC
IF OBJECT_ID(N'dbo.MECHANIC', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MECHANIC (
        MechanicID     INT IDENTITY(1,1) PRIMARY KEY,
        FullName       NVARCHAR(100) NOT NULL,
        Specialization NVARCHAR(100) NOT NULL,
        Phone          NVARCHAR(20)  NOT NULL,
        Status         NVARCHAR(20)  NOT NULL CONSTRAINT DF_MECHANIC_Status DEFAULT (N'Available')
    );
END
GO

-- 5. SERVICE
IF OBJECT_ID(N'dbo.SERVICE', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SERVICE (
        ServiceID   INT IDENTITY(1,1) PRIMARY KEY,
        ServiceName NVARCHAR(100)  NOT NULL,
        Description NVARCHAR(300)  NULL,
        BasePrice   DECIMAL(10, 2) NOT NULL
    );
END
GO

-- 6. BOOKING
IF OBJECT_ID(N'dbo.BOOKING', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BOOKING (
        BookingID   INT IDENTITY(1,1) PRIMARY KEY,
        CustomerID  INT           NOT NULL,
        VehicleID   INT           NOT NULL,
        ServiceID   INT           NOT NULL,
        MechanicID  INT           NULL,
        BookingDate DATETIME      NOT NULL CONSTRAINT DF_BOOKING_BookingDate DEFAULT (GETDATE()),
        Status      NVARCHAR(20)  NOT NULL CONSTRAINT DF_BOOKING_Status DEFAULT (N'Pending'),
        Notes       NVARCHAR(500) NULL,
        CONSTRAINT FK_BOOKING_CUSTOMER FOREIGN KEY (CustomerID) REFERENCES dbo.CUSTOMER(CustomerID),
        CONSTRAINT FK_BOOKING_VEHICLE  FOREIGN KEY (VehicleID)  REFERENCES dbo.VEHICLE(VehicleID),
        CONSTRAINT FK_BOOKING_SERVICE  FOREIGN KEY (ServiceID)  REFERENCES dbo.SERVICE(ServiceID),
        CONSTRAINT FK_BOOKING_MECHANIC FOREIGN KEY (MechanicID) REFERENCES dbo.MECHANIC(MechanicID)
    );
END
GO

-- 7. SPARE_PARTS
IF OBJECT_ID(N'dbo.SPARE_PARTS', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SPARE_PARTS (
        PartID        INT IDENTITY(1,1) PRIMARY KEY,
        PartName      NVARCHAR(100)  NOT NULL,
        PartNumber    NVARCHAR(50)   NOT NULL UNIQUE,
        StockQuantity INT            NOT NULL CONSTRAINT DF_SPARE_PARTS_Stock DEFAULT (0),
        ReorderLevel  INT            NOT NULL CONSTRAINT DF_SPARE_PARTS_Reorder DEFAULT (5),
        UnitPrice     DECIMAL(10, 2) NOT NULL
    );
END
GO

-- 8. BILL
IF OBJECT_ID(N'dbo.BILL', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BILL (
        BillID        INT IDENTITY(1,1) PRIMARY KEY,
        BookingID     INT            NOT NULL UNIQUE,
        BillDate      DATETIME       NOT NULL CONSTRAINT DF_BILL_BillDate DEFAULT (GETDATE()),
        ServiceCharge DECIMAL(10, 2) NOT NULL,
        PartsCharge   DECIMAL(10, 2) NOT NULL,
        TaxAmount     DECIMAL(10, 2) NOT NULL,
        TotalAmount   DECIMAL(10, 2) NOT NULL,
        PaymentStatus NVARCHAR(20)   NOT NULL CONSTRAINT DF_BILL_PaymentStatus DEFAULT (N'Pending'),
        PaymentMethod NVARCHAR(30)   NOT NULL CONSTRAINT DF_BILL_PaymentMethod DEFAULT (N'Cash'),
        CONSTRAINT FK_BILL_BOOKING FOREIGN KEY (BookingID) REFERENCES dbo.BOOKING(BookingID)
    );
END
GO

-- ============================================================================
-- Seed Sample Data (Idempotent)
-- ============================================================================

-- Default Admin: admin / admin123
IF NOT EXISTS (SELECT 1 FROM dbo.ADMIN WHERE Username = N'admin')
BEGIN
    INSERT INTO dbo.ADMIN (Username, PasswordHash, FullName)
    VALUES (N'admin', N'240BE518FABD2724DDB6F04EEB1DA5967448D7E831C08C8FA822809F74C720A9', N'System Administrator');
END
GO

-- Seed Customers
IF NOT EXISTS (SELECT 1 FROM dbo.CUSTOMER)
BEGIN
    INSERT INTO dbo.CUSTOMER (FullName, Phone, Email, Address, CreatedDate) VALUES
    (N'Aarav Patel',    N'9825011223', N'aarav.patel@example.com',    N'14 SG Highway, Ahmedabad',      DATEADD(DAY, -120, GETDATE())),
    (N'Priya Sharma',   N'9898123456', N'priya.sharma@example.com',   N'22 Indiranagar, Bengaluru',     DATEADD(DAY, -95,  GETDATE())),
    (N'Rohan Verma',    N'9765432109', N'rohan.verma@example.com',    N'8 Baner Road, Pune',            DATEADD(DAY, -60,  GETDATE())),
    (N'Neha Kulkarni',  N'9811223344', N'neha.k@example.com',         N'41 Bandra West, Mumbai',        DATEADD(DAY, -35,  GETDATE())),
    (N'Vikram Nair',    N'9447112299', N'vikram.nair@example.com',    N'5 MG Road, Kochi',              DATEADD(DAY, -10,  GETDATE()));
END
GO

-- Seed Vehicles
IF NOT EXISTS (SELECT 1 FROM dbo.VEHICLE)
BEGIN
    INSERT INTO dbo.VEHICLE (CustomerID, LicensePlate, Make, Model, Year, VIN) VALUES
    (1, N'GJ-01-AB-4521', N'Hyundai',       N'Creta',   2022, N'MALC381ULNM100214'),
    (1, N'GJ-01-CD-8830', N'Maruti Suzuki', N'Swift',   2020, N'MBHCZC63SLG442910'),
    (2, N'KA-03-MN-7742', N'Honda',         N'City',    2021, N'MAKGM6676LN203841'),
    (3, N'MH-12-PQ-3319', N'Tata',          N'Nexon',   2023, N'MAT627125PPJ55812'),
    (4, N'MH-02-RS-9012', N'Toyota',        N'Innova',  2019, N'MBJ11JV4007298451'),
    (5, N'KL-07-XY-6140', N'Mahindra',      N'XUV700',  2023, N'MA1NE2YSXP2H91044');
END
GO

-- Seed Mechanics
IF NOT EXISTS (SELECT 1 FROM dbo.MECHANIC)
BEGIN
    INSERT INTO dbo.MECHANIC (FullName, Specialization, Phone, Status) VALUES
    (N'Rajesh Kumar',    N'Engine & Transmission',    N'9820010011', N'Available'),
    (N'Suresh Yadav',    N'Brakes & Suspension',      N'9820010022', N'Busy'),
    (N'Imran Sheikh',    N'Electrical & AC Systems',  N'9820010033', N'Available'),
    (N'Deepak Joshi',    N'General Service & Detailing', N'9820010044', N'Available');
END
GO

-- Seed Services
IF NOT EXISTS (SELECT 1 FROM dbo.SERVICE)
BEGIN
    INSERT INTO dbo.SERVICE (ServiceName, Description, BasePrice) VALUES
    (N'Periodic General Service', N'Engine oil, oil filter check, coolant top-up, and 40-point inspection.', 2999.00),
    (N'Oil & Filter Change',      N'Drain old engine oil, refill synthetic oil, replace oil filter.',         1199.00),
    (N'Brake Inspection & Repair',N'Brake pad inspection/replacement, rotor check, and brake fluid bleed.',   1850.00),
    (N'Wheel Alignment & Balance',N'4-wheel computerized alignment and dynamic balancing.',                    950.00),
    (N'AC Gas Refill & Service',  N'Cabin filter cleaning, leak check, compressor check, and gas refill.',    1600.00),
    (N'Engine Diagnostics',       N'Full OBD-II scan, sensor calibration, and misfire troubleshooting.',      1250.00);
END
GO

-- Seed Spare Parts (includes low-stock and out-of-stock rows for visual alert demo)
IF NOT EXISTS (SELECT 1 FROM dbo.SPARE_PARTS)
BEGIN
    INSERT INTO dbo.SPARE_PARTS (PartName, PartNumber, StockQuantity, ReorderLevel, UnitPrice) VALUES
    (N'Synthetic Engine Oil (5W-30, 4L)', N'OIL-5W30-4L',   24, 8,  2200.00),
    (N'Oil Filter Cartridge',             N'FLT-OIL-102',   18, 6,   380.00),
    (N'Air Filter Element',               N'FLT-AIR-204',    4, 5,   520.00),  -- Low Stock (<= ReorderLevel)
    (N'Front Brake Pad Set',              N'BRK-PAD-310',    3, 5,  1950.00),  -- Low Stock (<= ReorderLevel)
    (N'Spark Plug (Iridium)',             N'ELC-SPK-408',   32, 10,  450.00),
    (N'Cabin AC Filter',                  N'AC-FLT-512',     0, 4,   640.00),  -- Out of Stock
    (N'Wiper Blade Pair (22"/18")',       N'BDY-WPR-601',   14, 5,   580.00),
    (N'12V Car Battery (45Ah)',           N'ELC-BAT-709',    2, 3,  4800.00);  -- Low Stock (<= ReorderLevel)
END
GO

-- Seed Bookings
IF NOT EXISTS (SELECT 1 FROM dbo.BOOKING)
BEGIN
    INSERT INTO dbo.BOOKING (CustomerID, VehicleID, ServiceID, MechanicID, BookingDate, Status, Notes) VALUES
    (1, 1, 1, 4, DATEADD(DAY, -75, GETDATE()), N'Completed',   N'20,000 km scheduled maintenance completed.'),
    (2, 3, 3, 2, DATEADD(DAY, -42, GETDATE()), N'Completed',   N'Front brake pads replaced and tested.'),
    (3, 4, 5, 3, DATEADD(DAY, -18, GETDATE()), N'Completed',   N'Cooling low; gas refilled and cabin filter due.'),
    (4, 5, 6, 1, DATEADD(DAY, -3,  GETDATE()), N'Completed',   N'Check engine light resolved; ready for billing.'),
    (1, 2, 2, 4, DATEADD(DAY, -1,  GETDATE()), N'In Progress', N'Routine oil change requested.'),
    (5, 6, 4, 2, GETDATE(),                    N'Pending',     N'Slight steering pull at highway speeds.');
END
GO

-- Seed Bills (first 3 completed bookings billed across recent months)
IF NOT EXISTS (SELECT 1 FROM dbo.BILL)
BEGIN
    INSERT INTO dbo.BILL (BookingID, BillDate, ServiceCharge, PartsCharge, TaxAmount, TotalAmount, PaymentStatus, PaymentMethod) VALUES
    (1, DATEADD(DAY, -74, GETDATE()), 2999.00, 2580.00, 1004.22, 6583.22, N'Paid', N'Card'),
    (2, DATEADD(DAY, -41, GETDATE()), 1850.00, 1950.00,  684.00, 4484.00, N'Paid', N'UPI'),
    (3, DATEADD(DAY, -17, GETDATE()), 1600.00,  640.00,  403.20, 2643.20, N'Paid', N'Cash');
END
GO
