using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;

namespace VehicleServiceCenter.Database;

/// <summary>
/// Centralized ADO.NET SQL Server connection helper, parameterized query executor,
/// password hashing utility, and automatic database/table initialization script.
/// </summary>
public static class DatabaseConnection
{
    public const string DatabaseName = "VehicleServiceDB";

    private static string? _resolvedMasterConnectionString;
    private static string? _resolvedAppConnectionString;
    private static readonly object InitLock = new();
    private static bool _initialized;

    /// <summary>
    /// Candidate SQL Server instances checked automatically when no override is configured.
    /// Set the VSC_CONNECTION_STRING environment variable to specify a custom server.
    /// </summary>
    private static readonly string[] CandidateServers =
    [
        @"(localdb)\MSSQLLocalDB",
        @".\SQLEXPRESS",
        @"localhost\SQLEXPRESS",
        @"localhost"
    ];

    public static string ConnectionString
    {
        get
        {
            if (!string.IsNullOrEmpty(_resolvedAppConnectionString))
                return _resolvedAppConnectionString;

            string? envConn = Environment.GetEnvironmentVariable("VSC_CONNECTION_STRING");
            if (!string.IsNullOrWhiteSpace(envConn))
            {
                _resolvedAppConnectionString = envConn;
                return _resolvedAppConnectionString;
            }

            return BuildConnectionString(CandidateServers[0], DatabaseName);
        }
    }

    public static string ActiveServerLabel { get; private set; } = @"(localdb)\MSSQLLocalDB";

    private static string BuildConnectionString(string server, string database) =>
        new SqlConnectionStringBuilder
        {
            DataSource = server,
            InitialCatalog = database,
            IntegratedSecurity = true,
            TrustServerCertificate = true,
            ConnectTimeout = 5
        }.ConnectionString;

    public static SqlConnection GetConnection() => new(ConnectionString);

    public static SqlParameter Param(string name, object? value) =>
        new(name, value ?? DBNull.Value);

    /// <summary>
    /// Returns an uppercase SHA-256 hex digest matching the seeded password hash in database_setup.sql.
    /// </summary>
    public static string HashPassword(string plainText)
    {
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(plainText));
        return Convert.ToHexString(bytes);
    }

    /// <summary>
    /// Ensures VehicleServiceDB, all 8 relational tables, and sample seed data exist.
    /// Automatically probes LocalDB / SQL Express instances on first call.
    /// </summary>
    public static void InitializeDatabase(bool forceRetry = false)
    {
        lock (InitLock)
        {
            if (_initialized && !forceRetry) return;

            ResolveServerConnection();

            // 1. Create database if it does not exist
            using (var masterConn = new SqlConnection(_resolvedMasterConnectionString))
            {
                masterConn.Open();
                using var cmd = new SqlCommand(
                    $"""
                    IF DB_ID(N'{DatabaseName}') IS NULL
                    BEGIN
                        CREATE DATABASE [{DatabaseName}];
                    END
                    """, masterConn);
                cmd.ExecuteNonQuery();
            }

            // 2. Create tables and seed data idempotently
            using (var appConn = new SqlConnection(_resolvedAppConnectionString))
            {
                appConn.Open();
                CreateTablesIfMissing(appConn);
                SeedDataIfEmpty(appConn);
            }

            _initialized = true;
        }
    }

    private static void ResolveServerConnection()
    {
        string? envConn = Environment.GetEnvironmentVariable("VSC_CONNECTION_STRING");
        if (!string.IsNullOrWhiteSpace(envConn))
        {
            var appBuilder = new SqlConnectionStringBuilder(envConn);
            var masterBuilder = new SqlConnectionStringBuilder(envConn)
            {
                InitialCatalog = "master",
                ConnectTimeout = 5
            };
            using (var testConn = new SqlConnection(masterBuilder.ConnectionString))
            {
                testConn.Open();
            }
            _resolvedMasterConnectionString = masterBuilder.ConnectionString;
            _resolvedAppConnectionString = appBuilder.ConnectionString;
            ActiveServerLabel = appBuilder.DataSource;
            return;
        }

        Exception? lastError = null;
        foreach (string server in CandidateServers)
        {
            string masterConnStr = BuildConnectionString(server, "master");
            try
            {
                using var testConn = new SqlConnection(masterConnStr);
                testConn.Open();
                _resolvedMasterConnectionString = masterConnStr;
                _resolvedAppConnectionString = BuildConnectionString(server, DatabaseName);
                ActiveServerLabel = server;
                return;
            }
            catch (Exception ex)
            {
                lastError = ex;
            }
        }

        throw new InvalidOperationException(
            "Unable to connect to SQL Server (checked LocalDB, .\\SQLEXPRESS, localhost\\SQLEXPRESS, and localhost). " +
            "Please ensure SQL Server LocalDB or SQL Express is installed and running, or set the VSC_CONNECTION_STRING environment variable.",
            lastError);
    }

    public static bool TestConnection(out string message)
    {
        try
        {
            InitializeDatabase(forceRetry: true);
            using var conn = GetConnection();
            conn.Open();
            message = $"Connected to {DatabaseName} on {ActiveServerLabel}.";
            return true;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return false;
        }
    }

    public static DataTable ExecuteQuery(string sql, params SqlParameter[] parameters)
    {
        using var conn = GetConnection();
        using var cmd = new SqlCommand(sql, conn);
        if (parameters.Length > 0)
            cmd.Parameters.AddRange(parameters);

        using var adapter = new SqlDataAdapter(cmd);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    public static int ExecuteNonQuery(string sql, params SqlParameter[] parameters)
    {
        using var conn = GetConnection();
        conn.Open();
        using var cmd = new SqlCommand(sql, conn);
        if (parameters.Length > 0)
            cmd.Parameters.AddRange(parameters);
        return cmd.ExecuteNonQuery();
    }

    public static object? ExecuteScalar(string sql, params SqlParameter[] parameters)
    {
        using var conn = GetConnection();
        conn.Open();
        using var cmd = new SqlCommand(sql, conn);
        if (parameters.Length > 0)
            cmd.Parameters.AddRange(parameters);
        object? result = cmd.ExecuteScalar();
        return result == DBNull.Value ? null : result;
    }

    private static void CreateTablesIfMissing(SqlConnection conn)
    {
        string[] statements =
        [
            """
            IF OBJECT_ID(N'dbo.ADMIN', N'U') IS NULL
            CREATE TABLE dbo.ADMIN (
                AdminID      INT IDENTITY(1,1) PRIMARY KEY,
                Username     NVARCHAR(50)  NOT NULL UNIQUE,
                PasswordHash NVARCHAR(256) NOT NULL,
                FullName     NVARCHAR(100) NOT NULL
            );
            """,
            """
            IF OBJECT_ID(N'dbo.CUSTOMER', N'U') IS NULL
            CREATE TABLE dbo.CUSTOMER (
                CustomerID  INT IDENTITY(1,1) PRIMARY KEY,
                FullName    NVARCHAR(100) NOT NULL,
                Phone       NVARCHAR(20)  NOT NULL,
                Email       NVARCHAR(100) NULL,
                Address     NVARCHAR(250) NULL,
                CreatedDate DATETIME      NOT NULL CONSTRAINT DF_CUSTOMER_CreatedDate DEFAULT (GETDATE())
            );
            """,
            """
            IF OBJECT_ID(N'dbo.VEHICLE', N'U') IS NULL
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
            """,
            """
            IF OBJECT_ID(N'dbo.MECHANIC', N'U') IS NULL
            CREATE TABLE dbo.MECHANIC (
                MechanicID     INT IDENTITY(1,1) PRIMARY KEY,
                FullName       NVARCHAR(100) NOT NULL,
                Specialization NVARCHAR(100) NOT NULL,
                Phone          NVARCHAR(20)  NOT NULL,
                Status         NVARCHAR(20)  NOT NULL CONSTRAINT DF_MECHANIC_Status DEFAULT (N'Available')
            );
            """,
            """
            IF OBJECT_ID(N'dbo.SERVICE', N'U') IS NULL
            CREATE TABLE dbo.SERVICE (
                ServiceID   INT IDENTITY(1,1) PRIMARY KEY,
                ServiceName NVARCHAR(100)  NOT NULL,
                Description NVARCHAR(300)  NULL,
                BasePrice   DECIMAL(10, 2) NOT NULL
            );
            """,
            """
            IF OBJECT_ID(N'dbo.BOOKING', N'U') IS NULL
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
            """,
            """
            IF OBJECT_ID(N'dbo.SPARE_PARTS', N'U') IS NULL
            CREATE TABLE dbo.SPARE_PARTS (
                PartID        INT IDENTITY(1,1) PRIMARY KEY,
                PartName      NVARCHAR(100)  NOT NULL,
                PartNumber    NVARCHAR(50)   NOT NULL UNIQUE,
                StockQuantity INT            NOT NULL CONSTRAINT DF_SPARE_PARTS_Stock DEFAULT (0),
                ReorderLevel  INT            NOT NULL CONSTRAINT DF_SPARE_PARTS_Reorder DEFAULT (5),
                UnitPrice     DECIMAL(10, 2) NOT NULL
            );
            """,
            """
            IF OBJECT_ID(N'dbo.BILL', N'U') IS NULL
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
            """
        ];

        foreach (string sql in statements)
        {
            using var cmd = new SqlCommand(sql, conn);
            cmd.ExecuteNonQuery();
        }
    }

    private static void SeedDataIfEmpty(SqlConnection conn)
    {
        // Default Admin: admin / admin123
        using (var cmd = new SqlCommand(
            """
            IF NOT EXISTS (SELECT 1 FROM dbo.ADMIN WHERE Username = @Username)
            INSERT INTO dbo.ADMIN (Username, PasswordHash, FullName)
            VALUES (@Username, @PasswordHash, @FullName);
            """, conn))
        {
            cmd.Parameters.Add(Param("@Username", "admin"));
            cmd.Parameters.Add(Param("@PasswordHash", HashPassword("admin123")));
            cmd.Parameters.Add(Param("@FullName", "System Administrator"));
            cmd.ExecuteNonQuery();
        }

        string[] seedBatches =
        [
            """
            IF NOT EXISTS (SELECT 1 FROM dbo.CUSTOMER)
            INSERT INTO dbo.CUSTOMER (FullName, Phone, Email, Address, CreatedDate) VALUES
            (N'Aarav Patel',    N'9825011223', N'aarav.patel@example.com',    N'14 SG Highway, Ahmedabad',      DATEADD(DAY, -120, GETDATE())),
            (N'Priya Sharma',   N'9898123456', N'priya.sharma@example.com',   N'22 Indiranagar, Bengaluru',     DATEADD(DAY, -95,  GETDATE())),
            (N'Rohan Verma',    N'9765432109', N'rohan.verma@example.com',    N'8 Baner Road, Pune',            DATEADD(DAY, -60,  GETDATE())),
            (N'Neha Kulkarni',  N'9811223344', N'neha.k@example.com',         N'41 Bandra West, Mumbai',        DATEADD(DAY, -35,  GETDATE())),
            (N'Vikram Nair',    N'9447112299', N'vikram.nair@example.com',    N'5 MG Road, Kochi',              DATEADD(DAY, -10,  GETDATE()));
            """,
            """
            IF NOT EXISTS (SELECT 1 FROM dbo.VEHICLE)
            INSERT INTO dbo.VEHICLE (CustomerID, LicensePlate, Make, Model, Year, VIN) VALUES
            (1, N'GJ-01-AB-4521', N'Hyundai',       N'Creta',   2022, N'MALC381ULNM100214'),
            (1, N'GJ-01-CD-8830', N'Maruti Suzuki', N'Swift',   2020, N'MBHCZC63SLG442910'),
            (2, N'KA-03-MN-7742', N'Honda',         N'City',    2021, N'MAKGM6676LN203841'),
            (3, N'MH-12-PQ-3319', N'Tata',          N'Nexon',   2023, N'MAT627125PPJ55812'),
            (4, N'MH-02-RS-9012', N'Toyota',        N'Innova',  2019, N'MBJ11JV4007298451'),
            (5, N'KL-07-XY-6140', N'Mahindra',      N'XUV700',  2023, N'MA1NE2YSXP2H91044');
            """,
            """
            IF NOT EXISTS (SELECT 1 FROM dbo.MECHANIC)
            INSERT INTO dbo.MECHANIC (FullName, Specialization, Phone, Status) VALUES
            (N'Rajesh Kumar',    N'Engine & Transmission',       N'9820010011', N'Available'),
            (N'Suresh Yadav',    N'Brakes & Suspension',         N'9820010022', N'Busy'),
            (N'Imran Sheikh',    N'Electrical & AC Systems',     N'9820010033', N'Available'),
            (N'Deepak Joshi',    N'General Service & Detailing', N'9820010044', N'Available');
            """,
            """
            IF NOT EXISTS (SELECT 1 FROM dbo.SERVICE)
            INSERT INTO dbo.SERVICE (ServiceName, Description, BasePrice) VALUES
            (N'Periodic General Service',  N'Engine oil, oil filter check, coolant top-up, and 40-point inspection.', 2999.00),
            (N'Oil & Filter Change',       N'Drain old engine oil, refill synthetic oil, replace oil filter.',         1199.00),
            (N'Brake Inspection & Repair', N'Brake pad inspection/replacement, rotor check, and brake fluid bleed.',   1850.00),
            (N'Wheel Alignment & Balance', N'4-wheel computerized alignment and dynamic balancing.',                    950.00),
            (N'AC Gas Refill & Service',   N'Cabin filter cleaning, leak check, compressor check, and gas refill.',    1600.00),
            (N'Engine Diagnostics',        N'Full OBD-II scan, sensor calibration, and misfire troubleshooting.',      1250.00);
            """,
            """
            IF NOT EXISTS (SELECT 1 FROM dbo.SPARE_PARTS)
            INSERT INTO dbo.SPARE_PARTS (PartName, PartNumber, StockQuantity, ReorderLevel, UnitPrice) VALUES
            (N'Synthetic Engine Oil (5W-30, 4L)', N'OIL-5W30-4L',   24, 8,  2200.00),
            (N'Oil Filter Cartridge',             N'FLT-OIL-102',   18, 6,   380.00),
            (N'Air Filter Element',               N'FLT-AIR-204',    4, 5,   520.00),
            (N'Front Brake Pad Set',              N'BRK-PAD-310',    3, 5,  1950.00),
            (N'Spark Plug (Iridium)',             N'ELC-SPK-408',   32, 10,  450.00),
            (N'Cabin AC Filter',                  N'AC-FLT-512',     0, 4,   640.00),
            (N'Wiper Blade Pair (22"/18")',       N'BDY-WPR-601',   14, 5,   580.00),
            (N'12V Car Battery (45Ah)',           N'ELC-BAT-709',    2, 3,  4800.00);
            """,
            """
            IF NOT EXISTS (SELECT 1 FROM dbo.BOOKING)
            INSERT INTO dbo.BOOKING (CustomerID, VehicleID, ServiceID, MechanicID, BookingDate, Status, Notes) VALUES
            (1, 1, 1, 4, DATEADD(DAY, -75, GETDATE()), N'Completed',   N'20,000 km scheduled maintenance completed.'),
            (2, 3, 3, 2, DATEADD(DAY, -42, GETDATE()), N'Completed',   N'Front brake pads replaced and tested.'),
            (3, 4, 5, 3, DATEADD(DAY, -18, GETDATE()), N'Completed',   N'Cooling low; gas refilled and cabin filter due.'),
            (4, 5, 6, 1, DATEADD(DAY, -3,  GETDATE()), N'Completed',   N'Check engine light resolved; ready for billing.'),
            (1, 2, 2, 4, DATEADD(DAY, -1,  GETDATE()), N'In Progress', N'Routine oil change requested.'),
            (5, 6, 4, 2, GETDATE(),                    N'Pending',     N'Slight steering pull at highway speeds.');
            """,
            """
            IF NOT EXISTS (SELECT 1 FROM dbo.BILL)
            INSERT INTO dbo.BILL (BookingID, BillDate, ServiceCharge, PartsCharge, TaxAmount, TotalAmount, PaymentStatus, PaymentMethod) VALUES
            (1, DATEADD(DAY, -74, GETDATE()), 2999.00, 2580.00, 1004.22, 6583.22, N'Paid', N'Card'),
            (2, DATEADD(DAY, -41, GETDATE()), 1850.00, 1950.00,  684.00, 4484.00, N'Paid', N'UPI'),
            (3, DATEADD(DAY, -17, GETDATE()), 1600.00,  640.00,  403.20, 2643.20, N'Paid', N'Cash');
            """
        ];

        foreach (string sql in seedBatches)
        {
            using var cmd = new SqlCommand(sql, conn);
            cmd.ExecuteNonQuery();
        }
    }
}
